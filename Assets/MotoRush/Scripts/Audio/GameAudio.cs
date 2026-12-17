// =============================================================================
// GameAudio.cs
// All sounds are generated with code (no audio files):
//   engine (looping, pitch follows the speed), nitro pickup, crash, horn,
//   countdown beeps.
// =============================================================================
using MotoRush.Vehicle;
using UnityEngine;

namespace MotoRush.Audio
{
    public class GameAudio : MonoBehaviour
    {
        private const int Rate = 44100;

        private AudioSource engine, sfx;
        private AudioClip pickupClip, crashClip, hornClip, beepClip, goClip;
        private BikeController bike;

        public void Init(BikeController target)
        {
            bike = target;
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = MakeEngine();
            engine.loop = true;
            engine.volume = 0.32f;
            engine.spatialBlend = 0f;
            engine.Play();

            sfx = gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 0f;

            pickupClip = MakeSweep(600f, 1500f, 0.25f, 0.5f);
            crashClip = MakeNoise(0.7f, 0.8f);
            hornClip = MakeHorn();
            beepClip = MakeTone(660f, 0.18f, 0.5f);
            goClip = MakeTone(1320f, 0.4f, 0.5f);
        }

        private void Update()
        {
            if (bike == null) return;
            // Engine pitch rises with speed, a little extra when boosting.
            float s = Mathf.Clamp01(Mathf.Abs(bike.Speed) / bike.maxSpeedNitro);
            float pitch = 0.6f + s * 1.7f + (bike.IsBoosting ? 0.25f : 0f);
            engine.pitch = Mathf.Lerp(engine.pitch, pitch, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        public void PlayPickup() => sfx.PlayOneShot(pickupClip);
        public void PlayCrash() => sfx.PlayOneShot(crashClip);
        public void PlayHorn() => sfx.PlayOneShot(hornClip, 0.7f);
        public void PlayBeep() => sfx.PlayOneShot(beepClip);
        public void PlayGo() => sfx.PlayOneShot(goClip);

        // ---------------------------------------------------- sound synthesis
        private static AudioClip Create(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>1 second loop: sawtooth + harmonics at 50 Hz (a whole number of cycles, so it loops cleanly).</summary>
        private static AudioClip MakeEngine()
        {
            var d = new float[Rate];
            const float f = 50f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float saw = 2f * (t * f - Mathf.Floor(t * f + 0.5f));
                float rumble = Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * f * 3f * t) * 0.2f;
                float pulse = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 10f * t); // cylinder "chug"
                d[i] = (saw * 0.45f + rumble) * pulse * 0.6f;
            }
            return Create("Engine", d);
        }

        private static AudioClip MakeSweep(float f0, float f1, float len, float vol)
        {
            var d = new float[(int)(Rate * len)];
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length;
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, k) / Rate;
                d[i] = Mathf.Sin(phase) * vol * (1f - k);
            }
            return Create("Pickup", d);
        }

        private static AudioClip MakeNoise(float len, float vol)
        {
            var d = new float[(int)(Rate * len)];
            var rng = new System.Random(5);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length;
                lp = Mathf.Lerp(lp, (float)rng.NextDouble() * 2f - 1f, 0.25f); // low-pass filtered noise
                d[i] = lp * vol * Mathf.Pow(1f - k, 2f);
            }
            return Create("Crash", d);
        }

        private static AudioClip MakeHorn()
        {
            var d = new float[(int)(Rate * 0.45f)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float a = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 415f * t)) + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 523f * t));
                float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((0.45f - t) * 20f);
                d[i] = a * 0.18f * env;
            }
            return Create("Horn", d);
        }

        private static AudioClip MakeTone(float f, float len, float vol)
        {
            var d = new float[(int)(Rate * len)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * vol * Mathf.Clamp01((len - t) * 10f);
            }
            return Create("Tone", d);
        }
    }
}
