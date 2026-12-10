using UnityEngine;

namespace LetThemEat.Core
{
    /// <summary>
    /// Procedural cheeky retro audio synthesizer using Unity AudioClip.Create.
    /// Generates punchy gunshots, splats, XP dings, crate fanfare, and boss roars at startup
    /// so zero external audio files are needed.
    /// </summary>
    public class AudioSynth : MonoBehaviour
    {
        public static AudioSynth Instance { get; private set; }

        private AudioSource _source;
        private AudioClip _shotClip;
        private AudioClip _shotgunClip;
        private AudioClip _splatClip;
        private AudioClip _xpClip;
        private AudioClip _jumpClip;
        private AudioClip _hurtClip;
        private AudioClip _crateClip;
        private AudioClip _bossClip;
        private AudioClip _explosionClip;
        private float _lastXpTime;
        private float _lastSplatTime;

        private void Awake()
        {
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.spatialBlend = 0f;
            _source.volume = 0.45f;

            _shotClip = MakeSweep(0.08f, 760f, 190f, 0.45f, true);
            _shotgunClip = MakeNoiseBurst(0.16f, 0.7f, 140f);
            _splatClip = MakeSweep(0.07f, 290f, 110f, 0.35f, false);
            _xpClip = MakeTone(0.09f, 880f, 1240f, 0.25f);
            _jumpClip = MakeTone(0.11f, 240f, 520f, 0.32f);
            _hurtClip = MakeSweep(0.18f, 180f, 70f, 0.65f, true);
            _crateClip = MakeArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.45f);
            _bossClip = MakeSweep(0.45f, 140f, 55f, 0.75f, true);
            _explosionClip = MakeNoiseBurst(0.28f, 0.85f, 95f);
        }

        public void PlayShot(bool heavy = false)
        {
            _source.pitch = Random.Range(0.92f, 1.12f);
            _source.PlayOneShot(heavy ? _shotgunClip : _shotClip, heavy ? 0.52f : 0.35f);
        }

        public void PlaySplat()
        {
            if (Time.unscaledTime - _lastSplatTime < 0.035f) return;
            _lastSplatTime = Time.unscaledTime;
            _source.pitch = Random.Range(0.85f, 1.25f);
            _source.PlayOneShot(_splatClip, 0.28f);
        }

        public void PlayXp()
        {
            if (Time.unscaledTime - _lastXpTime < 0.04f) return;
            _lastXpTime = Time.unscaledTime;
            _source.pitch = Random.Range(0.95f, 1.35f);
            _source.PlayOneShot(_xpClip, 0.22f);
        }

        public void PlayJump() => _source.PlayOneShot(_jumpClip, 0.35f);
        public void PlayHurt() => _source.PlayOneShot(_hurtClip, 0.55f);
        public void PlayCrateOpen() => _source.PlayOneShot(_crateClip, 0.60f);
        public void PlayBossSpawn() => _source.PlayOneShot(_bossClip, 0.70f);
        public void PlayExplosion() => _source.PlayOneShot(_explosionClip, 0.55f);

        private AudioClip MakeSweep(float dur, float f0, float f1, float amp, bool noisy)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                float env = (1f - t) * (1f - t);
                float sig = Mathf.Sign(Mathf.Sin(phase)) * 0.6f;
                if (noisy) sig += (Random.value * 2f - 1f) * 0.4f;
                data[i] = sig * env * amp;
            }
            var clip = AudioClip.Create("sweep", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeTone(float dur, float f0, float f1, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * amp;
            }
            var clip = AudioClip.Create("tone", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeNoiseBurst(float dur, float amp, float bassFreq)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += 2f * Mathf.PI * Mathf.Lerp(bassFreq, 38f, t) / sr;
                float env = Mathf.Pow(1f - t, 1.8f);
                data[i] = ((Random.value * 2f - 1f) * 0.55f + Mathf.Sin(phase) * 0.65f) * env * amp;
            }
            var clip = AudioClip.Create("burst", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeArpeggio(float[] notes, float stepDur, float amp)
        {
            int sr = 22050;
            int stepN = Mathf.CeilToInt(sr * stepDur);
            int total = stepN * notes.Length;
            float[] data = new float[total];
            for (int s = 0; s < notes.Length; s++)
            {
                float phase = 0f;
                for (int i = 0; i < stepN; i++)
                {
                    float t = i / (float)stepN;
                    phase += 2f * Mathf.PI * notes[s] / sr;
                    float env = (1f - t * 0.7f);
                    data[s * stepN + i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.3f) * env * amp;
                }
            }
            var clip = AudioClip.Create("arp", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
