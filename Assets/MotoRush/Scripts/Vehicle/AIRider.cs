// =============================================================================
// AIRider.cs
// A computer-controlled rival. It follows the track centre line (waypoints
// from TrackPath), slows down before corners, changes lanes and rides up ramps.
// Its "total distance" is used to count laps and race positions.
// =============================================================================
using MotoRush.Track;
using UnityEngine;

namespace MotoRush.Vehicle
{
    public class AIRider : MonoBehaviour
    {
        public string RiderName { get; private set; }
        public float TotalDistance { get; private set; }  // can be negative before the start line
        public bool Finished { get; private set; }
        public float FinishTime { get; private set; }
        public BikeVisual Visual { get; private set; }

        private TrackPath track;
        private float topSpeed;
        private float speed;
        private float lane, targetLane, laneTimer;
        private float height;
        private float lean;
        private System.Random rng;

        public void Init(TrackPath path, BikeVisual visual, string riderName, float topSpeedMs, int seed)
        {
            track = path;
            Visual = visual;
            RiderName = riderName;
            topSpeed = topSpeedMs;
            rng = new System.Random(seed);
            visual.transform.SetParent(transform, false);

            // Trigger collider so the player can bump into it.
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.8f, 0f);
            col.height = 1.6f;
            col.radius = 0.45f;
            col.direction = 2; // along Z (bike length)
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
        }

        public void ResetTo(float startDistance, float startLane)
        {
            TotalDistance = startDistance;
            lane = targetLane = startLane;
            speed = 0f;
            Finished = false;
            FinishTime = 0f;
            laneTimer = 2f + (float)rng.NextDouble() * 3f;
            height = 0f;
            Place(0f);
        }

        /// <summary>Called every frame by GameManager while the race is running.</summary>
        public void Drive(float dt, float playerTotalDistance, int laps, float raceTime)
        {
            // Slow down before corners: look 30 m ahead and measure how much the track turns.
            float turn = Mathf.Abs(track.TurnAngle(TotalDistance, 30f));
            float cornerFactor = Mathf.Lerp(1f, 0.62f, Mathf.Clamp01(turn / 60f));

            // Rubber banding: keep the race close but beatable.
            float gap = TotalDistance - playerTotalDistance;
            float band = gap > 80f ? 0.9f : (gap < -80f ? 1.08f : 1f);

            float target = Finished ? topSpeed * 0.4f : topSpeed * cornerFactor * band;
            speed = Mathf.MoveTowards(speed, target, (speed < target ? 9f : 14f) * dt);
            TotalDistance += speed * dt;

            // Random lane changes.
            laneTimer -= dt;
            if (laneTimer <= 0f)
            {
                laneTimer = 2.5f + (float)rng.NextDouble() * 4f;
                targetLane = ((float)rng.NextDouble() * 2f - 1f) * (track.HalfWidth - 2f);
            }
            lane = Mathf.MoveTowards(lane, targetLane, 2.5f * dt);

            if (!Finished && TotalDistance >= laps * track.Length)
            {
                Finished = true;
                FinishTime = raceTime;
            }
            Place(dt);
        }

        /// <summary>Moves the rider to its spot on the track and animates the model.</summary>
        public void Place(float dt)
        {
            track.GetFrame(TotalDistance, out Vector3 p, out Vector3 forward, out Vector3 right);
            Vector3 pos = p + right * lane;

            // Find the ground height (ramps) with a raycast from above.
            float groundY = 0f;
            if (Physics.Raycast(pos + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
                groundY = hit.point.y;
            height = (groundY > height || dt <= 0f) ? groundY : Mathf.MoveTowards(height, groundY, 9f * dt); // fall after a ramp
            pos.y = height;

            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            float turn = track.TurnAngle(TotalDistance, 12f);
            lean = Mathf.Clamp(turn * 1.4f, -30f, 30f);
            if (dt > 0f) Visual.Animate(speed, Mathf.Clamp(turn / 20f, -1f, 1f), lean, dt);
        }
    }
}
