// =============================================================================
// BikeCamera.cs
// Dynamic camera controlled by user input.
//   Chase mode (third-person): follows behind the bike, mouse orbits around it,
//                              and slowly returns behind the bike.
//   Helmet mode (first-person): camera at the rider's eyes, mouse looks around.
// Press C to switch. The field of view widens with speed (sense of speed),
// which changes the perspective projection matrix every frame.
// =============================================================================
using MotoRush.Core;
using MotoRush.Vehicle;
using UnityEngine;

namespace MotoRush.CameraSystem
{
    [RequireComponent(typeof(Camera))]
    public class BikeCamera : MonoBehaviour
    {
        public enum Mode { Chase, Helmet }

        public Mode CurrentMode { get; private set; } = Mode.Chase;
        public bool MouseLookEnabled { get; set; }

        [Header("Chase")]
        public float distance = 6.2f;
        public float height = 1.9f;
        public float followSharpness = 9f;

        [Header("Mouse")]
        public float mouseSensitivity = 2.2f;
        public float returnDelay = 1.2f;

        [Header("Field of view")]
        public float baseFov = 62f;
        public float speedFov = 18f;
        public float boostFov = 8f;

        private BikeController target;
        private Camera cam;
        private float orbitYaw, orbitPitch = 10f;
        private float lastMouseTime;
        private float shake;

        public void Init(BikeController bike)
        {
            target = bike;
            cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1500f;
            cam.fieldOfView = baseFov;
            SnapBehind();
        }

        public void SnapBehind()
        {
            orbitYaw = 0f;
            orbitPitch = 10f;
            if (target == null) return;
            Quaternion rot = Quaternion.Euler(orbitPitch, target.Heading, 0f);
            transform.position = target.transform.position + Vector3.up * height + rot * new Vector3(0f, 0f, -distance);
            transform.rotation = rot;
        }

        public void ToggleMode()
        {
            CurrentMode = CurrentMode == Mode.Chase ? Mode.Helmet : Mode.Chase;
            orbitYaw = 0f;
            orbitPitch = CurrentMode == Mode.Chase ? 10f : 0f;
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;

            // Mouse look / orbit.
            if (MouseLookEnabled)
            {
                Vector2 m = GameInput.MouseDelta * mouseSensitivity;
                if (m.sqrMagnitude > 0.0001f) lastMouseTime = Time.time;
                orbitYaw += m.x;
                orbitPitch = Mathf.Clamp(orbitPitch - m.y, CurrentMode == Mode.Chase ? -5f : -40f, CurrentMode == Mode.Chase ? 45f : 40f);
            }
            // After a moment without mouse movement, swing back behind the bike.
            if (Time.time - lastMouseTime > returnDelay)
            {
                orbitYaw = Mathf.LerpAngle(orbitYaw, 0f, 2.5f * dt);
                orbitPitch = Mathf.Lerp(orbitPitch, CurrentMode == Mode.Chase ? 10f : 0f, 2.5f * dt);
            }
            orbitYaw = Mathf.Repeat(orbitYaw + 180f, 360f) - 180f;

            if (CurrentMode == Mode.Chase)
            {
                Quaternion rot = Quaternion.Euler(orbitPitch, target.Heading + orbitYaw, 0f);
                Vector3 pivot = target.transform.position + Vector3.up * height;
                Vector3 desired = pivot + rot * new Vector3(0f, 0f, -distance - Mathf.Abs(target.Speed) * 0.03f);
                if (desired.y < 0.4f) desired.y = 0.4f;
                float k = 1f - Mathf.Exp(-followSharpness * dt);  // frame-rate independent smoothing
                transform.position = Vector3.Lerp(transform.position, desired, k);
                transform.rotation = Quaternion.LookRotation(pivot + Vector3.up * 0.2f - transform.position, Vector3.up);
            }
            else
            {
                Transform eye = target.Visual.HeadCamPoint;
                transform.position = eye.position;
                Quaternion bikeRot = Quaternion.Euler(0f, target.Heading, 0f);
                // Tilt with the bike lean a little for a more dynamic helmet view.
                float roll = -target.SteerInput * Mathf.Clamp01(Mathf.Abs(target.Speed) / 18f) * 14f;
                transform.rotation = bikeRot * Quaternion.Euler(orbitPitch + 4f, orbitYaw, roll);
            }

            // Camera shake (crashes).
            if (shake > 0f)
            {
                transform.position += Random.insideUnitSphere * shake * 0.3f;
                shake = Mathf.MoveTowards(shake, 0f, 2f * dt);
            }

            // Speed-based field of view = changing the perspective projection.
            float speed01 = Mathf.Clamp01(target.Speed / target.maxSpeedNitro);
            float fov = baseFov + speedFov * speed01 + (target.IsBoosting ? boostFov : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-4f * dt));
        }
    }
}
