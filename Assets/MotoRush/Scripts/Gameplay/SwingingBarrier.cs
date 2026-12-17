// =============================================================================
// SwingingBarrier.cs - a heavy block on an arm that swings across the road like a
// pendulum (rotation animation). Touching it makes the player crash.
// =============================================================================
using MotoRush.Core;
using UnityEngine;

namespace MotoRush.Gameplay
{
    public class SwingingBarrier : MonoBehaviour
    {
        private Transform pivot;
        private float amplitude = 58f;  // degrees
        private float period = 3.2f;    // seconds per full swing
        private float phase;

        /// <summary>Builds the gantry + pendulum. 'forward' is the track direction.</summary>
        public static SwingingBarrier Create(Vector3 position, Vector3 forward, float roadHalfWidth,
                                             Transform parent, Material frameMat, Material blockMat, float phase)
        {
            var root = new GameObject("SwingingBarrier");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            var s = root.AddComponent<SwingingBarrier>();
            s.phase = phase;

            float postX = roadHalfWidth + 1.5f;
            const float beamY = 7f;
            foreach (float side in new[] { -1f, 1f })
            {
                var post = UnityCompat.Primitive(PrimitiveType.Cube, "Post", root.transform, true);
                post.transform.localPosition = new Vector3(side * postX, beamY / 2f, 0f);
                post.transform.localScale = new Vector3(0.5f, beamY, 0.5f);
                post.GetComponent<Renderer>().sharedMaterial = frameMat;
            }
            var beam = UnityCompat.Primitive(PrimitiveType.Cube, "Beam", root.transform);
            beam.transform.localPosition = new Vector3(0f, beamY, 0f);
            beam.transform.localScale = new Vector3(postX * 2f + 0.5f, 0.5f, 0.5f);
            beam.GetComponent<Renderer>().sharedMaterial = frameMat;

            // Pendulum: pivot at the beam, rotates around the forward (Z) axis.
            s.pivot = new GameObject("Pivot").transform;
            s.pivot.SetParent(root.transform, false);
            s.pivot.localPosition = new Vector3(0f, beamY - 0.3f, 0f);
            s.pivot.gameObject.AddComponent<Hazard>();

            var arm = UnityCompat.Primitive(PrimitiveType.Cylinder, "Arm", s.pivot);
            arm.transform.localPosition = new Vector3(0f, -2.6f, 0f);
            arm.transform.localScale = new Vector3(0.15f, 2.6f, 0.15f);
            arm.GetComponent<Renderer>().sharedMaterial = frameMat;

            var block = UnityCompat.Primitive(PrimitiveType.Cube, "Block", s.pivot, true);
            block.transform.localPosition = new Vector3(0f, -5.5f, 0f);
            block.transform.localScale = new Vector3(3f, 1.6f, 0.9f);
            block.GetComponent<Renderer>().sharedMaterial = blockMat;
            block.GetComponent<Collider>().isTrigger = true;
            block.AddComponent<Rigidbody>().isKinematic = true;
            return s;
        }

        private void Update()
        {
            // Pendulum motion: angle = A * sin(2*pi*t / T)
            float angle = amplitude * Mathf.Sin((Time.time / period) * Mathf.PI * 2f + phase);
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
