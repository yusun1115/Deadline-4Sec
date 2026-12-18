using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deadline4Sec.EditorTools.Promo
{
    // Deadline 4 Sec/Promo Capture: pick scenarios, record them in a row.
    public sealed class PromoCaptureWindow : EditorWindow
    {
        private readonly Dictionary<string, bool> selected = new Dictionary<string, bool>();

        [MenuItem("Deadline 4 Sec/Promo Capture/Open Window")]
        private static void Open() => GetWindow<PromoCaptureWindow>("Promo Capture");

        [MenuItem("Deadline 4 Sec/Promo Capture/Record All Scenarios")]
        private static void RecordAll() => PromoCaptureRunner.Run(PromoScenarios.Names.ToArray());

        [MenuItem("Deadline 4 Sec/Promo Capture/Abort")]
        private static void AbortCapture() => PromoCaptureRunner.Abort();

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Gameplay clips for the trailer (1080×1920, 60 fps)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Output: " + PromoCaptureRunner.OutputFolder, EditorStyles.miniLabel);
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(PromoCaptureRunner.Busy))
            {
                foreach (string name in PromoScenarios.Names)
                {
                    selected.TryGetValue(name, out bool on);
                    selected[name] = EditorGUILayout.ToggleLeft(name, on);
                }
                EditorGUILayout.Space();
                if (GUILayout.Button("Record selected"))
                    PromoCaptureRunner.Run(selected.Where(p => p.Value).Select(p => p.Key).ToArray());
            }
            if (PromoCaptureRunner.Busy && GUILayout.Button("Abort"))
                PromoCaptureRunner.Abort();
            EditorGUILayout.HelpBox(string.IsNullOrEmpty(PromoCaptureRunner.Status) ? "Idle." : PromoCaptureRunner.Status, MessageType.None);
        }
    }
}
