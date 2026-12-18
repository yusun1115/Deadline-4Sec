using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Deadline4Sec.EditorTools.Trailer
{
    // Renders TrailerTimeline: single PNG frames for review, or the whole
    // video (60 fps, piped raw into ffmpeg → Recordings/Trailer/trailer_video.mp4).
    //
    // The video renders in Play mode on an empty scene, one trailer frame per
    // player frame (2026-11-28): in Edit mode the GPU frame never ends between
    // renders, so D3D12 kept every texture upload and readback until shared
    // memory ran out and the editor crashed. A player frame releases them.
    [InitializeOnLoad]
    public static class TrailerExporter
    {
        public const int Fps = 60;
        private const string PendingKey = "Deadline4Sec.Trailer.PendingRender";
        private const string ReturnSceneKey = "Deadline4Sec.Trailer.ReturnScene";

        public static string OutputFolder => Path.Combine(TrailerSources.ProjectRoot, "Recordings", "Trailer");
        public static string VideoPath => Path.Combine(OutputFolder, "trailer_video.mp4");
        public static string StatusPath => Path.Combine(TrailerSources.ProjectRoot, "Temp", "Trailer", "render_status.txt");

        private static TrailerSources sources;
        private static TrailerCanvas canvas;
        private static TrailerTimeline timeline;
        private static Process encoder;
        private static Stream encoderInput;
        private static int frame, lastFrame;
        private static double startedAt;

        public static bool Rendering => encoder != null;
        public static string Progress { get; private set; } = "";

        static TrailerExporter()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        // Extracts the footage the timeline uses (once).
        public static int Prepare()
        {
            using (TrailerSources s = new TrailerSources())
            {
                new TrailerTimeline(s);
                return s.Extract();
            }
        }

        // PNGs of the given times (s) into a folder; returns the paths.
        public static string[] Preview(string folder, float scale, params float[] times)
        {
            Directory.CreateDirectory(folder);
            string[] paths = new string[times.Length];
            using (TrailerSources s = new TrailerSources())
            using (TrailerCanvas cv = new TrailerCanvas(scale))
            {
                TrailerTimeline tl = new TrailerTimeline(s);
                s.Extract();
                for (int i = 0; i < times.Length; i++)
                {
                    tl.Draw(cv, times[i]);
                    paths[i] = Path.Combine(folder, "t" + times[i].ToString("00.000", CultureInfo.InvariantCulture) + ".png");
                    cv.SavePng(paths[i]);
                }
            }
            return paths;
        }

        [MenuItem("Deadline 4 Sec/Promo Capture/Render Trailer Video")]
        public static void RenderVideo() => RenderVideo(0f, TrailerTimeline.Duration);

        // Saves the request, opens an empty scene and enters Play; the render
        // starts when Play has begun (after the domain reload).
        public static void RenderVideo(float from, float to)
        {
            if (Rendering || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Prepare();
            SessionState.SetString(ReturnSceneKey, EditorSceneManager.GetActiveScene().path);
            SessionState.SetString(PendingKey, from.ToString(CultureInfo.InvariantCulture) + ";" + to.ToString(CultureInfo.InvariantCulture));
            WriteStatus("starting");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            string pending = SessionState.GetString(PendingKey, "");
            if (change == PlayModeStateChange.EnteredPlayMode && pending.Length > 0)
            {
                string[] parts = pending.Split(';');
                Begin(float.Parse(parts[0], CultureInfo.InvariantCulture), float.Parse(parts[1], CultureInfo.InvariantCulture));
            }
            else if (change == PlayModeStateChange.ExitingPlayMode && Rendering)
                Finish(false);
            else if (change == PlayModeStateChange.EnteredEditMode && pending.Length > 0)
            {
                SessionState.EraseString(PendingKey);
                string scene = SessionState.GetString(ReturnSceneKey, "");
                if (!string.IsNullOrEmpty(scene))
                    EditorSceneManager.OpenScene(scene);
            }
        }

        private static void Begin(float from, float to)
        {
            sources = new TrailerSources();
            timeline = new TrailerTimeline(sources);
            canvas = new TrailerCanvas(1f);
            Directory.CreateDirectory(OutputFolder);
            string args = string.Format(CultureInfo.InvariantCulture,
                "-hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s {0}x{1} -r {2} -i - " +
                "-vf vflip -c:v libx264 -preset medium -crf 14 -pix_fmt yuv420p -movflags +faststart \"{3}\"",
                canvas.PixelWidth, canvas.PixelHeight, Fps, VideoPath);
            encoder = Process.Start(new ProcessStartInfo(Ffmpeg.Exe, args)
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            encoder.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Debug.LogWarning("ffmpeg: " + e.Data); };
            encoder.BeginErrorReadLine();
            encoderInput = encoder.StandardInput.BaseStream;
            frame = Mathf.RoundToInt(from * Fps);
            lastFrame = Mathf.RoundToInt(to * Fps);
            startedAt = EditorApplication.timeSinceStartup;
            EditorApplication.update += Step;
            Debug.Log($"Trailer: rendering frames {frame}–{lastFrame} → {VideoPath}");
        }

        public static void Abort()
        {
            if (Rendering)
                Finish(false);
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
        }

        // One trailer frame per editor update (one per player frame in Play).
        private static void Step()
        {
            try
            {
                timeline.Draw(canvas, frame / (float)Fps);
                byte[] bytes = canvas.EndFrame();
                encoderInput.Write(bytes, 0, bytes.Length);
                frame++;
                if (frame % 30 == 0 || frame >= lastFrame)
                {
                    Progress = $"{frame}/{lastFrame} frames, {EditorApplication.timeSinceStartup - startedAt:F0}s";
                    WriteStatus(Progress);
                }
                if (frame >= lastFrame)
                {
                    Finish(true);
                    EditorApplication.isPlaying = false;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Finish(false);
                EditorApplication.isPlaying = false;
            }
        }

        private static void Finish(bool ok)
        {
            EditorApplication.update -= Step;
            try
            {
                encoderInput?.Flush();
                encoderInput?.Close();
                encoder?.WaitForExit(120000);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            encoder?.Dispose();
            encoder = null;
            encoderInput = null;
            canvas?.Dispose();
            sources?.Dispose();
            canvas = null;
            sources = null;
            Progress = ok ? "done: " + VideoPath : "aborted at frame " + frame;
            WriteStatus(Progress);
            Debug.Log("Trailer: " + Progress);
        }

        private static void WriteStatus(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatusPath));
            File.WriteAllText(StatusPath, text);
        }
    }
}
