#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace Deadline4Sec.Dev.Promo
{
    // Promo trailer capture (2026-11-27): what one recording session stages.
    // Written by the editor's Promo Capture window to Temp/PromoCapture/request.json
    // before Play; PromoDirector reads it when the scene loads. No file: the game
    // plays as usual. Editor only, never in builds.
    [Serializable]
    public sealed class PromoCaptureRequest
    {
        public string scenario = "Core";
        // Clip file name (no extension) under Recordings/Promo.
        public string outputName = "Core";
        // AreaType name the run starts in (SoulRailway, BrokenCathedral, ClockworkAbyss).
        public string startArea = "SoulRailway";
        // Weapon skin shown (GameExtrasCatalog index); -1 keeps the equipped one.
        public int skinIndex = -1;
        // Ordinary pattern pool kept to these name parts (empty: the area's own pool).
        public string[] patternFilter = new string[0];
        // The area's signature section (wall run / air route) comes early and often.
        public bool specialSoon;
        // Patterns per area before the transition (0: the area's own length).
        public int areaPatterns;
        // Every power-up on the course becomes a Reaper Rush pickup.
        public bool reaperRushPickups;
        // The autopilot jumps onto ground enemies in its lane (Stomp).
        public bool preferStomp;
        // Exhibition flow: the run ends, NEW BEST, nickname, the ranking.
        public bool exhibitionResult;
        public float playSecondsBeforeDeath = 40f;
        public string nickname = "REAPER";
        // Seconds of video; the exhibition scenario ends on the ranking instead.
        public float captureSeconds = 90f;
        public int frameRate = 60;

        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "PromoCapture"));
        public static string RequestPath => Path.Combine(Folder, "request.json");

        public static PromoCaptureRequest LoadActive()
        {
            try
            {
                return File.Exists(RequestPath) ? JsonUtility.FromJson<PromoCaptureRequest>(File.ReadAllText(RequestPath)) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("PromoCapture: unreadable request: " + e.Message);
                return null;
            }
        }

        public void Save()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(RequestPath, JsonUtility.ToJson(this, true));
        }

        public static void Clear()
        {
            if (File.Exists(RequestPath))
                File.Delete(RequestPath);
        }

        public PromoCaptureRequest Clone() => JsonUtility.FromJson<PromoCaptureRequest>(JsonUtility.ToJson(this));
    }
}
#endif
