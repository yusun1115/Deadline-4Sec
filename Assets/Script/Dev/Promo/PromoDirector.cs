#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadline4Sec.Dev.Promo
{
    // Promo trailer capture (2026-11-27): stages one scenario of a request
    // (start area, pattern pool, weapon skin, Reaper Rush pickups, the
    // exhibition result) on the real game, starts the run, plays it with
    // PromoAutoPilot, restarts after a death, and logs every moment worth a cut
    // (kills, near misses, timer resets with the time left, areas, power-ups)
    // with its time in the video. Lives across Retry reloads. Editor only; the
    // game code is untouched (private settings are reached by reflection).
    [DefaultExecutionOrder(-500)]
    public sealed class PromoDirector : MonoBehaviour
    {
        [Serializable]
        public sealed class PromoEvent
        {
            public float t;
            public int frame;
            public string type;
            public string detail;
        }

        [Serializable]
        private sealed class EventFile
        {
            public string scenario;
            public string outputName;
            public int frameRate;
            public List<PromoEvent> events = new List<PromoEvent>();
        }

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string ReaperRushPickupPath = "Assets/Prefab/Pickup/ReaperRush_Pickup.prefab";

        public static PromoDirector Instance { get; private set; }
        public PromoCaptureRequest Request { get; private set; }
        public bool Finished { get; private set; }
        public float RecordedSeconds => recordStartFrame < 0 ? 0f : (Time.frameCount - recordStartFrame) / (float)Request.frameRate;
        public int RunsStarted { get; private set; }
        public string EventPath => Path.Combine(PromoCaptureRequest.Folder, Request.outputName + "_events.json");

        private readonly EventFile log = new EventFile();
        private int recordStartFrame = -1;

        private GameFlowManager flow;
        private GameTimer timer;
        private RunManager run;
        private PlayerController player;
        private PowerUpManager powerUps;
        private AreaDirector areas;
        private ExhibitionUI exhibition;
        private PromoAutoPilot pilot;
        private GameObject reaperRushPrefab;
        private readonly HashSet<int> convertedPickups = new HashSet<int>();

        private GameFlowManager.GameState lastState;
        private AreaType lastArea;
        private bool lastRush;
        private float stateSince;
        private bool rankingSeeded;
        private bool letGo;
        private float rankingShownAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            PromoCaptureRequest request = PromoCaptureRequest.LoadActive();
            if (request == null)
                return;
            GameObject go = new GameObject("PromoDirector");
            DontDestroyOnLoad(go);
            PromoDirector director = go.AddComponent<PromoDirector>();
            director.Request = request;
            director.log.scenario = request.scenario;
            director.log.outputName = request.outputName;
            director.log.frameRate = request.frameRate;
            // The project may be set up as the exhibition build: only the result
            // scenario wants that flow (nickname, ranking); the others the plain game.
            ExhibitionMode.OverrideForTests(request.exhibitionResult);
            if (request.exhibitionResult)
            {
                // A ranking of its own (Temp), never the exhibition's real file.
                string folder = Path.Combine(PromoCaptureRequest.Folder, "ranking");
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
                Directory.CreateDirectory(folder);
                ExhibitionLeaderboardService.UseFolderForTests(folder);
                ExhibitionSession.ResetExhibitionSession();
                ExhibitionSession.Begin();
                ExhibitionSession.CompleteTutorial();
                ExhibitionSession.SetNickname(request.nickname, 0);
            }
            SceneManager.sceneLoaded += director.OnSceneLoaded;
            Debug.Log($"PromoCapture: scenario {request.scenario} staged.");
        }

        // Called by the editor window on the first recorded frame.
        public void MarkRecordingStarted()
        {
            recordStartFrame = Time.frameCount;
            Add("record_start", "");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            flow = FindFirstObjectByType<GameFlowManager>();
            if (flow == null)
                return;
            timer = flow.GetComponent<GameTimer>();
            run = flow.GetComponent<RunManager>();
            powerUps = flow.GetComponent<PowerUpManager>();
            player = FindFirstObjectByType<PlayerController>();
            exhibition = flow.GetComponent<ExhibitionUI>();
            rankingSeeded = letGo = false;
            convertedPickups.Clear();
            upcoming.Clear();
            seenPatterns.Clear();

            if (Request.skinIndex >= 0)
                flow.GetComponent<RunInventory>()?.PreviewSkin(Request.skinIndex);
            if (Request.exhibitionResult)
            {
                // NEW BEST on the result (the real records come back after the capture).
                PlayerPrefs.SetInt(RecordKeys.BestScore(GameMode.Deadline), 1);
                PlayerPrefs.SetFloat(RecordKeys.BestDistance(GameMode.Deadline), 1f);
            }
            ConfigureCourse();
            Hook();

            GameObject pilotObject = new GameObject("PromoAutoPilot");
            pilot = pilotObject.AddComponent<PromoAutoPilot>();
            pilot.seekPickups = Request.reaperRushPickups;
            pilot.preferStomp = Request.preferStomp;
            StartCoroutine(StartRun());
        }

        private IEnumerator StartRun()
        {
            yield return null;
            if (flow != null && flow.State == GameFlowManager.GameState.Title)
                flow.StartGame();
            RunsStarted++;
            Add("run_start", "#" + RunsStarted);
        }

        // ---------------- course: area, pool, signature sections, pickups ----------------

        private PatternSpawner spawner;

        private void ConfigureCourse()
        {
            spawner = FindFirstObjectByType<PatternSpawner>();
            if (spawner == null)
                return;
            // Gift boxes would stop a retry on the gift screen.
            Set(spawner, "giftBoxChance", 0f);
            if (Request.reaperRushPickups)
            {
                Set(spawner, "powerUpChance", 1f);
                reaperRushPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ReaperRushPickupPath);
            }
            if (Request.specialSoon)
            {
                Set(spawner, "specialFromTargetIntensity", 1);
                Set(spawner, "minNormalPatternsBetweenSpecial", 1);
            }

            areas = spawner.GetComponent<AreaDirector>();
            AreaCatalog catalog = Get<AreaCatalog>(spawner, "areaCatalog");
            if (areas == null || catalog == null || !catalog.IsUsable)
                return;

            // Runtime copies: the assets themselves are never changed.
            int count = catalog.areas.Length;
            int start = Array.FindIndex(catalog.areas, a => a != null && a.areaId.ToString() == Request.startArea);
            if (start < 0)
                start = 0;
            AreaCatalog copy = Instantiate(catalog);
            copy.name = catalog.name + " (Promo)";
            copy.areas = new AreaDefinition[count];
            for (int i = 0; i < count; i++)
            {
                AreaDefinition source = catalog.areas[(start + i) % count];
                AreaDefinition area = Instantiate(source);
                area.name = source.name;
                if (Request.patternFilter != null && Request.patternFilter.Length > 0 && source.patternPool != null)
                {
                    CoursePattern[] kept = source.patternPool.Where(p => p != null &&
                        Request.patternFilter.Any(f => p.name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
                    if (kept.Length > 0)
                        area.patternPool = kept;
                }
                if (Request.specialSoon)
                {
                    area.firstSpecialAfterPatterns = 1;
                    area.patternsBetweenSpecialMin = 2;
                    area.patternsBetweenSpecialMax = 3;
                }
                if (Request.areaPatterns > 0)
                    area.minPatterns = area.maxPatterns = Request.areaPatterns;
                copy.areas[i] = area;
            }
            Set(spawner, "areaCatalog", copy);
            areas.Begin(copy, new System.Random());
            object pacing = Get<object>(spawner, "pacing");
            pacing?.GetType().GetMethod("UseBlocks", Any)?.Invoke(pacing, new object[] { areas.SpawnArea.pacingBlocks });

            // The backdrop is built as the railway: swap it for the start area.
            AreaDefinition first = copy.areas[0];
            EnvironmentScroller environment = FindFirstObjectByType<EnvironmentScroller>();
            if (environment != null && first.areaId != AreaType.SoulRailway)
            {
                environment.PrepareArea(first.areaId, first.look.haze, first.visuals);
                environment.ShowPreparedArea();
            }
            lastArea = first.areaId;
            Add("area", first.areaId.ToString());
        }

        private void ConvertPickups()
        {
            if (reaperRushPrefab == null)
                return;
            foreach (PowerUpPickup pickup in FindObjectsByType<PowerUpPickup>(FindObjectsSortMode.None))
            {
                if (pickup.ItemType == PowerUpType.ReaperRush || !convertedPickups.Add(pickup.GetInstanceID()))
                    continue;
                Transform at = pickup.transform;
                GameObject rush = Instantiate(reaperRushPrefab, at.position, at.rotation, at.parent);
                convertedPickups.Add(rush.GetComponent<PowerUpPickup>().GetInstanceID());
                Destroy(pickup.gameObject);
            }
        }

        // ---------------- the event log ----------------

        private void Hook()
        {
            if (player != null)
            {
                player.EnemyKilled += (enemy, attack) => Add("kill", attack + (enemy != null ? " " + enemy.Type : ""));
                player.ActionPerformed += action => Add("action", action.ToString());
                player.SlamResolved += kills => Add("slam", kills.ToString());
                player.WallRunChanged += side => Add("wallrun", side.ToString());
            }
            if (timer != null)
                timer.TimerReset += previous => Add("timer_reset", previous.ToString("F2", CultureInfo.InvariantCulture));
            if (run != null)
                run.NearMissRecorded += () => Add("near_miss", "");
        }

        public void Add(string type, string detail)
        {
            log.events.Add(new PromoEvent
            {
                t = recordStartFrame < 0 ? -1f : (Time.frameCount - recordStartFrame) / (float)Request.frameRate,
                frame = Time.frameCount,
                type = type,
                detail = detail
            });
        }

        public void WriteLog()
        {
            Directory.CreateDirectory(PromoCaptureRequest.Folder);
            File.WriteAllText(EventPath, JsonUtility.ToJson(log, true));
        }

        // ---------------- flow ----------------

        private void Update()
        {
            if (flow == null)
                return;
            GameFlowManager.GameState state = flow.State;
            if (state != lastState)
            {
                Add("state", state.ToString());
                if (state == GameFlowManager.GameState.Dying && timer != null)
                    Add("death", timer.LastDeathReason + " score " + (run != null ? run.CurrentScore : 0));
                lastState = state;
                stateSince = Time.unscaledTime;
            }
            if (areas != null && areas.CurrentAreaType != lastArea)
            {
                lastArea = areas.CurrentAreaType;
                Add("area", lastArea.ToString());
            }
            bool rush = powerUps != null && powerUps.ReaperRushActive;
            if (rush != lastRush)
            {
                Add(rush ? "reaper_rush_on" : "reaper_rush_off", "");
                lastRush = rush;
            }
            if (Request.reaperRushPickups)
                ConvertPickups();
            TrackPatterns();

            if (Request.exhibitionResult)
                ExhibitionFlow(state);
            else
                RetryFlow(state);

            if (!Finished && !Request.exhibitionResult && recordStartFrame >= 0 && RecordedSeconds >= Request.captureSeconds)
                Finish("time");
        }

        // "pattern" when the runner reaches the start of each course pattern.
        private readonly Dictionary<int, (string name, float z)> upcoming = new Dictionary<int, (string, float)>();
        private readonly HashSet<int> seenPatterns = new HashSet<int>();
        private readonly List<int> reached = new List<int>();

        private void TrackPatterns()
        {
            if (spawner == null || player == null)
                return;
            foreach (Transform child in spawner.transform)
            {
                if (child.TryGetComponent(out CoursePattern pattern) && seenPatterns.Add(pattern.GetInstanceID()))
                    upcoming[pattern.GetInstanceID()] = (pattern.name, child.position.z);
            }
            float z = player.transform.position.z;
            reached.Clear();
            foreach (var pair in upcoming)
                if (z >= pair.Value.z)
                    reached.Add(pair.Key);
            foreach (int id in reached)
            {
                Add("pattern", upcoming[id].name);
                upcoming.Remove(id);
            }
        }

        private void RetryFlow(GameFlowManager.GameState state)
        {
            float inState = Time.unscaledTime - stateSince;
            if (state == GameFlowManager.GameState.RevivePrompt)
                flow.GiveUpRevive();
            else if (state == GameFlowManager.GameState.Result && inState > 1.2f && !Finished)
                flow.Retry();
        }

        private void ExhibitionFlow(GameFlowManager.GameState state)
        {
            if (state == GameFlowManager.GameState.Playing && !letGo && run != null &&
                run.CurrentRunTime >= Request.playSecondsBeforeDeath)
            {
                // Hands off: the timer runs out (or something hits).
                letGo = true;
                if (pilot != null)
                    pilot.enabled = false;
                Add("let_go", "");
            }
            if (state == GameFlowManager.GameState.RevivePrompt)
                flow.GiveUpRevive();
            if ((state == GameFlowManager.GameState.Dying || state == GameFlowManager.GameState.GameOver) && !rankingSeeded)
                SeedRanking(run != null ? run.CurrentScore : 0);
            if (exhibition == null)
                exhibition = flow.GetComponent<ExhibitionUI>();
            if (exhibition != null && exhibition.Current == ExhibitionUI.Flow.Ranking && rankingShownAt < 0f)
            {
                rankingShownAt = Time.unscaledTime;
                Add("ranking", "");
            }
            if (rankingShownAt >= 0f && Time.unscaledTime - rankingShownAt > 5f && !Finished)
                Finish("ranking");
        }

        // Two names above the visitor, the rest below: YOU lands third.
        private void SeedRanking(int score)
        {
            rankingSeeded = true;
            int Round(float value) => Mathf.Max(50, Mathf.RoundToInt(value / 50f) * 50);
            var seeds = new (string name, float factor)[]
            {
                ("NUNI", 1.32f), ("KAIROS", 1.11f), ("MOMO", 0.86f), ("ZERO", 0.74f), ("LUNA", 0.63f),
                ("HAKU", 0.52f), ("RIN", 0.44f), ("SORA", 0.35f), ("TAMA", 0.27f)
            };
            foreach (var seed in seeds)
                ExhibitionLeaderboardService.Register(seed.name, Round(Mathf.Max(score, 2000) * seed.factor));
            Add("ranking_seeded", score.ToString(CultureInfo.InvariantCulture));
        }

        private void Finish(string reason)
        {
            Finished = true;
            Add("finish", reason);
            WriteLog();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (!Finished && Request != null)
                WriteLog();
            ExhibitionMode.OverrideForTests(null);
            if (Request != null && Request.exhibitionResult)
            {
                ExhibitionLeaderboardService.UseFolderForTests(null);
                ExhibitionSession.ResetExhibitionSession();
            }
            if (Instance == this)
                Instance = null;
        }

        private void Awake() => Instance = this;

        // ---------------- reflection ----------------

        private static T Get<T>(object target, string field) where T : class =>
            target.GetType().GetField(field, Any)?.GetValue(target) as T;

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, Any);
            if (info == null)
                Debug.LogWarning($"PromoCapture: {target.GetType().Name}.{field} not found.");
            else
                info.SetValue(target, value);
        }
    }
}
#endif
