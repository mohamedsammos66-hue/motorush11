// =============================================================================
// RollingBarrel.cs - a barrel that rolls from one side of the road to the other
// (translation + rotation animation). Touching it makes the player crash.
// =============================================================================
using MotoRush.Core;
using UnityEngine;

namespace MotoRush.Gameplay
{
    public class RollingBarrel : MonoBehaviour
    {
        private Transform barrel;
        private float range;
        private float speed = 5.5f;
        private float phase;
        private const float Radius = 0.6f;

        public static RollingBarrel Create(Vector3 position, Vector3 forward, float roadHalfWidth,
                                           Transform parent, Material mat, float phase)
        {
            var root = new GameObject("RollingBarrel");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var r = root.AddComponent<RollingBarrel>();
            r.range = roadHalfWidth - 1.2f;
            r.phase = phase;

            var go = UnityCompat.Primitive(PrimitiveType.Cylinder, "Barrel", root.transform, true);
            go.transform.localScale = new Vector3(Radius * 2f, 0.75f, Radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<Hazard>();
            r.barrel = go.transform;
            r.Update();
            return r;
        }

        private void Update()
        {
            // Back and forth across the road (PingPong), and roll: angle = distance / radius.
            float x = Mathf.PingPong(Time.time * speed + phase, range * 2f) - range;
            float rollDegrees = x / Radius * Mathf.Rad2Deg;
            barrel.localPosition = new Vector3(x, Radius, 0f);
            // Lie the cylinder along the track (Euler 90 on X), then roll around the track direction.
            barrel.localRotation = Quaternion.AngleAxis(-rollDegrees, Vector3.forward) * Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
