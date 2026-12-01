using UnityEngine;

namespace Deadline4Sec
{
    // Windows / standalone players only (2026-12-01): the game is a portrait
    // phone layout, and a full screen (Alt+Enter, or the full screen Unity
    // remembers from an earlier run) stretched it onto a landscape monitor and
    // broke the screen. The build turns full screen switching and window
    // resizing off (WindowsBuild); this keeps the window a 9:16 window anyway:
    // full screen, or a window of another shape, goes back to the largest 9:16
    // window that fits the desktop.
    public sealed class PortraitWindow : MonoBehaviour
    {
        public const float Aspect = 9f / 16f;
        // Share of the desktop height the window may take (title bar, taskbar).
        public const float MaxScreenShare = 0.88f;
        private const float CheckEvery = 0.5f;
        private float nextCheck;

#if UNITY_STANDALONE && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Attach()
        {
            GameObject go = new GameObject("Portrait Window");
            DontDestroyOnLoad(go);
            go.AddComponent<PortraitWindow>().Check();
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
            if (!NeedsFix(Screen.fullScreenMode, Screen.width, Screen.height))
                return;
            Vector2Int size = FitSize(Display.main.systemWidth, Display.main.systemHeight, Screen.width, Screen.height,
                Screen.fullScreenMode != FullScreenMode.Windowed);
            Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
        }

        // Full screen of any kind, or a window more than 2% off 9:16.
        public static bool NeedsFix(FullScreenMode mode, int width, int height)
        {
            if (mode != FullScreenMode.Windowed)
                return true;
            if (width <= 0 || height <= 0)
                return false;
            return Mathf.Abs(width / (float)height - Aspect) > Aspect * 0.02f;
        }

        // A 9:16 window: as tall as the current window (a full screen: as tall
        // as fits), never taller than MaxScreenShare of the desktop.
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
