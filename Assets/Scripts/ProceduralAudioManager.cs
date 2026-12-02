using UnityEngine;

namespace NeonKouba
{
    /// <summary>
    /// Generates all hover-engine, SpaceX booster, pickup, dropoff, boost-ring,
    /// and impact sound effects procedurally via AudioClip.Create (zero external audio files needed).
    /// </summary>
    public sealed class ProceduralAudioManager : MonoBehaviour
    {
        private AudioSource _engineSrc;
        private AudioSource _sfxSrc;

        private AudioClip _pickupClip;
        private AudioClip _dropoffClip;
        private AudioClip _boostRingClip;
        private AudioClip _impactClip;
        private AudioClip _tickClip;
        private AudioClip _rollClip;

        private void Awake()
        {
            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.loop = true;
            _engineSrc.playOnAwake = false;
            _engineSrc.volume = 0.22f;
            _engineSrc.clip = CreateHoverLoopClip();
            _engineSrc.Play();

            _sfxSrc = gameObject.AddComponent<AudioSource>();
            _sfxSrc.loop = false;
            _sfxSrc.playOnAwake = false;
            _sfxSrc.volume = 0.55f;

            _pickupClip    = CreateChimeClip(new[] { 523.25f, 659.25f, 783.99f }, 0.28f);
            _dropoffClip   = CreateChimeClip(new[] { 587.33f, 739.99f, 880.00f, 1174.66f }, 0.42f);
            _boostRingClip = CreateSweepClip(280f, 1180f, 0.30f);
            _impactClip    = CreateImpactClip(0.22f);
            _tickClip      = CreateChimeClip(new[] { 987.77f }, 0.08f);
            _rollClip      = CreateSweepClip(540f, 240f, 0.24f);
        }

        public void UpdateEngineAudio(float speedNorm, bool boosting)
        {
            if (_engineSrc == null) return;
            float targetPitch = Mathf.Lerp(0.75f, 1.55f, Mathf.Clamp01(speedNorm)) + (boosting ? 0.32f : 0f);
            float targetVol = Mathf.Lerp(0.14f, 0.30f, Mathf.Clamp01(speedNorm)) + (boosting ? 0.12f : 0f);
            _engineSrc.pitch = Mathf.Lerp(_engineSrc.pitch, targetPitch, Time.deltaTime * 8f);
            _engineSrc.volume = Mathf.Lerp(_engineSrc.volume, targetVol, Time.deltaTime * 8f);
        }

        public void PlayPickup()        => PlayOneShotSafe(_pickupClip, 0.75f);
        public void PlayDropoff()       => PlayOneShotSafe(_dropoffClip, 0.85f);
        public void PlayBoostRing()     => PlayOneShotSafe(_boostRingClip, 0.75f);
        public void PlayImpact()        => PlayOneShotSafe(_impactClip, 0.80f);
        public void PlayCountdownTick() => PlayOneShotSafe(_tickClip, 0.45f);
        public void PlayBarrelRoll()    => PlayOneShotSafe(_rollClip, 0.65f);

        private void PlayOneShotSafe(AudioClip clip, float vol)
        {
            if (_sfxSrc != null && clip != null)
                _sfxSrc.PlayOneShot(clip, vol);
        }

        private static AudioClip CreateHoverLoopClip()
        {
            const int sr = 22050;
            const int len = sr; // 1 second seamless loop
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float s1 = Mathf.Sin(2f * Mathf.PI * 82f * t) * 0.45f;
                float s2 = Mathf.Sin(2f * Mathf.PI * 164f * t) * 0.25f;
                float s3 = Mathf.Sin(2f * Mathf.PI * 246f * t) * 0.12f;
                data[i] = Mathf.Clamp(s1 + s2 + s3, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("HoverLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(float[] freqs, float duration)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            float[] data = new float[len];
            float step = duration / freqs.Length;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                int idx = Mathf.Min(freqs.Length - 1, Mathf.FloorToInt(t / step));
                float localT = t - idx * step;
                float env = Mathf.Exp(-localT * 10f) * (1f - t / duration);
                float sig = Mathf.Sin(2f * Mathf.PI * freqs[idx] * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * freqs[idx] * t);
                data[i] = sig * env * 0.45f;
            }
            var clip = AudioClip.Create("Chime", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSweepClip(float fStart, float fEnd, float duration)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float u = (float)i / len;
                float f = Mathf.Lerp(fStart, fEnd, u * u);
                phase += 2f * Mathf.PI * f / sr;
                float env = Mathf.Sin(u * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * 0.55f;
            }
            var clip = AudioClip.Create("Sweep", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateImpactClip(float duration)
        {
            const int sr = 22050;
            int len = Mathf.Max(256, Mathf.RoundToInt(sr * duration));
            float[] data = new float[len];
            var rng = new System.Random(1337);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 18f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 48f, t / duration) * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                data[i] = (thud * 0.75f + noise) * env * 0.65f;
            }
            var clip = AudioClip.Create("Impact", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
