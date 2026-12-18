using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using static Deadline4Sec.EditorTools.Trailer.TrailerTimeline;

namespace Deadline4Sec.EditorTools.Trailer
{
    // The trailer's sound (ffmpeg only): the in-game BGM from its start — it
    // builds, then drops at 14.73 s; started 0.84 s late so the drop lands on
    // the homing-chain cut (2026-11-30 request) — a little lower under the
    // result, cut by the slash with a muffled tail under the logo; plus
    // synthesized SFX (clock ticks, slashes, impacts, whooshes) on the edit's
    // moments. Then the rendered video and this mix are muxed into
    // Recordings/Trailer/Deadline4Sec_Trailer.mp4.
    public static class TrailerAudio
    {
        private const string Bgm = "Assets/Sound/BGM/BGM_InGame.mp3";
        // Where the BGM drops (bass onset, measured) and where that lands in the edit.
        private const float BgmDrop = 14.73f;
        public static float DropAt => C0 + 13 * Beat; // the 8-kill homing chain
        private static float MusicDelay => DropAt - BgmDrop;
        public static string AudioPath => Path.Combine(TrailerExporter.OutputFolder, "trailer_audio.wav");
        public static string FinalPath => Path.Combine(TrailerExporter.OutputFolder, "Deadline4Sec_Trailer.mp4");
        private static string SfxFolder => Path.Combine(TrailerSources.ProjectRoot, "Temp", "Trailer", "sfx");

        // name → ffmpeg aevalsrc expression and length (s).
        private static readonly Dictionary<string, (string expr, float length)> Sfx = new Dictionary<string, (string, float)>
        {
            ["tick"] = ("0.8*sin(2*PI*2400*t)*exp(-t*70)+0.35*sin(2*PI*4800*t)*exp(-t*120)+0.25*(random(0)*2-1)*exp(-t*300)", 0.12f),
            ["tock"] = ("0.8*sin(2*PI*1600*t)*exp(-t*60)+0.3*sin(2*PI*3200*t)*exp(-t*110)+0.25*(random(0)*2-1)*exp(-t*300)", 0.12f),
            ["slash"] = ("0.55*(random(0)*2-1)*exp(-t*11)*(1-exp(-t*90))+0.28*sin(2*PI*3150*t)*exp(-t*7)+0.18*sin(2*PI*4720*t)*exp(-t*9)", 0.6f),
            ["whoosh"] = ("0.5*(random(0)*2-1)*sin(PI*t/0.35)*sin(PI*t/0.35)", 0.35f),
            ["impact"] = ("0.95*sin(2*PI*(48+30*exp(-t*12))*t)*exp(-t*4.5)+0.35*(random(0)*2-1)*exp(-t*25)", 1.2f),
            ["hit"] = ("0.7*sin(2*PI*(90+120*exp(-t*30))*t)*exp(-t*14)+0.45*(random(0)*2-1)*exp(-t*40)", 0.35f),
            ["riser"] = ("0.35*(random(0)*2-1)*(t/0.9)*(t/0.9)", 0.9f),
        };

        // (time, sfx, gain dB)
        private static List<(float t, string name, float db)> Cues()
        {
            var cues = new List<(float, string, float)>();
            float[] ticks = { 0.35f, 0.95f, 1.55f, 2.15f, 2.75f, 3.15f };
            for (int i = 0; i < ticks.Length; i++)
                cues.Add((ticks[i], i % 2 == 0 ? "tick" : "tock", -4f));
            cues.Add((2.9f, "riser", -10f));
            cues.Add((3.55f, "slash", -2f));
            cues.Add((3.88f, "impact", -3f));
            // The rule: kill, cut, near miss.
            cues.Add((B0 + 2.85f, "hit", -2f));
            cues.Add((B0 + 3.2f, "whoosh", -8f));
            cues.Add((B0 + 3.2f + 1.08f, "whoosh", -4f));
            cues.Add((B0 + 3.2f + 1.08f, "hit", -6f));
            // The montage starts; the BGM drops on the homing chain.
            cues.Add((C0, "impact", -8f));
            cues.Add((DropAt, "impact", -4f));
            cues.Add((C0 + 0.38f, "slash", -8f));
            cues.Add((C0 + 0.87f, "slash", -8f));
            cues.Add((C0 + 7 * Beat + 0.28f, "hit", -3f)); // stomp
            // Reaper Rush pickup.
            cues.Add((D0 + 1.28f, "impact", -3f));
            cues.Add((D0 + 1.28f, "slash", -5f));
            // Area wipes.
            for (int i = 1; i <= 2; i++)
                cues.Add((E0 + i * 10 * Beat - 0.22f, "whoosh", -5f));
            // Skins: each becomes active with a slash.
            for (int i = 0; i < 3; i++)
                cues.Add((F0 + Beat + i * 5 * Beat, "slash", -7f));
            // Climax cuts.
            for (int i = 0; i < 8; i++)
                cues.Add((G0 + i * 1.5f * Beat, i % 2 == 0 ? "hit" : "whoosh", -8f));
            cues.Add((H0, "impact", -6f));
            // The ending: scythe slash, the screen tears open.
            cues.Add((I0 - 0.9f, "riser", -9f));
            cues.Add((I0 + 0.15f, "slash", 0f));
            cues.Add((I0 + 0.37f, "impact", 0f));
            cues.Add((I0 + 0.75f, "whoosh", -9f));
            return cues;
        }

        [MenuItem("Deadline 4 Sec/Promo Capture/Build Trailer Audio + Mux")]
        public static void BuildAndMux()
        {
            Build();
            Mux();
        }

        public static void Build()
        {
            Directory.CreateDirectory(SfxFolder);
            Directory.CreateDirectory(TrailerExporter.OutputFolder);
            foreach (var pair in Sfx)
            {
                string path = Path.Combine(SfxFolder, pair.Key + ".wav");
                TrailerSources.Run(Ffmpeg.Exe, string.Format(CultureInfo.InvariantCulture,
                    "-hide_banner -loglevel error -y -f lavfi -i \"aevalsrc='{0}':s=48000:d={1:F3}\" -ac 2 \"{2}\"",
                    pair.Value.expr, pair.Value.length, path));
            }

            var inputs = new List<string> { Path.Combine(TrailerSources.ProjectRoot, Bgm) }; // 0
            var f = new StringBuilder();
            string N(float v) => v.ToString("F3", CultureInfo.InvariantCulture);
            int Ms(float v) => Mathf.RoundToInt(v * 1000f);
            float delay = MusicDelay;
            float cutAt = I0 - delay;          // song time at the slash
            float duckAt = H0 - delay;         // song time at the result
            float tailFrom = I0 + 0.3f - delay;
            const string Stereo = "aformat=sample_rates=48000:channel_layouts=stereo";
            f.Append("[0:a]asplit=2[song][after];");
            // The BGM from its first note; a little lower under the result; cut by the slash.
            f.Append($"[song]atrim=0:{N(cutAt)},asetpts=PTS-STARTPTS,volume='if(gte(t,{N(duckAt)}),0.7,1)':eval=frame," +
                $"afade=t=out:st={N(cutAt - 0.04f)}:d=0.04,adelay={Ms(delay)}|{Ms(delay)},{Stereo}[bgm];");
            // Under the logo: the same music, muffled, fading away.
            f.Append($"[after]atrim={N(tailFrom)}:{N(tailFrom + 4.8f)},asetpts=PTS-STARTPTS,lowpass=f=520,volume=-7dB," +
                $"afade=t=in:d=0.35,afade=t=out:st=2.6:d=2.1,adelay={Ms(I0 + 0.3f)}|{Ms(I0 + 0.3f)},{Stereo}[tail];");
            var labels = new List<string> { "[bgm]", "[tail]" };
            var cues = Cues();
            for (int i = 0; i < cues.Count; i++)
            {
                inputs.Add(Path.Combine(SfxFolder, cues[i].name + ".wav"));
                int index = inputs.Count - 1;
                f.Append($"[{index}:a]volume={cues[i].db.ToString("F1", CultureInfo.InvariantCulture)}dB,adelay={Ms(cues[i].t)}|{Ms(cues[i].t)}[s{i}];");
                labels.Add($"[s{i}]");
            }
            f.Append(string.Join("", labels));
            f.Append($"amix=inputs={labels.Count}:normalize=0:duration=longest,atrim=0:{N(Duration)},afade=t=out:st={N(Duration - 0.8f)}:d=0.8,loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000[out]");

            string script = Path.Combine(SfxFolder, "mix.txt");
            File.WriteAllText(script, f.ToString());
            var args = new StringBuilder("-hide_banner -loglevel error -y ");
            foreach (string input in inputs)
                args.Append($"-i \"{input}\" ");
            // "-/option file" reads the option's value from a file (ffmpeg 7+).
            args.Append($"-/filter_complex \"{script}\" -map \"[out]\" -ar 48000 \"{AudioPath}\"");
            TrailerSources.Run(Ffmpeg.Exe, args.ToString());
            Debug.Log("Trailer: audio → " + AudioPath);
        }

        public static void Mux()
        {
            TrailerSources.Run(Ffmpeg.Exe,
                $"-hide_banner -loglevel error -y -i \"{TrailerExporter.VideoPath}\" -i \"{AudioPath}\" -map 0:v -map 1:a -c:v copy -c:a aac -b:a 256k -shortest -movflags +faststart \"{FinalPath}\"");
            Debug.Log("Trailer: final → " + FinalPath);
        }
    }
}
