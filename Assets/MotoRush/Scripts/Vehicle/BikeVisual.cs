// =============================================================================
// BikeVisual.cs
// Builds a motorcycle + rider out of primitive shapes (3D modeling with
// translate / rotate / scale of cubes, spheres, cylinders and capsules)
// and animates it: wheels spin with speed, the bike leans into turns.
// Used by both the player bike and the AI rivals.
// =============================================================================
using MotoRush.Core;
using MotoRush.Visuals;
using UnityEngine;

namespace MotoRush.Vehicle
{
    public class BikeVisual : MonoBehaviour
    {
        public const float WheelRadius = 0.36f;

        public Transform LeanPivot { get; private set; }   // rotates around Z for leaning
        public Transform FrontWheel { get; private set; }  // spins around X
        public Transform RearWheel { get; private set; }
        public Transform Handlebar { get; private set; }   // turns around Y with steering
        public Transform ExhaustPoint { get; private set; }
        public Transform HeadCamPoint { get; private set; } // first-person camera position
        public Light Headlight { get; private set; }

        private float wheelAngle;
        private float currentLean;

        /// <summary>Creates the model. The returned object's origin is the ground contact point.</summary>
        public static BikeVisual Create(string name, Color paint, Color riderColor, bool withHeadlight)
        {
            var root = new GameObject(name);
            var v = root.AddComponent<BikeVisual>();
            v.Build(paint, riderColor, withHeadlight);
            return v;
        }

        private void Build(Color paint, Color riderColor, bool withHeadlight)
        {
            Material paintMat = MaterialFactory.BikePaint(paint);
            Material rubber = MaterialFactory.Rubber();
            Material chrome = MaterialFactory.Chrome();
            Material black = MaterialFactory.Lit(new Color(0.08f, 0.08f, 0.09f), null, null, 0.2f, 0.4f);
            Material riderMat = MaterialFactory.Lit(riderColor, null, null, 0.1f, 0.35f);
            Material visor = MaterialFactory.Lit(new Color(0.05f, 0.05f, 0.08f), null, null, 0.9f, 0.95f);
            Material lightGlow = MaterialFactory.Emissive(Color.white, new Color(2f, 2f, 1.6f));
            Material tailGlow = MaterialFactory.Emissive(new Color(0.6f, 0f, 0f), new Color(2f, 0f, 0f));

            LeanPivot = new GameObject("LeanPivot").transform;
            LeanPivot.SetParent(transform, false);

            float r = WheelRadius;
            RearWheel = MakeWheel("RearWheel", new Vector3(0f, r, -0.72f), rubber, chrome);
            FrontWheel = MakeWheel("FrontWheel", new Vector3(0f, r, 0.72f), rubber, chrome);

            // Frame and body
            Part(PrimitiveType.Cube, "Frame", new Vector3(0f, 0.62f, -0.05f), new Vector3(0.26f, 0.32f, 1.05f), Vector3.zero, black);
            Part(PrimitiveType.Sphere, "Tank", new Vector3(0f, 0.86f, 0.22f), new Vector3(0.42f, 0.32f, 0.62f), Vector3.zero, paintMat);
            Part(PrimitiveType.Cube, "Fairing", new Vector3(0f, 0.9f, 0.62f), new Vector3(0.44f, 0.42f, 0.28f), new Vector3(-25f, 0f, 0f), paintMat);
            Part(PrimitiveType.Cube, "Windscreen", new Vector3(0f, 1.12f, 0.6f), new Vector3(0.36f, 0.22f, 0.04f), new Vector3(-35f, 0f, 0f), visor);
            Part(PrimitiveType.Cube, "Seat", new Vector3(0f, 0.84f, -0.3f), new Vector3(0.3f, 0.1f, 0.55f), Vector3.zero, black);
            Part(PrimitiveType.Cube, "TailCowl", new Vector3(0f, 0.86f, -0.66f), new Vector3(0.3f, 0.16f, 0.36f), new Vector3(12f, 0f, 0f), paintMat);
            Part(PrimitiveType.Cube, "TailLight", new Vector3(0f, 0.86f, -0.85f), new Vector3(0.18f, 0.06f, 0.03f), Vector3.zero, tailGlow);
            Part(PrimitiveType.Cylinder, "Exhaust", new Vector3(0.17f, 0.48f, -0.55f), new Vector3(0.1f, 0.3f, 0.1f), new Vector3(80f, 0f, 0f), chrome);

            // Front fork + handlebar (turns with steering)
            Handlebar = new GameObject("Steering").transform;
            Handlebar.SetParent(LeanPivot, false);
            Handlebar.localPosition = new Vector3(0f, 1.0f, 0.55f);
            Part(PrimitiveType.Cylinder, "Handlebar", new Vector3(0f, 0.04f, 0f), new Vector3(0.04f, 0.32f, 0.04f), new Vector3(0f, 0f, 90f), chrome, Handlebar);
            Part(PrimitiveType.Cube, "ForkL", new Vector3(-0.1f, -0.32f, 0.08f), new Vector3(0.05f, 0.62f, 0.05f), new Vector3(-20f, 0f, 0f), chrome, Handlebar);
            Part(PrimitiveType.Cube, "ForkR", new Vector3(0.1f, -0.32f, 0.08f), new Vector3(0.05f, 0.62f, 0.05f), new Vector3(-20f, 0f, 0f), chrome, Handlebar);
            Part(PrimitiveType.Sphere, "HeadlightLens", new Vector3(0f, -0.08f, 0.24f), new Vector3(0.16f, 0.16f, 0.08f), Vector3.zero, lightGlow, Handlebar);

            if (withHeadlight)
            {
                var lightGo = new GameObject("Headlight");
                lightGo.transform.SetParent(Handlebar, false);
                lightGo.transform.localPosition = new Vector3(0f, -0.08f, 0.3f);
                lightGo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                Headlight = lightGo.AddComponent<Light>();
                Headlight.type = LightType.Spot;
                Headlight.range = 40f;
                Headlight.spotAngle = 55f;
                Headlight.intensity = 3f;
                Headlight.color = new Color(1f, 0.95f, 0.8f);
            }

            // Rider
            Part(PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.22f, -0.12f), new Vector3(0.38f, 0.34f, 0.3f), new Vector3(50f, 0f, 0f), riderMat);
            Part(PrimitiveType.Sphere, "Helmet", new Vector3(0f, 1.48f, 0.18f), new Vector3(0.3f, 0.3f, 0.32f), Vector3.zero, paintMat);
            Part(PrimitiveType.Cube, "Visor", new Vector3(0f, 1.48f, 0.32f), new Vector3(0.22f, 0.1f, 0.06f), Vector3.zero, visor);
            Part(PrimitiveType.Capsule, "ArmL", new Vector3(-0.2f, 1.18f, 0.3f), new Vector3(0.1f, 0.24f, 0.1f), new Vector3(70f, 0f, 0f), riderMat);
            Part(PrimitiveType.Capsule, "ArmR", new Vector3(0.2f, 1.18f, 0.3f), new Vector3(0.1f, 0.24f, 0.1f), new Vector3(70f, 0f, 0f), riderMat);
            Part(PrimitiveType.Capsule, "LegL", new Vector3(-0.2f, 0.78f, -0.12f), new Vector3(0.13f, 0.3f, 0.13f), new Vector3(-60f, 0f, 0f), riderMat);
            Part(PrimitiveType.Capsule, "LegR", new Vector3(0.2f, 0.78f, -0.12f), new Vector3(0.13f, 0.3f, 0.13f), new Vector3(-60f, 0f, 0f), riderMat);

            ExhaustPoint = new GameObject("ExhaustPoint").transform;
            ExhaustPoint.SetParent(LeanPivot, false);
            ExhaustPoint.localPosition = new Vector3(0.17f, 0.45f, -0.72f);

            HeadCamPoint = new GameObject("HeadCam").transform;
            HeadCamPoint.SetParent(LeanPivot, false);
            HeadCamPoint.localPosition = new Vector3(0f, 1.5f, 0.3f);
        }

        private Transform MakeWheel(string name, Vector3 pos, Material rubber, Material chrome)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(LeanPivot, false);
            pivot.localPosition = pos;
            float d = WheelRadius * 2f;
            // Cylinder axis is Y; rotate 90 degrees around Z so the axle points sideways (X).
            Part(PrimitiveType.Cylinder, "Tire", Vector3.zero, new Vector3(d, 0.07f, d), new Vector3(0f, 0f, 90f), rubber, pivot);
            Part(PrimitiveType.Cylinder, "Rim", Vector3.zero, new Vector3(d * 0.62f, 0.075f, d * 0.62f), new Vector3(0f, 0f, 90f), chrome, pivot);
            // A spoke bar so the spinning is visible.
            Part(PrimitiveType.Cube, "Spoke", Vector3.zero, new Vector3(0.16f, d * 0.6f, 0.05f), Vector3.zero, chrome, pivot);
            return pivot;
        }

        private Transform Part(PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Vector3 euler,
                               Material mat, Transform parent = null)
        {
            var go = UnityCompat.Primitive(type, name, parent != null ? parent : LeanPivot);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        /// <summary>
        /// Animation for one frame.
        /// speed in m/s, steer -1..1, leanTarget in degrees (+ = lean right).
        /// </summary>
        public void Animate(float speed, float steer, float leanTarget, float dt)
        {
            // Wheel spin: angle (degrees) = distance / radius converted to degrees.
            wheelAngle += speed * dt / WheelRadius * Mathf.Rad2Deg;
            wheelAngle = Mathf.Repeat(wheelAngle, 360f);
            Quaternion spin = Quaternion.Euler(wheelAngle, 0f, 0f);
            RearWheel.localRotation = spin;
            FrontWheel.localRotation = spin;

            // Smooth leaning: rotation around the forward (Z) axis.
            currentLean = Mathf.Lerp(currentLean, leanTarget, 1f - Mathf.Exp(-6f * dt));
            LeanPivot.localRotation = Quaternion.Euler(0f, 0f, -currentLean);

            Handlebar.localRotation = Quaternion.Euler(0f, steer * 18f, 0f);
        }

        /// <summary>Instantly set the lean (used for the crash animation).</summary>
        public void SetLean(float degrees)
        {
            currentLean = degrees;
            LeanPivot.localRotation = Quaternion.Euler(0f, 0f, -degrees);
        }
    }
}
