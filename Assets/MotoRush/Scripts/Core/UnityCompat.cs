// =============================================================================
// UnityCompat.cs
// Small helpers that hide API names that changed between Unity versions
// (Unity 2021/2022 LTS vs Unity 6), so the code compiles on all of them.
// =============================================================================
using UnityEngine;

namespace MotoRush.Core
{
    public static class UnityCompat
    {
        public static Vector3 GetVelocity(Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody rb, Vector3 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        /// <summary>A physics material with no friction and no bounce (used by the bike sphere).</summary>
#if UNITY_6000_0_OR_NEWER
        public static PhysicsMaterial CreateFrictionlessMaterial()
        {
            var m = new PhysicsMaterial("Frictionless");
            m.frictionCombine = PhysicsMaterialCombine.Minimum;
            m.bounceCombine = PhysicsMaterialCombine.Minimum;
#else
        public static PhysicMaterial CreateFrictionlessMaterial()
        {
            var m = new PhysicMaterial("Frictionless");
            m.frictionCombine = PhysicMaterialCombine.Minimum;
            m.bounceCombine = PhysicMaterialCombine.Minimum;
#endif
            m.dynamicFriction = 0f;
            m.staticFriction = 0f;
            m.bounciness = 0f;
            return m;
        }

        public static T FindFirst<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        public static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        /// <summary>CreatePrimitive without the collider (for decoration parts).</summary>
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }
    }
}
