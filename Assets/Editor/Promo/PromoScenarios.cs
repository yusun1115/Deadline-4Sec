using System.Collections.Generic;
using System.Linq;
using Deadline4Sec.Dev.Promo;

namespace Deadline4Sec.EditorTools.Promo
{
    // The trailer's gameplay clips (게임 홍보영상 구현 구성안-가로.md, section 20),
    // grouped into a few long takes; the event log finds the cuts in each.
    public static class PromoScenarios
    {
        private static readonly string[] AttackPatterns =
            { "LaneAttack", "Crossfire", "Gauntlet", "AirCombo", "AirLadder", "Stomp", "MixedRisk", "LaneBlocker_Enemy" };

        public static readonly PromoCaptureRequest[] All =
        {
            // Timer, kill / near miss resets, lane attack, jump, slide, stomp, homing chains.
            new PromoCaptureRequest { scenario = "Core", outputName = "Core", skinIndex = 0, captureSeconds = 120f },
            // Stomp: jumping onto ground enemies.
            new PromoCaptureRequest { scenario = "Stomp", outputName = "Stomp", skinIndex = 0, preferStomp = true, areaPatterns = 999,
                captureSeconds = 50f, patternFilter = new[] { "Stomp", "AirCombo", "AirLadder" } },
            // Reaper Rush: the pickup, the burst of speed.
            new PromoCaptureRequest { scenario = "ReaperRush", outputName = "ReaperRush", skinIndex = 0, reaperRushPickups = true, captureSeconds = 90f },
            // Soul Railway: trains, train ramps, running on the roofs.
            new PromoCaptureRequest { scenario = "Railway", outputName = "Railway", skinIndex = 0, areaPatterns = 999, captureSeconds = 60f,
                patternFilter = new[] { "Train", "RampRun", "LaneAttack", "AirCombo" } },
            // Broken Cathedral: wall runs and wall switches.
            new PromoCaptureRequest { scenario = "Cathedral", outputName = "Cathedral", skinIndex = 0, startArea = "BrokenCathedral",
                specialSoon = true, areaPatterns = 999, captureSeconds = 75f },
            // Clockwork Abyss: the air route up to the upper deck.
            new PromoCaptureRequest { scenario = "Clockwork", outputName = "Clockwork", skinIndex = 0, startArea = "ClockworkAbyss",
                specialSoon = true, areaPatterns = 999, captureSeconds = 75f },
            // Weapon skins (GameExtrasCatalog: 1 STARLIGHT, 2 FROST BITE, 4 CYBER DEATH, 5 ECLIPSE).
            new PromoCaptureRequest { scenario = "Skin_Starlight", outputName = "Skin_Starlight", skinIndex = 1, captureSeconds = 45f, patternFilter = AttackPatterns },
            new PromoCaptureRequest { scenario = "Skin_CyberDeath", outputName = "Skin_CyberDeath", skinIndex = 4, captureSeconds = 45f, patternFilter = AttackPatterns },
            new PromoCaptureRequest { scenario = "Skin_Eclipse", outputName = "Skin_Eclipse", skinIndex = 5, captureSeconds = 45f, patternFilter = AttackPatterns },
            new PromoCaptureRequest { scenario = "Skin_FrostBite", outputName = "Skin_FrostBite", skinIndex = 2, captureSeconds = 45f, patternFilter = AttackPatterns },
            // Game over, NEW BEST, the exhibition ranking with YOU third.
            new PromoCaptureRequest { scenario = "Result", outputName = "Result", skinIndex = 0, exhibitionResult = true,
                playSecondsBeforeDeath = 45f, nickname = "REAPER", captureSeconds = 180f },
        };

        public static IEnumerable<string> Names => All.Select(s => s.scenario);

        public static PromoCaptureRequest Find(string name) =>
            All.FirstOrDefault(s => s.scenario == name)?.Clone();
    }
}
