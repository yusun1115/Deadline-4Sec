using UnityEngine;

namespace Deadline4Sec
{
    // Android / iOS players only.
    // 2026-12-18: on a phone the game ran at 30 fps and felt less smooth than
    //   on PC. Nothing set Application.targetFrameRate, and on mobile Unity's
    //   default (-1) means 30 fps. Ask for 60 fps, or the display's own rate
    //   when that is lower. PC builds are untouched (no cap there).
    public static class MobileFrameRate
    {
        public const int Target = 60;

        // The rate to ask for, given the display's refresh rate (0 when unknown).
        public static int For(double refreshRate)
        {
            int display = Mathf.RoundToInt((float)refreshRate);
            return display > 0 ? Mathf.Min(Target, display) : Target;
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = For(Screen.currentResolution.refreshRateRatio.value);
        }
#endif
    }
}
