using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadline4Sec.AcceptanceTests
{
    // Play test feedback (2026-12-01): a ground enemy's side attack reaches a
    // runner passing beside it a little later, and the Windows player stays a
    // portrait 9:16 window (full screen broke the layout).
    public sealed class PlaytestTuningAcceptanceTests
    {
        private static Type T(string name) => Type.GetType("Deadline4Sec." + name + ", Assembly-CSharp");

        [Test]
        public void TheSideAttackReachesForwardLess()
        {
            GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Enemy/Enemy.prefab");
            Component[] zones = enemy.GetComponentsInChildren(T("EnemyAttackZone"), true);
            Component[] sides = zones.Where(z => T("EnemyAttackZone").GetProperty("Type").GetValue(z).ToString() == "GroundSide").ToArray();
            Assert.AreEqual(2, sides.Length);
            foreach (Component side in sides)
            {
                BoxCollider box = side.GetComponent<BoxCollider>();
                float front = side.transform.localPosition.z + box.center.z - box.size.z * 0.5f;
                float back = side.transform.localPosition.z + box.center.z + box.size.z * 0.5f;
                Assert.AreEqual(-0.75f, front, 0.001f, side.name + ": reaches 0.75 m ahead of the enemy (was 1.5 m).");
                Assert.AreEqual(1.5f, back, 0.001f, side.name + ": as far behind as before.");
            }
        }

        [Test]
        public void TheGameFillsTheDisplaysHeightAt9By16()
        {
            Type window = T("PortraitWindow");
            Func<int, int, Vector2Int> full = (dw, dh) =>
                (Vector2Int)window.GetMethod("FullScreenSize").Invoke(null, new object[] { dw, dh });
            Func<FullScreenMode, int, int, int, bool> needsFullFix = (mode, w, h, dh) =>
                (bool)window.GetMethod("NeedsFullScreenFix").Invoke(null, new object[] { mode, w, h, dh });

            // The exhibition PC: 810x1440 in the middle of 3440x1440, pixel for pixel.
            Assert.AreEqual(new Vector2Int(810, 1440), full(3440, 1440));
            Assert.AreEqual(new Vector2Int(608, 1080), full(1920, 1080));
            Assert.AreEqual(new Vector2Int(1080, 1920), full(1080, 1920), "A portrait display: all of it.");
            Assert.AreEqual(new Vector2Int(900, 1600), full(900, 2000), "Narrower than 9:16: as wide as it.");

            Assert.IsFalse(needsFullFix(FullScreenMode.FullScreenWindow, 810, 1440, 1440), "Right as it is.");
            Assert.IsFalse(needsFullFix(FullScreenMode.FullScreenWindow, 809, 1440, 1440), "A pixel off: left alone.");
            Assert.IsTrue(needsFullFix(FullScreenMode.FullScreenWindow, 3440, 1440, 1440), "Stretched over the monitor.");
            Assert.IsTrue(needsFullFix(FullScreenMode.Windowed, 540, 960, 1440), "The old small window.");
            Assert.IsTrue(needsFullFix(FullScreenMode.ExclusiveFullScreen, 810, 1440, 1440));
            Assert.IsTrue(needsFullFix(FullScreenMode.FullScreenWindow, 540, 960, 1440), "Too small for the display.");
        }

        // Development (-windowed): a 9:16 window.
        [Test]
        public void TheWindowGoesBackToPortrait()
        {
            Type window = T("PortraitWindow");
            Func<FullScreenMode, int, int, bool> needsFix = (mode, w, h) =>
                (bool)window.GetMethod("NeedsFix").Invoke(null, new object[] { mode, w, h });
            Func<int, int, int, int, bool, Vector2Int> fit = (dw, dh, w, h, full) =>
                (Vector2Int)window.GetMethod("FitSize").Invoke(null, new object[] { dw, dh, w, h, full });

            Assert.IsFalse(needsFix(FullScreenMode.Windowed, 540, 960), "The 540x960 window is right.");
            Assert.IsTrue(needsFix(FullScreenMode.FullScreenWindow, 1920, 1080), "Full screen goes back.");
            Assert.IsTrue(needsFix(FullScreenMode.ExclusiveFullScreen, 1080, 1920));
            Assert.IsTrue(needsFix(FullScreenMode.Windowed, 1920, 1027), "A maximised window goes back.");

            foreach (var desktop in new[] { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(1366, 768), new Vector2Int(1080, 1920) })
            {
                Vector2Int size = fit(desktop.x, desktop.y, 1920, 1080, true);
                Assert.AreEqual(9f / 16f, size.x / (float)size.y, 0.01f, "9:16 on " + desktop);
                Assert.LessOrEqual(size.y, desktop.y * 0.88f + 1f, "Fits the desktop " + desktop);
                Assert.LessOrEqual(size.x, desktop.x);
            }
            Vector2Int same = fit(2560, 1440, 600, 960, false);
            Assert.AreEqual(new Vector2Int(540, 960), same, "A window keeps its height, takes the width of 9:16.");
        }

        [Test]
        public void TheWindowsBuildIsALetterboxedFullScreen()
        {
            FullScreenMode mode = PlayerSettings.fullScreenMode;
            int width = PlayerSettings.defaultScreenWidth, height = PlayerSettings.defaultScreenHeight;
            bool resizable = PlayerSettings.resizableWindow, fullSwitch = PlayerSettings.allowFullscreenSwitch;
            bool native = PlayerSettings.defaultIsNativeResolution;
            bool defaultApis = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64);
            UnityEngine.Rendering.GraphicsDeviceType[] apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            try
            {
                Type build = Type.GetType("Deadline4Sec.Editor.WindowsBuild, Assembly-CSharp-Editor");
                build.GetMethod("ApplyWindowSettings", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
                Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64));
                CollectionAssert.AreEqual(new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 },
                    PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64),
                    "Direct3D 11: Direct3D 12 drew the letterboxed full screen far too dark (2026-12-03).");
                Assert.AreEqual(FullScreenMode.FullScreenWindow, PlayerSettings.fullScreenMode, "Borderless full screen, letterboxed.");
                Assert.IsFalse(PlayerSettings.defaultIsNativeResolution, "Never the monitor's own landscape resolution.");
                Assert.AreEqual(540, PlayerSettings.defaultScreenWidth);
                Assert.AreEqual(960, PlayerSettings.defaultScreenHeight);
                Assert.IsFalse(PlayerSettings.resizableWindow, "No resizing / maximising.");
                Assert.IsFalse(PlayerSettings.allowFullscreenSwitch, "No Alt+Enter.");
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, defaultApis);
                PlayerSettings.defaultIsNativeResolution = native;
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.resizableWindow = resizable;
                PlayerSettings.allowFullscreenSwitch = fullSwitch;
            }
        }
    }
}
