using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Deadline4Sec.EditorTools.Promo
{
    // Promo capture plays real runs, which save records, coins, stats, quests.
    // This keeps the PlayerPrefs as they were: a snapshot (through the
    // PlayerPrefs API, which is what the editor actually uses) before Play,
    // put back after. The key names come from the editor's registry entry.
    public static class PromoPrefsSnapshot
    {
        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string type; // int, float, string, none
            public int i;
            public float f;
            public string s;
        }

        [Serializable]
        private sealed class Snapshot
        {
            public List<Entry> entries = new List<Entry>();
        }

        private const string Sentinel = "\u0001promo-sentinel\u0001";

        public static string SnapshotPath => Path.Combine(Deadline4Sec.Dev.Promo.PromoCaptureRequest.Folder, "prefs_snapshot.json");
        public static bool HasSnapshot => File.Exists(SnapshotPath);

        public static int Take()
        {
            Snapshot snapshot = new Snapshot();
            foreach (string key in KeyNames())
            {
                Entry entry = new Entry { key = key, type = "none" };
                if (PlayerPrefs.HasKey(key))
                {
                    string s = PlayerPrefs.GetString(key, Sentinel);
                    int a = PlayerPrefs.GetInt(key, int.MinValue), b = PlayerPrefs.GetInt(key, int.MaxValue);
                    float f = PlayerPrefs.GetFloat(key, float.NaN);
                    if (s != Sentinel)
                    {
                        entry.type = "string";
                        entry.s = s;
                    }
                    else if (a == b)
                    {
                        entry.type = "int";
                        entry.i = a;
                    }
                    else if (!float.IsNaN(f))
                    {
                        entry.type = "float";
                        entry.f = f;
                    }
                }
                snapshot.entries.Add(entry);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(SnapshotPath));
            File.WriteAllText(SnapshotPath, JsonUtility.ToJson(snapshot, true));
            return snapshot.entries.Count;
        }

        public static int Restore()
        {
            if (!HasSnapshot)
                return 0;
            Snapshot snapshot = JsonUtility.FromJson<Snapshot>(File.ReadAllText(SnapshotPath));
            foreach (Entry entry in snapshot.entries)
            {
                switch (entry.type)
                {
                    case "int": PlayerPrefs.SetInt(entry.key, entry.i); break;
                    case "float": PlayerPrefs.SetFloat(entry.key, entry.f); break;
                    case "string": PlayerPrefs.SetString(entry.key, entry.s); break;
                    default: PlayerPrefs.DeleteKey(entry.key); break;
                }
            }
            PlayerPrefs.Save();
            File.Delete(SnapshotPath);
            return snapshot.entries.Count;
        }

        // Value names under HKCU\Software\Unity\UnityEditor\<company>\<product>
        // ("Key_h12345"), plus the keys a run writes that may be new.
        private static IEnumerable<string> KeyNames()
        {
            HashSet<string> keys = new HashSet<string>
            {
                RecordKeys.BestScore(GameMode.Deadline), RecordKeys.BestDistance(GameMode.Deadline),
                RecordKeys.BestCombo(GameMode.Deadline), "TotalCoins", "EquippedWeaponSkin"
            };
            try
            {
                string path = $@"HKCU\Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}";
                ProcessStartInfo info = new ProcessStartInfo("reg", $"query \"{path}\"")
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process process = Process.Start(info))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit(5000);
                    foreach (Match match in Regex.Matches(output, @"^\s{4}(.+?)_h\d+\s+REG_", RegexOptions.Multiline))
                        keys.Add(match.Groups[1].Value);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("PromoCapture: PlayerPrefs key list unavailable: " + e.Message);
            }
            return keys;
        }
    }
}
