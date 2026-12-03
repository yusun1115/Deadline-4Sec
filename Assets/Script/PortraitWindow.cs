using UnityEngine;

namespace Deadline4Sec
{
    // Windows / standalone players only. The game is a portrait (9:16) phone
    // layout.
    // 2026-12-01: a full screen at the monitor's own (landscape) resolution
    //   stretched the layout and broke it; windows were kept 9:16.
    // 2026-12-03: on the exhibition PC (3440x1440) the 540x960 window was far too
    //   small. Now the game fills the screen's height: a borderless full screen
    //   window (FullScreenWindow) at a 9:16 resolution as tall as the display
    //   (810x1440 there). Unity letterboxes a full screen window whose resolution
    //   doesn't match the display's shape: black bars left and right, the game
    //   in the middle, not stretched, pixel for pixel when the height matches.
    //   Anything else (an old remembered window or full screen) goes back to it.
    //   Started with "-windowed": a 9:16 window as before (development).
    public sealed class PortraitWindow : MonoBehaviour
    {
        public const float Aspect = 9f / 16f;
        // Windowed: share of the desktop height the window may take (title bar, taskbar).
        public const float MaxScreenShare = 0.88f;
        private const float CheckEvery = 0.5f;
        private float nextCheck;
        private bool windowed;

#if UNITY_STANDALONE && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Attach()
        {
            GameObject go = new GameObject("Portrait Window");
            DontDestroyOnLoad(go);
            PortraitWindow window = go.AddComponent<PortraitWindow>();
            window.windowed = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-windowed") >= 0;
            window.Check();
        }
#endif

        private void Update()
        {
            if (Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + CheckEvery;
            Check();
        }

        private void Check()
        {
            int desktopWidth = Display.main.systemWidth, desktopHeight = Display.main.systemHeight;
            if (windowed)
            {
                if (!NeedsFix(Screen.fullScreenMode, Screen.width, Screen.height))
                    return;
                Vector2Int window = FitSize(desktopWidth, desktopHeight, Screen.width, Screen.height,
                    Screen.fullScreenMode != FullScreenMode.Windowed);
                Screen.SetResolution(window.x, window.y, FullScreenMode.Windowed);
                return;
            }
            if (!NeedsFullScreenFix(Screen.fullScreenMode, Screen.width, Screen.height, desktopHeight))
                return;
            Vector2Int size = FullScreenSize(desktopWidth, desktopHeight);
            Debug.Log($"PortraitWindow: {Screen.fullScreenMode} {Screen.width}x{Screen.height} -> FullScreenWindow " +
                      $"{size.x}x{size.y} (display {desktopWidth}x{desktopHeight})");
            Screen.SetResolution(size.x, size.y, FullScreenMode.FullScreenWindow);
        }

        // The 9:16 resolution as tall as the display (as wide as it, on a display
        // narrower than 9:16).
        public static Vector2Int FullScreenSize(int desktopWidth, int desktopHeight)
        {
            int h = Mathf.Max(480, desktopHeight);
            int w = Mathf.RoundToInt(h * Aspect);
            if (desktopWidth > 0 && w > desktopWidth)
            {
                w = desktopWidth;
                h = Mathf.RoundToInt(w / Aspect);
            }
            return new Vector2Int(w, h);
        }

        // Not the full screen window, not 9:16, or well short of the display's
        // height. (A resolution Unity rounds a pixel or two is left alone, so it
        // is never asked for again and again.)
        public static bool NeedsFullScreenFix(FullScreenMode mode, int width, int height, int desktopHeight)
        {
            if (mode != FullScreenMode.FullScreenWindow)
                return true;
            if (width <= 0 || height <= 0)
                return false;
            if (Mathf.Abs(width / (float)height - Aspect) > Aspect * 0.02f)
                return true;
            return desktopHeight > 0 && height < desktopHeight * 0.9f;
        }

        // Windowed (-windowed): full screen of any kind, or a window more than 2% off 9:16.
        public static bool NeedsFix(FullScreenMode mode, int width, int height)
        {
            if (mode != FullScreenMode.Windowed)
                return true;
            if (width <= 0 || height <= 0)
                return false;
            return Mathf.Abs(width / (float)height - Aspect) > Aspect * 0.02f;
        }

        // Windowed: a 9:16 window as tall as the current one (from a full
        // screen: as tall as fits), never taller than MaxScreenShare of the desktop.
        public static Vector2Int FitSize(int desktopWidth, int desktopHeight, int width, int height, bool fromFullScreen)
        {
            int limit = Mathf.Max(480, Mathf.FloorToInt(desktopHeight * MaxScreenShare));
            int h = fromFullScreen ? limit : Mathf.Clamp(height, 480, limit);
            int w = Mathf.RoundToInt(h * Aspect);
            if (desktopWidth > 0 && w > desktopWidth)
            {
                w = desktopWidth;
                h = Mathf.RoundToInt(w / Aspect);
            }
            return new Vector2Int(w, h);
        }
    }
}
