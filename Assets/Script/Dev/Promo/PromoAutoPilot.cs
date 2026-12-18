#if UNITY_EDITOR
using UnityEngine;

namespace Deadline4Sec.Dev.Promo
{
    // Promo trailer capture: a heuristic player that keeps a Deadline run alive
    // the honest way. Unlike DevAutoPilot it never touches the timer: it dodges
    // at the last moment (a Near Miss resets the timer), lane-attacks ground
    // enemies, homes in on air enemies and chains them, and can steer for
    // pickups. It feeds the same Request* entry points as touch input.
    public sealed class PromoAutoPilot : MonoBehaviour
    {
        [Header("Last-moment timing (m, runner front to obstacle front)")]
        public float dodgeAt = 1.9f;
        public float jumpAt = 1.7f;
        public float slideAt = 2.2f;
        [Header("Enemies (m, from the runner's centre)")]
        public float laneAttackAt = 2.6f;
        public float sidestepFrom = 2.6f;
        public float airJumpAt = 6.5f;
        [Header("Stomp: out of an air kill, drop onto the ground enemy below")]
        public bool preferStomp;
        public float stompDropAt = 1.0f;
        [Header("Extras")]
        public bool seekPickups;
        public float laneWidth = 2.5f;

        private PlayerController player;
        private CharacterController body;
        private GameFlowManager flow;
        private float centerX;
        private float nextActionTime;

        private void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            flow = FindFirstObjectByType<GameFlowManager>();
            if (player != null)
            {
                body = player.GetComponent<CharacterController>();
                centerX = player.transform.position.x - player.LaneIndex * laneWidth;
            }
        }

        private void Update()
        {
            if (player == null || flow == null || !flow.CanReceiveInput || !player.enabled)
                return;
            if (Time.time < nextActionTime)
                return;

            Vector3 p = player.transform.position;
            Bounds me = body.bounds;
            int lane = player.LaneIndex;

            if (player.IsWallRunning)
            {
                WallRun(p);
                return;
            }
            WallRunSection entry = WallRunSection.FindEntry(me.center);
            if (entry != null)
            {
                Move(entry.Available == WallRunSection.AvailableWall.Right ? 1 : -1);
                return;
            }

            float floor = FloorUnder(me);
            if (AirEnemies(p, floor))
                return;
            if (Obstacles(me, lane, floor))
                return;
            if (GroundEnemies(p, lane, floor))
                return;
            if (seekPickups)
                SeekPickup(me, lane, floor);
        }

        // ---------------- wall run ----------------

        private void WallRun(Vector3 p)
        {
            if (player.IsWallSwitching)
                return;
            int wall = player.CurrentWall == WallRunSection.WallSide.Left ? -1 : 1;
            foreach (Obstacle o in Obstacle.Active)
            {
                Bounds b = o.GetComponent<Collider>().bounds;
                float dz = b.min.z - p.z;
                float side = b.center.x - centerX;
                if (dz > 0f && dz < 8f && Mathf.Abs(side) > 2f && Mathf.Sign(side) == wall)
                {
                    Move(-wall);
                    return;
                }
            }
        }

        // ---------------- air enemies: jump, home in, chain ----------------

        private bool AirEnemies(Vector3 p, float floor)
        {
            Enemy best = null;
            float bestDz = float.MaxValue;
            foreach (Enemy e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (e.IsKilled || e.Type != Enemy.EnemyType.Air || e.transform.position.y < floor)
                    continue;
                float dz = e.transform.position.z - p.z;
                if (dz < 0f || dz > 12f || dz >= bestDz)
                    continue;
                best = e;
                bestDz = dz;
            }
            if (best == null)
                return false;

            // After an airborne kill a sideways swipe chains to the next one.
            if (player.IsAirComboReady && bestDz < 10f)
            {
                float dx = best.transform.position.x - p.x;
                if (Mathf.Abs(dx) > laneWidth * 0.5f)
                    Move(dx > 0f ? 1 : -1);
                else
                    Act(player.RequestJump, 0.15f);
                return true;
            }
            if (player.IsGrounded && bestDz < airJumpAt)
            {
                Act(player.RequestJump, 0.15f);
                return true;
            }
            if (!player.IsGrounded && !player.IsHoming && bestDz < 8f)
            {
                Act(player.RequestJump, 0.2f);
                return true;
            }
            return false;
        }

        // ---------------- obstacles: wait, then dodge at the last moment ----------------

        private bool Obstacles(Bounds me, int lane, float floor)
        {
            Obstacle threat = null;
            Bounds threatBounds = default;
            float threatDz = float.MaxValue;
            foreach (Obstacle o in Obstacle.Active)
            {
                if (o.Type == Obstacle.ObstacleType.RampTrain)
                    continue; // run up the ramp
                Bounds b = o.GetComponent<Collider>().bounds;
                if (Mathf.Abs(b.min.y - floor) > 3f)
                    continue;
                float dz = b.min.z - me.max.z;
                if (dz < -0.2f || dz > 6f || Mathf.Abs(b.center.x - me.center.x) > b.extents.x + me.extents.x - 0.05f)
                    continue;
                if (dz < threatDz)
                {
                    threat = o;
                    threatBounds = b;
                    threatDz = dz;
                }
            }
            if (threat == null)
                return false;

            float bottom = threatBounds.min.y - floor;
            float top = threatBounds.max.y - floor;
            if (bottom > 0.6f)
            {
                // Slide beam: duck late; airborne, a fast fall first.
                if (threatDz <= slideAt && !player.IsSliding)
                    Act(player.RequestSlide, player.IsGrounded ? 0.25f : 0.03f);
                return true;
            }
            if (top < 1.6f)
            {
                if (threatDz <= jumpAt && player.IsGrounded)
                    Act(player.RequestJump, 0.3f);
                return true;
            }
            if (threatDz <= dodgeAt)
            {
                int side = SafeSide(me, lane, floor);
                if (side != 0)
                    Move(side);
                else if (player.IsGrounded)
                    Act(player.RequestJump, 0.3f);
            }
            return true;
        }

        // A free neighbouring lane (no obstacle near), preferring the centre.
        private int SafeSide(Bounds me, int lane, float floor)
        {
            int[] order = lane < 0 ? new[] { 1 } : lane > 0 ? new[] { -1 } :
                (Random.value < 0.5f ? new[] { -1, 1 } : new[] { 1, -1 });
            foreach (int dir in order)
                if (LaneFree(lane + dir, me, floor, -1.5f, 4f))
                    return dir;
            return 0;
        }

        private bool LaneFree(int lane, Bounds me, float floor, float fromDz, float toDz)
        {
            if (lane < -1 || lane > 1)
                return false;
            float x = centerX + lane * laneWidth;
            foreach (Obstacle o in Obstacle.Active)
            {
                Bounds b = o.GetComponent<Collider>().bounds;
                if (Mathf.Abs(b.min.y - floor) > 3f)
                    continue;
                float dz = b.min.z - me.max.z;
                float dzEnd = b.max.z - me.min.z;
                if (dzEnd < fromDz || dz > toDz)
                    continue;
                if (Mathf.Abs(b.center.x - x) < b.extents.x + me.extents.x + 0.1f)
                    return false;
            }
            return true;
        }

        // ---------------- ground enemies: lane attack ----------------

        private bool GroundEnemies(Vector3 p, int lane, float floor)
        {
            foreach (Enemy e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (e.IsKilled || e.Type != Enemy.EnemyType.Ground || Mathf.Abs(e.transform.position.y - floor) > 3f)
                    continue;
                float dz = e.transform.position.z - p.z;
                if (dz < -0.5f || dz > 9f)
                    continue;
                int enemyLane = Mathf.RoundToInt((e.transform.position.x - centerX) / laneWidth);
                // A plain jump can't clear a ground enemy's front zone (by design):
                // a stomp is the fall out of an air kill onto the enemy behind it.
                // Airborne, keep the lane and drop onto its head.
                if (preferStomp && enemyLane == lane && dz > 0f && !player.IsGrounded)
                {
                    if (!player.IsFastFalling && dz <= stompDropAt && p.y > e.transform.position.y + 0.8f)
                        Act(player.RequestSlide, 0.25f);
                    return true;
                }
                if (enemyLane == lane && dz > sidestepFrom && player.IsGrounded)
                {
                    int dodge = lane <= 0 ? 1 : -1;
                    Bounds me = body.bounds;
                    if (!LaneFree(lane + dodge, me, floor, -1f, 5f))
                        dodge = -dodge;
                    if (LaneFree(lane + dodge, me, floor, -1f, 5f))
                        Move(dodge);
                    return true;
                }
                if (Mathf.Abs(enemyLane - lane) == 1 && dz < laneAttackAt)
                {
                    Move(enemyLane - lane);
                    return true;
                }
            }
            return false;
        }

        // ---------------- pickups ----------------

        private void SeekPickup(Bounds me, int lane, float floor)
        {
            foreach (PowerUpPickup pickup in FindObjectsByType<PowerUpPickup>(FindObjectsSortMode.None))
            {
                Vector3 at = pickup.transform.position;
                float dz = at.z - me.center.z;
                if (dz < 3f || dz > 16f || at.y - floor > 3f)
                    continue;
                int target = Mathf.Clamp(Mathf.RoundToInt((at.x - centerX) / laneWidth), -1, 1);
                if (target == lane)
                    return;
                int dir = target > lane ? 1 : -1;
                if (LaneFree(lane + dir, me, floor, -1.5f, 6f))
                    Move(dir);
                return;
            }
        }

        // ---------------- helpers ----------------

        private float FloorUnder(Bounds bounds)
        {
            float best = 0f, bestDistance = float.PositiveInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(bounds.center, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(player.transform) || hit.collider.GetComponentInParent<Enemy>() != null ||
                    hit.collider.GetComponentInParent<Obstacle>() != null || hit.distance >= bestDistance)
                    continue;
                bestDistance = hit.distance;
                best = hit.point.y;
            }
            return best;
        }

        private void Move(int direction)
        {
            if (direction > 0)
                Act(player.RequestMoveRight, 0.12f);
            else if (direction < 0)
                Act(player.RequestMoveLeft, 0.12f);
        }

        private void Act(System.Action action, float cooldown)
        {
            action();
            nextActionTime = Time.time + cooldown;
        }
    }
}
#endif
