// =============================================================================
// BoostPickup.cs
// A glowing nitro crystal. It rotates and bobs up and down (animation).
// Riding through it fills the nitro bar; it comes back after a few seconds.
// =============================================================================
using MotoRush.Core;
using MotoRush.Visuals;
using UnityEngine;

namespace MotoRush.Gameplay
{
    public class BoostPickup : MonoBehaviour
    {
        public const float RespawnTime = 6f;

        private Transform model;
        private float baseY;
        private float hiddenTimer;
        private float phase;

        public static BoostPickup Create(Vector3 position, Transform parent, Material glow)
        {
            var go = new GameObject("BoostPickup");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var p = go.AddComponent<BoostPickup>();

            p.model = new GameObject("Model").transform;
            p.model.SetParent(go.transform, false);
            // Two rotated cubes make a star/crystal shape.
            for (int i = 0; i < 2; i++)
            {
                var c = UnityCompat.Primitive(PrimitiveType.Cube, "Crystal" + i, p.model);
                c.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
                c.transform.localRotation = Quaternion.Euler(45f, i * 45f, 45f);
                c.GetComponent<Renderer>().sharedMaterial = glow;
            }

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.6f;
            col.center = new Vector3(0f, 0.6f, 0f);
            go.AddComponent<Rigidbody>().isKinematic = true;

            p.baseY = 1.1f;
            p.phase = position.x * 0.37f + position.z * 0.11f;
            return p;
        }

        private void Update()
        {
            if (hiddenTimer > 0f)
            {
                hiddenTimer -= Time.deltaTime;
                if (hiddenTimer <= 0f) model.gameObject.SetActive(true);
                return;
            }
            // Animation: rotate around Y + bob with a sine wave.
            model.localRotation = Quaternion.Euler(0f, Time.time * 120f, 0f);
            model.localPosition = new Vector3(0f, baseY + Mathf.Sin(Time.time * 3f + phase) * 0.25f, 0f);
        }

        /// <summary>Returns true if it was available (and hides it).</summary>
        public bool TryCollect()
        {
            if (hiddenTimer > 0f) return false;
            hiddenTimer = RespawnTime;
            model.gameObject.SetActive(false);
            return true;
        }

        public void ResetPickup()
        {
            hiddenTimer = 0f;
            model.gameObject.SetActive(true);
        }
    }
}
