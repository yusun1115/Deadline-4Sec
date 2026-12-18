using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Deadline4Sec.EditorTools.Trailer
{
    // The trailer's footage: ranges of the promo captures (Recordings/Promo),
    // extracted once as 60 fps JPG frames into Temp/Trailer/src/<id>, and the
    // still art (logo, key art). Frames load into one reused texture per
    // on-screen element.
    public sealed class TrailerSources : IDisposable
    {
        public const int Fps = 60;

        public sealed class Clip
        {
            public string file;
            public float start;
            public float duration;
            public string Id => $"{file}_{start.ToString("F2", CultureInfo.InvariantCulture)}_{duration.ToString("F2", CultureInfo.InvariantCulture)}";
            public string Folder => Path.Combine(FramesRoot, Id);
            public int FrameCount => Mathf.CeilToInt(duration * Fps);
        }

        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static string RecordingsFolder => Path.Combine(ProjectRoot, "Recordings", "Promo");
        public static string FramesRoot => Path.Combine(ProjectRoot, "Temp", "Trailer", "src");

        private readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        private readonly Dictionary<string, Texture2D> slots = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, string> slotFrame = new Dictionary<string, string>();
        private readonly Dictionary<string, Texture2D> stills = new Dictionary<string, Texture2D>();

        public Clip Get(string file, float start, float duration)
        {
            Clip clip = new Clip { file = file, start = start, duration = duration };
            if (!clips.TryGetValue(clip.Id, out Clip known))
                clips[clip.Id] = known = clip;
            return known;
        }

        public IEnumerable<Clip> All => clips.Values;

        // Extracts every clip not extracted yet. Returns how many were made.
        public int Extract()
        {
            int made = 0;
            foreach (Clip clip in clips.Values)
            {
                string done = Path.Combine(clip.Folder, ".done");
                if (File.Exists(done))
                    continue;
                Directory.CreateDirectory(clip.Folder);
                string input = Path.Combine(RecordingsFolder, clip.file + ".mp4");
                string args = string.Format(CultureInfo.InvariantCulture,
                    "-hide_banner -loglevel error -y -ss {0:F3} -i \"{1}\" -t {2:F3} -vf fps={3} -q:v 2 \"{4}\"",
                    clip.start, input, clip.duration + 0.1f, Fps, Path.Combine(clip.Folder, "%05d.jpg"));
                Run(Ffmpeg.Exe, args);
                File.WriteAllText(done, "");
                made++;
            }
            return made;
        }

        // The frame of a clip at a local time (held on the first / last frame
        // outside the range), in the texture of one on-screen slot.
        public Texture2D Frame(string slot, Clip clip, float localTime)
        {
            // One texture per clip: panels showing the same footage share the upload.
            slot = clip.Id;
            int index = Mathf.Clamp(Mathf.FloorToInt(localTime * Fps + 0.001f), 0, clip.FrameCount - 1) + 1;
            string path = Path.Combine(clip.Folder, index.ToString("00000") + ".jpg");
            if (!File.Exists(path))
            {
                // The last frame or two can be missing (container end).
                for (int i = index - 1; i >= 1 && !File.Exists(path); i--)
                    path = Path.Combine(clip.Folder, i.ToString("00000") + ".jpg");
            }
            if (!slots.TryGetValue(slot, out Texture2D texture))
            {
                texture = new Texture2D(2, 2, TextureFormat.RGB24, false, false) { name = slot, wrapMode = TextureWrapMode.Clamp };
                slots[slot] = texture;
            }
            if (!slotFrame.TryGetValue(slot, out string shown) || shown != path)
            {
                texture.LoadImage(File.ReadAllBytes(path));
                slotFrame[slot] = path;
            }
            return texture;
        }

        public Texture2D Still(string assetPath)
        {
            if (stills.TryGetValue(assetPath, out Texture2D texture))
                return texture;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, false) { name = assetPath, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            texture.LoadImage(File.ReadAllBytes(Path.Combine(ProjectRoot, assetPath)));
            stills[assetPath] = texture;
            return texture;
        }

        public void Dispose()
        {
            foreach (Texture2D t in slots.Values)
                Object.DestroyImmediate(t);
            foreach (Texture2D t in stills.Values)
                Object.DestroyImmediate(t);
        }

        public static string Run(string exe, string args)
        {
            ProcessStartInfo info = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(info))
            {
                string err = p.StandardError.ReadToEnd();
                p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0)
                    Debug.LogError($"Trailer: {Path.GetFileName(exe)} failed ({p.ExitCode}): {err}\n{args}");
                return err;
            }
        }
    }

    public static class Ffmpeg
    {
        private static string exe;

        public static string Exe
        {
            get
            {
                if (exe != null)
                    return exe;
                string winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "WinGet", "Packages");
                if (Directory.Exists(winget))
                    foreach (string dir in Directory.GetDirectories(winget, "Gyan.FFmpeg*"))
                        foreach (string candidate in Directory.GetFiles(dir, "ffmpeg.exe", SearchOption.AllDirectories))
                            return exe = candidate;
                return exe = "ffmpeg";
            }
        }
    }
}
