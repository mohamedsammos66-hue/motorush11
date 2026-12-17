// =============================================================================
// BikeController.cs
// The player's motorcycle.
// Physics idea ("arcade sphere"): a frictionless physics sphere carries the
// bike. We push it with forces (engine, brake, nitro, grip), Unity's physics
// engine handles gravity, ramps, jumps and wall collisions. The 3D model
// (BikeVisual) is a child that is rotated to the heading + ground normal.
// =============================================================================
using MotoRush.Core;
using MotoRush.Gameplay;
using UnityEngine;

namespace MotoRush.Vehicle
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class BikeController : MonoBehaviour
    {
        [Header("Engine")]
        public float acceleration = 17f;      // m/s^2 at low speed
        public float maxSpeedRoad = 42f;      // ~150 km/h
        public float maxSpeedGrass = 17f;
        public float maxSpeedNitro = 56f;     // ~200 km/h
        public float nitroForce = 22f;
        public float brakeForce = 28f;
        public float reverseSpeed = 7f;

        [Header("Handling")]
        public float turnRateLow = 95f;       // degrees per second at low speed
        public float turnRateHigh = 58f;      // degrees per second at top speed
        public float grip = 9f;               // how fast sideways sliding is removed
        public float extraGravity = 9f;

        [Header("Nitro")]
        public float nitroUsePerSecond = 0.33f;

        public const float SphereRadius = 0.5f;

        // -------------------------------------------------------------- state
        public float Speed { get; private set; }          // forward speed (m/s), negative when reversing
        public float Heading { get; private set; }        // yaw in degrees
        public float Nitro { get; private set; } = 0.3f;  // 0..1
        public bool IsBoosting { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsOffRoad { get; set; }               // set by GameManager from the track position
        public bool IsCrashed { get; private set; }
        public bool InputEnabled { get; set; }
        public BikeVisual Visual { get; private set; }
        public float SteerInput => steerInput;

        public event System.Action OnCrash;
        public event System.Action OnPickup;

        private Rigidbody rb;
        private float throttleInput, brakeInput, steerInput;
        private bool nitroInput;
        private Vector3 groundNormal = Vector3.up;
        private float crashTimer;
        private float bumpCooldown;

        // Called by GameManager right after AddComponent.
        public void Init(BikeVisual visual)
        {
            Visual = visual;
            visual.transform.SetParent(transform, false);
            visual.transform.localPosition = new Vector3(0f, -SphereRadius, 0f);

            rb = GetComponent<Rigidbody>();
            rb.mass = 180f;
            rb.useGravity = true;
            rb.freezeRotation = true;                 // the sphere slides, the model is rotated by code
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = GetComponent<SphereCollider>();
            col.radius = SphereRadius;
            col.material = UnityCompat.CreateFrictionlessMaterial();
        }

        // ------------------------------------------------------------ input
        private void Update()
        {
            if (InputEnabled && !IsCrashed)
            {
                throttleInput = GameInput.Throttle;
                brakeInput = GameInput.Brake;
                steerInput = GameInput.Steer;
                nitroInput = GameInput.Nitro;
            }
            else
            {
                throttleInput = brakeInput = steerInput = 0f;
                nitroInput = false;
            }

            if (IsCrashed) crashTimer -= Time.deltaTime;
            bumpCooldown -= Time.deltaTime;

            UpdateVisual(Time.deltaTime);
        }

        public bool CrashFinished => IsCrashed && crashTimer <= 0f;

        // ---------------------------------------------------------- physics
        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // Ground check: ray from the sphere centre straight down.
            IsGrounded = Physics.Raycast(rb.position, Vector3.down, out RaycastHit hit, SphereRadius + 0.3f,
                                         ~0, QueryTriggerInteraction.Ignore);
            groundNormal = IsGrounded ? Vector3.Slerp(groundNormal, hit.normal, 0.3f) : Vector3.Slerp(groundNormal, Vector3.up, 0.05f);

            Vector3 velocity = UnityCompat.GetVelocity(rb);
            Vector3 forward = Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, Heading, 0f) * Vector3.right;
            Speed = Vector3.Dot(velocity, forward);

            // Steering: needs some speed; slower turning at high speed.
            float speedFactor = Mathf.Clamp01(Mathf.Abs(Speed) / 6f);
            float turnRate = Mathf.Lerp(turnRateLow, turnRateHigh, Mathf.Clamp01(Mathf.Abs(Speed) / maxSpeedRoad));
            if (!IsGrounded) turnRate *= 0.4f;
            Heading += steerInput * turnRate * speedFactor * Mathf.Sign(Speed + 0.01f) * dt;

            IsBoosting = nitroInput && Nitro > 0f && IsGrounded && !IsCrashed;
            if (IsBoosting) Nitro = Mathf.Max(0f, Nitro - nitroUsePerSecond * dt);

            if (IsGrounded && !IsCrashed)
            {
                // Project directions on the ground so we can drive up ramps.
                Vector3 fwdOnGround = Vector3.ProjectOnPlane(forward, groundNormal).normalized;
                float maxSpeed = IsOffRoad ? maxSpeedGrass : (IsBoosting ? maxSpeedNitro : maxSpeedRoad);

                // Engine: force gets smaller as we approach max speed.
                if (throttleInput > 0f && Speed < maxSpeed)
                {
                    float engine = acceleration * throttleInput * (1f - Mathf.Clamp01(Speed / maxSpeed) * 0.7f);
                    rb.AddForce(fwdOnGround * engine, ForceMode.Acceleration);
                }
                if (IsBoosting) rb.AddForce(fwdOnGround * nitroForce, ForceMode.Acceleration);

                // Brake, then reverse when almost stopped.
                if (brakeInput > 0f)
                {
                    if (Speed > 1f) rb.AddForce(-fwdOnGround * brakeForce * brakeInput, ForceMode.Acceleration);
                    else if (Speed > -reverseSpeed) rb.AddForce(-fwdOnGround * acceleration * 0.5f, ForceMode.Acceleration);
                }

                // Too fast (e.g. drove onto grass or nitro ended): slow down smoothly.
                if (Speed > maxSpeed) rb.AddForce(-fwdOnGround * (Speed - maxSpeed) * 2.5f, ForceMode.Acceleration);

                // Tyre grip: remove sideways velocity so the bike goes where it points.
                float sideways = Vector3.Dot(velocity, right);
                rb.AddForce(-right * sideways * grip, ForceMode.Acceleration);

                // Rolling resistance and air drag.
                Vector3 flatVel = Vector3.ProjectOnPlane(velocity, groundNormal);
                float drag = IsOffRoad ? 1.2f : 0.25f;
                if (throttleInput <= 0f) rb.AddForce(-flatVel * drag, ForceMode.Acceleration);
            }
            else if (IsCrashed)
            {
                UnityCompat.SetVelocity(rb, Vector3.Lerp(velocity, new Vector3(0f, velocity.y, 0f), 4f * dt));
            }

            // Extra gravity makes jumps feel less floaty.
            rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
        }

        // ----------------------------------------------------------- visuals
        private void UpdateVisual(float dt)
        {
            if (Visual == null) return;
            Vector3 forward = Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;
            Vector3 fwdOnGround = Vector3.ProjectOnPlane(forward, groundNormal).normalized;
            // Model rotation = heading + tilt to match the ground (ramps).
            Visual.transform.rotation = Quaternion.LookRotation(fwdOnGround, groundNormal);

            if (!IsCrashed)
            {
                float lean = steerInput * Mathf.Clamp01(Mathf.Abs(Speed) / 18f) * 32f;
                Visual.Animate(Speed, steerInput, lean, dt);
            }
        }

        // ------------------------------------------------------------ events
        private void OnTriggerEnter(Collider other)
        {
            if (IsCrashed) return;

            var pickup = other.GetComponentInParent<BoostPickup>();
            if (pickup != null && pickup.TryCollect())
            {
                Nitro = Mathf.Min(1f, Nitro + 0.45f);
                OnPickup?.Invoke();
                return;
            }

            if (other.GetComponentInParent<Hazard>() != null)
            {
                Crash();
                return;
            }

            var rival = other.GetComponentInParent<AIRider>();
            if (rival != null && bumpCooldown <= 0f)
            {
                // Bumped into a rival: lose some speed and get pushed sideways.
                bumpCooldown = 0.8f;
                Vector3 push = (transform.position - rival.transform.position);
                push.y = 0f;
                Vector3 v = UnityCompat.GetVelocity(rb) * 0.7f + push.normalized * 4f;
                UnityCompat.SetVelocity(rb, v);
            }
        }

        /// <summary>Hit an obstacle: the bike falls over, then GameManager respawns it.</summary>
        public void Crash()
        {
            if (IsCrashed) return;
            IsCrashed = true;
            crashTimer = 1.6f;
            Visual.SetLean(85f);
            OnCrash?.Invoke();
        }

        /// <summary>Puts the bike on the track at a position, facing a direction, standing still.</summary>
        public void Respawn(Vector3 position, Vector3 facing)
        {
            IsCrashed = false;
            rb.position = position + Vector3.up * (SphereRadius + 0.05f);
            transform.position = rb.position;
            UnityCompat.SetVelocity(rb, Vector3.zero);
            Heading = Quaternion.LookRotation(facing, Vector3.up).eulerAngles.y;
            groundNormal = Vector3.up;
            Speed = 0f;
            if (Visual != null) Visual.SetLean(0f);
        }

        public void ResetNitro(float amount) => Nitro = Mathf.Clamp01(amount);

        public Vector3 Velocity => rb != null ? UnityCompat.GetVelocity(rb) : Vector3.zero;
    }
}
