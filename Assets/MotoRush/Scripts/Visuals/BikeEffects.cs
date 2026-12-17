// =============================================================================
// BikeEffects.cs
// Particle effects for the player bike:
//   exhaust smoke (more when accelerating, blue/orange flame with nitro)
//   dust behind the rear wheel when riding on the grass.
// =============================================================================
using MotoRush.Vehicle;
using UnityEngine;

namespace MotoRush.Visuals
{
    public class BikeEffects : MonoBehaviour
    {
        private BikeController bike;
        private ParticleSystem smoke, dust;

        public void Init(BikeController target)
        {
            bike = target;
            Material mat = MaterialFactory.Particles(TextureFactory.SoftDot());
            smoke = CreateSystem("ExhaustSmoke", bike.Visual.ExhaustPoint, Vector3.zero, mat, 0.6f, 1.5f, 0.12f, 0.3f);
            dust = CreateSystem("GrassDust", bike.Visual.LeanPivot, new Vector3(0f, 0.1f, -0.8f), mat, 1.0f, 2.5f, 0.4f, 0.9f);
        }

        private static ParticleSystem CreateSystem(string name, Transform parent, Vector3 localPos, Material mat,
                                                   float life, float speed, float minSize, float maxSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-10f, 180f, 0f); // emit backwards and a bit up

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.05f;

            // Fade out over the particle's life.
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            // Grow over the particle's life.
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            ps.Play();
            return ps;
        }

        private void Update()
        {
            if (bike == null) return;
            float speed = Mathf.Abs(bike.Speed);

            var smokeEmission = smoke.emission;
            var smokeMain = smoke.main;
            if (bike.IsBoosting)
            {
                smokeEmission.rateOverTime = 90f;
                smokeMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.7f, 1f), new Color(1f, 0.55f, 0.1f));
            }
            else
            {
                smokeEmission.rateOverTime = bike.IsCrashed ? 0f : 6f + speed * 0.8f;
                smokeMain.startColor = new Color(0.55f, 0.55f, 0.58f, 0.6f);
            }

            var dustEmission = dust.emission;
            dustEmission.rateOverTime = (bike.IsOffRoad && bike.IsGrounded && speed > 3f) ? 30f + speed * 2f : 0f;
            var dustMain = dust.main;
            dustMain.startColor = new Color(0.5f, 0.4f, 0.25f, 0.7f);
        }
    }
}
