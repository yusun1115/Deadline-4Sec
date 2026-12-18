using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadline4Sec.Dev.Promo;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deadline4Sec.EditorTools.Promo
{
    // Promo trailer capture (2026-11-27): records a queue of scenarios one after
    // another, each as its own Play session in EndlessRun:
    //   request.json → Play → PromoDirector stages and plays → Movie Recorder
    //   (1080×1920, 60 fps constant, audio) → finished → Stop → PlayerPrefs back
    //   → next. Clips go to Recordings/Promo/<name>.mp4 with <name>_events.json.
    // The queue lives in Temp/PromoCapture/queue.json, so domain reloads around
    // Play don't lose it. Menu: Deadline 4 Sec/Promo Capture.
    [InitializeOnLoad]
    public static class PromoCaptureRunner
    {
        [Serializable]
        private sealed class Queue
        {
            public List<string> pending = new List<string>();
            public string current;
            public List<string> done = new List<string>();
            public string scenePath = "Assets/Scenes/EndlessRun.unity";
        }

        public const int Width = 1080;
        public const int Height = 1920;
        private const double StallSeconds = 600;

        public static string OutputFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", "Promo"));
        private static string QueuePath => Path.Combine(PromoCaptureRequest.Folder, "queue.json");

        private static RecorderController controller;
        private static double playStartedAt;

        public static bool Busy => File.Exists(QueuePath);
        public static string Status { get; private set; } = "";

        static PromoCaptureRunner()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Tick;
        }

        // ---------------- entry points ----------------

        public static void Run(params string[] scenarios)
        {
            if (Busy)
            {
                Debug.LogWarning("PromoCapture: a capture is already running.");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("PromoCapture: stop Play first.");
                return;
            }
            List<string> valid = scenarios.Where(s => PromoScenarios.Find(s) != null).ToList();
            if (valid.Count == 0)
            {
                Debug.LogWarning("PromoCapture: no known scenario in " + string.Join(", ", scenarios));
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Directory.CreateDirectory(PromoCaptureRequest.Folder);
            Directory.CreateDirectory(OutputFolder);
            int keys = PromoPrefsSnapshot.Take();
            Debug.Log($"PromoCapture: PlayerPrefs snapshot ({keys} keys). Queue: {string.Join(", ", valid)}");
            Save(new Queue { pending = valid });
            StartNext();
        }

        public static void Abort()
        {
            if (!Busy)
                return;
            Queue queue = Load();
            queue.pending.Clear();
            Save(queue);
            Status = "aborting";
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            else
                Complete();
        }

        // ---------------- the queue ----------------

        private static void StartNext()
        {
            if (!Busy || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            Queue queue = Load();
            if (!string.IsNullOrEmpty(queue.current))
                return;
            if (queue.pending.Count == 0)
            {
                Complete();
                return;
            }
            queue.current = queue.pending[0];
            queue.pending.RemoveAt(0);
            Save(queue);
            PromoCaptureRequest request = PromoScenarios.Find(queue.current);
            request.Save();
            if (EditorSceneManager.GetActiveScene().path != queue.scenePath)
                EditorSceneManager.OpenScene(queue.scenePath);
            Status = "playing " + queue.current;
            Debug.Log("PromoCapture: ▶ " + queue.current);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!Busy)
                return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                playStartedAt = EditorApplication.timeSinceStartup;
                StartRecording();
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
                StopRecording();
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                Queue queue = Load();
                PromoPrefsSnapshot.Restore();
                PromoPrefsSnapshot.Take();
                CollectEvents(queue.current);
                if (!string.IsNullOrEmpty(queue.current))
                    queue.done.Add(queue.current);
                queue.current = null;
                Save(queue);
                editModeSince = EditorApplication.timeSinceStartup;
            }
        }

        private static double editModeSince;

        private static void Tick()
        {
            if (!Busy)
                return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                // Between clips (also after a domain reload): the next one, after
                // the editor has settled out of Play for a moment.
                if (EditorApplication.timeSinceStartup - editModeSince > 1.5 && !EditorApplication.isCompiling &&
                    string.IsNullOrEmpty(Load().current))
                    StartNext();
                return;
            }
            if (!EditorApplication.isPlaying)
                return;
            PromoDirector director = PromoDirector.Instance;
            bool stalled = EditorApplication.timeSinceStartup - playStartedAt > StallSeconds;
            if ((director != null && director.Finished) || stalled)
            {
                if (stalled)
                    Debug.LogWarning("PromoCapture: stopped a stalled capture.");
                EditorApplication.isPlaying = false;
            }
            else if (director != null)
                Status = $"{director.Request.scenario} {director.RecordedSeconds:F0}s / {director.Request.captureSeconds:F0}s";
        }

        private static void Complete()
        {
            PromoPrefsSnapshot.Restore();
            PromoCaptureRequest.Clear();
            Queue queue = File.Exists(QueuePath) ? Load() : new Queue();
            if (File.Exists(QueuePath))
                File.Delete(QueuePath);
            Status = "done: " + string.Join(", ", queue.done);
            Debug.Log("PromoCapture: done. " + string.Join(", ", queue.done) + " → " + OutputFolder);
        }

        // ---------------- recorder ----------------

        private static void StartRecording()
        {
            PromoDirector director = PromoDirector.Instance;
            PromoCaptureRequest request = director != null ? director.Request : PromoCaptureRequest.LoadActive();
            if (request == null)
                return;
            RecorderControllerSettings settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            MovieRecorderSettings movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Promo " + request.outputName;
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = Width, OutputHeight = Height };
            movie.CaptureAudio = true;
            movie.OutputFile = Path.Combine(OutputFolder, request.outputName).Replace('\\', '/');
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = request.frameRate;
            settings.CapFrameRate = true;
            controller = new RecorderController(settings);
            controller.PrepareRecording();
            if (controller.StartRecording())
            {
                director?.MarkRecordingStarted();
                Debug.Log("PromoCapture: recording → " + movie.OutputFile + ".mp4");
            }
            else
                Debug.LogError("PromoCapture: the recorder did not start.");
        }

        private static void StopRecording()
        {
            if (controller != null && controller.IsRecording())
                controller.StopRecording();
            controller = null;
            PromoDirector.Instance?.WriteLog();
        }

        private static void CollectEvents(string scenario)
        {
            PromoCaptureRequest request = PromoScenarios.Find(scenario ?? "");
            if (request == null)
                return;
            string from = Path.Combine(PromoCaptureRequest.Folder, request.outputName + "_events.json");
            if (File.Exists(from))
                File.Copy(from, Path.Combine(OutputFolder, request.outputName + "_events.json"), true);
        }

        private static Queue Load() => JsonUtility.FromJson<Queue>(File.ReadAllText(QueuePath));

        private static void Save(Queue queue)
        {
            Directory.CreateDirectory(PromoCaptureRequest.Folder);
            File.WriteAllText(QueuePath, JsonUtility.ToJson(queue, true));
        }
    }
}
