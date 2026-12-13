using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Deadline4Sec.AcceptanceTests
{
    // Uses the production scene, spawned prefab geometry and public player inputs.
    // No enemy kills, timer resets, velocity changes or teleports are injected.
    public sealed class CourseReplayAcceptanceTests
    {
        private static Type Find(string name) => Type.GetType("Deadline4Sec." + name + ", Assembly-CSharp");
        private static Component Get(string name) => (Component)UnityEngine.Object.FindFirstObjectByType(Find(name));
        private static object Read(Component target, string name) => target.GetType().GetProperty(name).GetValue(target);
        private static T Field<T>(Component target, string name) => (T)target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static void Input(Component player, string name) => player.GetType().GetMethod(name).Invoke(player, null);

        [UnityTest]
        public IEnumerator FixedSeedProductionCourseHasAPlayableSixtySecondRoute()
        {
            return Replay(12345, 60, "course-replay.txt");
        }

        [UnityTest]
        public IEnumerator ProductionCourseAlsoWorksAtThirtyFramesPerSecond()
        {
            return Replay(12345, 30, "course-replay-30fps.txt");
        }

        [UnityTest]
        public IEnumerator AnotherSeedHasAPlayableSixtySecondRoute()
        {
            return Replay(1, 60, "course-replay-seed-1.txt");
        }

        [UnityTest]
        public IEnumerator LongRunMaintainsRewardsAndTransitionsAtMaximumSpeed()
        {
            return Replay(98765, 30, "course-replay-long.txt", 180f);
        }

        // Phase 9: the rising and falling course, a second long run.
        [UnityTest]
        public IEnumerator AnotherLongRunKeepsTheDeadlineFair()
        {
            return Replay(4242, 60, "course-replay-long-2.txt", 180f);
        }

        private static IEnumerator Replay(int seed, int framesPerSecond, string evidenceFile, float duration = 60f)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/EndlessRun.unity");
            yield return new EnterPlayMode();
            float oldCaptureDelta = Time.captureDeltaTime;
            StringBuilder trace = new StringBuilder($"seed={seed}, timestep=1/{framesPerSecond}, duration={duration}, scene=EndlessRun\n");
            Component player = Get("PlayerController");
            Component timer = Get("GameTimer");
            Component run = Get("RunManager");
            Component flow = Get("GameFlowManager");
            Component spawner = Get("PatternSpawner");
            spawner.GetType().GetField("random", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(spawner, new System.Random(seed));
            float centerX = Field<float>(player, "centerX");
            // First-run help (2026-11-11): markers on the first enemies, and the
            // swipe guide in the first wall run's entry only.
            Component assist = null;
            Component firstWall = null;
            bool sawMarker = false, sawWallGuide = false;
            HashSet<string> entered = new HashSet<string>();
            HashSet<int> seenPatternIds = new HashSet<int>();
            Dictionary<int, float> actionTimes = new Dictionary<int, float>();
            HashSet<int> bypassedEnemies = new HashSet<int>();
            int previousScore = 0;
            float lastRewardTime = 0f;
            int rewardCount = 0;
            float maximumRewardGap = 0f;
            // Early game (2026-12-13): the beginner phase, judged when a pattern is
            // entered (the spawner judges by its estimated arrival: 1.5 s of slack).
            float beginnerRewardGap = 0f;
            int strongAfterBeginner = 0;
            string previousPattern = null;
            string previousCategory = null;
            int categoryStreak = 0;
            int frames = 0;
            // Hit stops advance real time while accelerated game time is paused.
            // Keep the harness timeout proportional to the requested run length.
            int frameLimit = Mathf.CeilToInt(20000f * duration / 60f);
            try
            {
                Time.captureDeltaTime = 1f / framesPerSecond;
                flow.GetType().GetMethod("StartGame").Invoke(flow, null);
                while (!(bool)Read(timer, "IsRunning") && frames++ < 10000)
                    yield return null;
                Assert.Less(frames, 10000);
                frames = 0;
                while ((float)Read(run, "CurrentRunTime") < duration && frames++ < frameLimit)
                {
                    float time = (float)Read(run, "CurrentRunTime");
                    float z = player.transform.position.z;
                    foreach (Component pattern in spawner.GetComponentsInChildren(Find("CoursePattern")))
                    {
                        if (z < pattern.transform.position.z || !seenPatternIds.Add(pattern.GetInstanceID()))
                            continue;
                        entered.Add(pattern.name);
                        trace.AppendLine($"ENTER t={time:F2} z={z:F2} {pattern.name} tier={Read(pattern, "Difficulty")} intensity={Read(pattern, "Intensity")} feet={player.GetComponent<CharacterController>().bounds.min.y:F2}");
                        string difficulty = (bool)Read(pattern, "IsAreaTransition") ? "Transition" : Read(pattern, "Difficulty").ToString();
                        string category = Read(pattern, "Category").ToString();
                        Assert.AreNotEqual(previousPattern, pattern.name,
                            "The same prefab appeared consecutively.");
                        categoryStreak = category == previousCategory ? categoryStreak + 1 : 1;
                        Assert.LessOrEqual(categoryStreak, 2,
                            "The same category appeared three times consecutively.");
                        previousPattern = pattern.name;
                        previousCategory = category;
                        Assert.IsFalse(difficulty == "Medium" && time < 20f,
                            "Medium entered before the actual run-time unlock.");
                        Assert.IsFalse(difficulty == "Hard" && time < 45f,
                            "Hard entered before the actual run-time unlock.");
                        int intensity = (int)Read(pattern, "Intensity");
                        bool special = (bool)Read(pattern, "IsWallRun") || (bool)Read(pattern, "IsAirRouteEntry") ||
                            Read(pattern, "EntryState").ToString() == "Upper" || (bool)Read(pattern, "IsAreaTransition");
                        if (time < 28.5f)
                        {
                            Assert.IsFalse(special, $"No special section or area change in the beginner phase: {pattern.name} at {time:F1}s.");
                            Assert.LessOrEqual(intensity, 3, $"Beginner phase: {pattern.name} at {time:F1}s.");
                        }
                        if (time < 13.5f)
                        {
                            Assert.LessOrEqual(intensity, 2, $"Beginner phase A: {pattern.name} at {time:F1}s.");
                            Assert.That(category, Is.EqualTo("GroundCombat").Or.EqualTo("Obstacle"), $"Beginner phase A: {pattern.name}.");
                        }
                        if (time >= 30f && intensity >= 4)
                            strongAfterBeginner++;
                    }
                    int score = (int)Read(run, "CurrentScore");
                    if (score > previousScore)
                    {
                        trace.AppendLine($"REWARD t={time:F2} z={z:F2} score={score} gap={time-lastRewardTime:F2}");
                        maximumRewardGap = Mathf.Max(maximumRewardGap, time - lastRewardTime);
                        if (time <= 30f)
                            beginnerRewardGap = Mathf.Max(beginnerRewardGap, time - lastRewardTime);
                        Assert.LessOrEqual(time - lastRewardTime, 4f);
                        lastRewardTime = time;
                        previousScore = score;
                        rewardCount++;
                    }
                    if ((bool)Read(timer, "IsGameOver"))
                    {
                        trace.AppendLine($"DEATH t={time:F2} z={z:F2} x={player.transform.position.x-centerX:F2} feet={player.GetComponent<CharacterController>().bounds.min.y:F2}");
                        Assert.Fail($"Production course replay died. See Verification/{evidenceFile}. " + trace.ToString().Substring(Math.Max(0, trace.Length - 1800)));
                    }
                    if (assist == null)
                        assist = Get("RunAssistGuide");
                    if (assist != null)
                    {
                        sawMarker |= (int)Read(assist, "VisibleMarkers") > 0;
                        Component wall = (Component)Find("WallRunSection").GetMethod("FindEntry")
                            .Invoke(null, new object[] { player.GetComponent<CharacterController>().bounds.center });
                        if (wall != null && firstWall == null)
                            firstWall = wall;
                        if ((bool)Read(assist, "WallGuideVisible"))
                        {
                            Assert.IsTrue(wall != null && wall == firstWall, "The swipe guide shows only in the first wall run's entry.");
                            Assert.AreEqual(Read(wall, "Available").ToString() == "Right" ? 1 : -1, (int)Read(assist, "WallGuideSide"));
                            sawWallGuide = true;
                        }
                    }
                    if (Time.timeScale > 0f)
                        Drive(player, centerX, time, actionTimes, bypassedEnemies, trace);
                    else
                        System.Threading.Thread.Sleep(1);
                    yield return null;
                }
                Assert.Less(frames, frameLimit);
                Assert.IsFalse((bool)Read(timer, "IsGameOver"));
                Assert.Greater(rewardCount, 20);
                // The library grew from 5 to 17 patterns (2026-10-01); a run no longer
                // visits every prefab, so require variety instead of the original five.
                Assert.GreaterOrEqual(entered.Count, 6, "The course should mix many different patterns.");
                Assert.IsNotNull(assist, "The run help is attached.");
                Assert.AreEqual(10, (int)Read(assist, "GuidedCount"), "Markers for the first ten enemies only.");
                Assert.IsTrue(sawMarker, "A target marker showed.");
                if (firstWall != null)
                    Assert.IsTrue(sawWallGuide, "The first wall run showed the swipe guide.");
                trace.AppendLine($"ASSIST guided={Read(assist, "GuidedCount")} wallGuide={sawWallGuide}");
                trace.AppendLine($"BEGINNER maximumRewardGap(0-30s)={beginnerRewardGap.ToString("F2", CultureInfo.InvariantCulture)} strongAfter30s={strongAfterBeginner}");
                Assert.LessOrEqual(beginnerRewardGap, 3.5f, "Resets come often in the beginner phase.");
                if (duration >= 120f)
                    Assert.Greater(strongAfterBeginner, 0, "After the beginner phase the course gets hard again.");
                trace.AppendLine($"FINISH time={Read(run, "CurrentRunTime")} score={Read(run, "CurrentScore")} distance={Read(run, "Distance")} rewards={rewardCount} maximumRewardGap={maximumRewardGap.ToString("F2", CultureInfo.InvariantCulture)}");
            }
            finally
            {
                Time.captureDeltaTime = oldCaptureDelta;
                string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, ".."));
                if (System.IO.Path.GetFileName(root) == "ValidationProject")
                    root = System.IO.Path.GetDirectoryName(root);
                System.IO.File.WriteAllText(System.IO.Path.Combine(root, "Verification", evidenceFile), trace.ToString());
            }
            yield return new ExitPlayMode();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // Top of the nearest walkable floor below the runner (not enemies / obstacles).
        private static float FloorUnder(Component player)
        {
            Bounds bounds = player.GetComponent<CharacterController>().bounds;
            float best = 0f;
            float bestDistance = float.PositiveInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(bounds.center, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(player.transform) ||
                    hit.collider.GetComponentInParent(Find("Enemy")) != null ||
                    hit.collider.GetComponentInParent(Find("Obstacle")) != null)
                    continue;
                if (hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                    best = hit.point.y;
                }
            }
            return best;
        }

        private static void WallInput(Component player, Component target, string command, float time,
            Dictionary<int, float> actions, StringBuilder trace)
        {
            int key = target.GetInstanceID() * 31 + command.GetHashCode();
            if (actions.TryGetValue(key, out float last) && time - last < 0.12f)
                return;
            actions[key] = time;
            trace.AppendLine($"WALL t={time:F2} z={player.transform.position.z:F2} {command} -> {target.name}");
            Input(player, command);
        }

        // High on a stomp bounce: the bar passes below. Diving at it from up there
        // would hit it before the slide starts.
        private static bool WillFlyOver(Component player, Component obstacle, Bounds bounds, float distance, float speed)
        {
            float t = (distance + 1f) / speed;
            float feet = bounds.min.y + Field<float>(player, "verticalSpeed") * t -
                0.5f * Mathf.Abs(Field<float>(player, "gravity")) * t * t;
            return feet > obstacle.GetComponent<Collider>().bounds.max.y + 0.1f;
        }

        private static bool StompWindowIsMissed(float feet, float verticalSpeed, float gravity,
            float distance, float speed, float headTop)
        {
            for (float t = 0f; t < 1.5f; t += 1f / 60f)
            {
                float d = distance - speed * t;
                float f = feet + verticalSpeed * t - 0.5f * gravity * t * t;
                if (d < 0f || d <= speed * (f - headTop) / 22f + 0.8f)
                    return false;
                if (d < 3f && f < 2.04f)
                    return true;
            }
            return false;
        }

        internal static void Drive(Component player, float centerX, float time,
            Dictionary<int, float> actions, HashSet<int> bypassedEnemies, StringBuilder trace)
        {
            // Wall Run (2026-10-18): swipe toward the open wall in the entry
            // window, then switch away from an obstacle ahead on the current wall.
            if ((bool)Read(player, "IsWallRunning"))
            {
                if ((bool)Read(player, "IsWallSwitching"))
                    return;
                int wall = Read(player, "CurrentWall").ToString() == "Left" ? -1 : 1;
                foreach (Component obstacle in UnityEngine.Object.FindObjectsByType(Find("Obstacle"), FindObjectsSortMode.None))
                {
                    Bounds b = obstacle.GetComponent<Collider>().bounds;
                    float ahead = b.min.z - player.transform.position.z;
                    float side = b.center.x - centerX;
                    if (ahead > 0f && ahead < 8f && Mathf.Abs(side) > 2f && Mathf.Sign(side) == wall)
                    {
                        WallInput(player, obstacle, wall < 0 ? "RequestMoveRight" : "RequestMoveLeft", time, actions, trace);
                        return;
                    }
                }
                return;
            }
            Component wallEntry = (Component)Find("WallRunSection").GetMethod("FindEntry")
                .Invoke(null, new object[] { player.GetComponent<CharacterController>().bounds.center });
            if (wallEntry != null)
            {
                WallInput(player, wallEntry, Read(wallEntry, "Available").ToString() == "Right" ? "RequestMoveRight" : "RequestMoveLeft",
                    time, actions, trace);
                return;
            }

            Component next = null;
            float nextDistance = float.PositiveInfinity;
            // Two-level air routes (2026-10-16): only threats on the level the
            // runner is over count — the floor under it (lower route or deck).
            float floorY = FloorUnder(player);
            foreach (string type in new[] { "Enemy", "Obstacle" })
            foreach (Component candidate in UnityEngine.Object.FindObjectsByType(Find(type), FindObjectsSortMode.None))
            {
                if (type == "Enemy" && (bool)Read(candidate, "IsKilled"))
                    continue;
                if (bypassedEnemies.Contains(candidate.GetInstanceID()))
                    continue;
                Collider body = candidate.GetComponent<Collider>();
                if (body != null)
                {
                    bool airEnemy = type == "Enemy" && Read(candidate, "Type").ToString() == "Air";
                    if (airEnemy ? body.bounds.center.y < floorY : Mathf.Abs(body.bounds.min.y - floorY) > 3f)
                        continue;
                }
                float dz = candidate.transform.position.z - player.transform.position.z;
                if (dz < -0.8f || dz >= nextDistance)
                    continue;
                nextDistance = dz;
                next = candidate;
            }
            if (next == null || Field<bool>(player, "isHomingDash"))
                return;
            float speed = (float)player.GetType().GetField("runForwardSpeed", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(player);
            int targetLane = Mathf.Clamp(Mathf.RoundToInt((next.transform.position.x - centerX) / 2.5f), -1, 1);
            int lane = Field<int>(player, "laneIndex");
            bool grounded = Field<bool>(player, "isGrounded");
            Bounds bounds = player.GetComponent<CharacterController>().bounds;
            string command = null;
            if (next.GetType().Name == "Enemy")
            {
                bool air = Read(next, "Type").ToString() == "Air";
                if (air)
                {
                    if (grounded)
                    {
                        if (lane != targetLane && nextDistance > 5f)
                            command = targetLane > lane ? "RequestMoveRight" : "RequestMoveLeft";
                        else if (nextDistance <= 4.2f)
                            command = "RequestJump";
                    }
                    else if (nextDistance < 7f)
                        command = "RequestJump";
                }
                else if (!grounded && bounds.min.y > next.GetComponent<Collider>().bounds.max.y + 0.1f)
                {
                    float riseSpeed = Mathf.Max(0f, Field<float>(player, "verticalSpeed"));
                    float peakFeet = bounds.min.y + riseSpeed * riseSpeed /
                        (2f * Mathf.Abs(Field<float>(player, "gravity")));
                    // A low air-combo bounce cannot clear the GroundFront zone.
                    // Use the legal high-side bypass instead of assuming a Stomp
                    // can ignore the frontal attack before reaching the head.
                    float frontTop = 0f;
                    float sideTop = 0f;
                    foreach (Component zone in next.GetComponentsInChildren(Find("EnemyAttackZone")))
                    {
                        string zoneType = Field<object>(zone, "zoneType").ToString();
                        if (zoneType == "GroundFront")
                            frontTop = Mathf.Max(frontTop, zone.GetComponent<Collider>().bounds.max.y);
                        else if (zoneType == "GroundSide")
                            sideTop = Mathf.Max(sideTop, zone.GetComponent<Collider>().bounds.max.y);
                    }
                    // Coming down from a stomp bounce, the natural fall can reach the
                    // front zone before the fast fall window below ever opens. A player
                    // would step aside, so does the bot.
                    bool droppingIntoFront = !Field<bool>(player, "isFastFalling") && StompWindowIsMissed(bounds.min.y,
                        Field<float>(player, "verticalSpeed"), Mathf.Abs(Field<float>(player, "gravity")),
                        nextDistance, speed, next.GetComponent<Collider>().bounds.max.y);
                    if ((peakFeet < frontTop + 0.05f || droppingIntoFront) && bounds.min.y > sideTop + 0.05f &&
                        nextDistance > 3.2f && nextDistance < 6f)
                    {
                        if (lane == targetLane)
                            command = lane <= 0 ? "RequestMoveRight" : "RequestMoveLeft";
                        bypassedEnemies.Add(next.GetInstanceID());
                        trace.AppendLine($"BYPASS t={time:F2} {next.name} peakFeet={peakFeet:F2}");
                    }
                    else if (lane != targetLane)
                        command = targetLane > lane ? "RequestMoveRight" : "RequestMoveLeft";
                    else if (nextDistance <= speed * (bounds.min.y - next.GetComponent<Collider>().bounds.max.y) / 22f + 0.8f &&
                        !Field<bool>(player, "isFastFalling"))
                        command = "RequestSlide";
                }
                else
                {
                    if (lane == targetLane && nextDistance > 3.5f && nextDistance < 7f)
                        command = lane <= 0 ? "RequestMoveRight" : "RequestMoveLeft";
                    else if (lane != targetLane && nextDistance <= 2.6f)
                        command = targetLane > lane ? "RequestMoveRight" : "RequestMoveLeft";
                }
            }
            else
            {
                string obstacleType = Field<object>(next, "obstacleType").ToString();
                if (lane != targetLane && nextDistance > 4.5f)
                    command = targetLane > lane ? "RequestMoveRight" : "RequestMoveLeft";
                else if (obstacleType == "SlideObstacle" && nextDistance <= speed * 0.25f + 1f &&
                    !Field<bool>(player, "isSliding") && !Field<bool>(player, "isFastFalling") &&
                    !WillFlyOver(player, next, bounds, nextDistance, speed))
                {
                    // Down in the air is the normal fast-fall input; landing then
                    // continues into a ground slide without a second input.
                    command = "RequestSlide";
                }
                else if (obstacleType == "LaneBlocker" && lane == targetLane && nextDistance <= 4.5f)
                {
                    command = lane <= 0 ? "RequestMoveRight" : "RequestMoveLeft";
                }
                else if (grounded && nextDistance <= speed * 0.14f + 1f)
                {
                    if (obstacleType == "JumpObstacle")
                        command = "RequestJump";
                }
            }
            if (command == null)
                return;
            int key = next.GetInstanceID() * 31 + command.GetHashCode();
            if (actions.TryGetValue(key, out float last) && time - last < 0.12f)
                return;
            actions[key] = time;
            trace.AppendLine($"INPUT t={time:F2} z={player.transform.position.z:F2} lane={lane} feet={bounds.min.y:F2} {command} -> {next.name} dz={nextDistance:F2}");
            Input(player, command);
        }
    }
}
