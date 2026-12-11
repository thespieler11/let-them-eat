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
        private AudioClip _coinClinkClip;
        private AudioClip _jumpClip;
        private AudioClip _hurtClip;
        private AudioClip _crateClip;
        private AudioClip _bossClip;
        private AudioClip _explosionClip;
        private AudioClip _clangClip;
        private AudioClip _shutterBreakClip;
        private AudioClip _chompClip;
        private AudioClip _landThudClip;
        private AudioClip _bigSplatClip;
        private AudioClip _segwayMountClip;
        private AudioClip _segwayDismountClip;
        private AudioClip _segwayLowBatClip;
        private AudioClip _segwayDeadClip;
        private AudioClip _segwayRamClip;
        private AudioClip _segwayHumClip;
        private AudioClip _propClatterClip;
        private AudioClip _mastermindHornClip;
        private AudioClip _doorSlamClip;
        private AudioClip _stageBossHornClip;
        private AudioClip _stageExitUnlockClip;
        private AudioClip _stageAdvanceClip;
        private AudioClip _victoryFanfareClip;
        private AudioClip _bossShockwaveClip;
        public bool MusicEnabled { get; private set; } = true;
        public bool SfxEnabled { get; private set; } = true;

        private AudioClip _glassShatterClip;
        private AudioClip _killComboClip;
        private AudioClip _unlockFanfareClip;
        private AudioClip _soapSplashClip;
        private AudioClip _nyxPulseClip;
        private AudioClip _mallMuzakChillClip;
        private AudioClip _mallSynthTensionClip;
        private AudioSource _segwayHumSource;
        private AudioSource _musicChillSource;
        private AudioSource _musicTensionSource;
        private float _musicTensionSmooth;
        private float _lastXpTime;
        private float _lastCoinClinkTime;
        private float _lastSplatTime;
        private float _lastClangTime;
        private float _lastBigSplatTime;
        private float _lastSegwayBeepTime;
        private float _lastSegwayRamTime;
        private float _lastPropClatterTime;
        private float _lastGlassShatterTime;
        private float _lastKillComboTime;
        private int _killComboStep;

        private static readonly float[] KillComboPentatonicPitches =
        {
            1.000f, 1.122f, 1.260f, 1.498f, 1.682f,
            2.000f, 2.245f, 2.520f
        };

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
            _coinClinkClip = MakeCoinClink(0.15f, 0.46f);
            _jumpClip = MakeTone(0.11f, 240f, 520f, 0.32f);
            _hurtClip = MakeSweep(0.18f, 180f, 70f, 0.65f, true);
            _crateClip = MakeArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.45f);
            _bossClip = MakeSweep(0.45f, 140f, 55f, 0.75f, true);
            _explosionClip = MakeNoiseBurst(0.28f, 0.85f, 95f);
            _clangClip = MakeMetallicClang(0.14f, 0.58f);
            _shutterBreakClip = MakeShutterCrash(0.42f, 0.88f);
            _chompClip = MakeChomp(0.26f, 0.72f);
            _landThudClip = MakeLandThud(0.24f, 0.90f);
            _bigSplatClip = MakeBigSplat(0.34f, 0.92f);

            _segwayMountClip = MakeSegwayMountDing(0.24f, 0.55f);
            _segwayDismountClip = MakeSegwayDismountClunk(0.20f, 0.65f);
            _segwayLowBatClip = MakeSegwayLowBatteryBeep(0.22f, 0.45f);
            _segwayDeadClip = MakeSegwayDeadWahWah(0.68f, 0.62f);
            _segwayRamClip = MakeSegwayRamBonk(0.14f, 0.64f);
            _segwayHumClip = MakeSegwayHumLoop(0.50f, 0.40f);
            _propClatterClip = MakePropClatter(0.19f, 0.60f);
            _mastermindHornClip = MakeMastermindHorn(1.05f, 0.88f);
            _doorSlamClip = MakeDoorSlam(0.32f, 0.84f);
            _stageBossHornClip = MakeStageBossHorn(1.15f, 0.92f);
            _stageExitUnlockClip = MakeArpeggio(new[] { 440f, 554.37f, 659.25f, 880f, 1108.73f }, 0.08f, 0.52f);
            _stageAdvanceClip = MakeArpeggio(new[] { 329.63f, 440f, 554.37f, 659.25f }, 0.10f, 0.55f);
            _victoryFanfareClip = MakeArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f }, 0.11f, 0.62f);
            _bossShockwaveClip = MakeNoiseBurst(0.36f, 0.92f, 68f);
            _glassShatterClip = MakeGlassShatter(0.38f, 0.86f);
            _killComboClip = MakeKillComboPop(0.11f, 0.42f);
            _unlockFanfareClip = MakeArpeggio(new[] { 523.25f, 659.25f, 783.99f, 987.77f, 1046.5f, 1318.5f }, 0.075f, 0.55f);
            _soapSplashClip = MakeSoapSplash(0.24f, 0.62f);
            _nyxPulseClip = MakeNyxShockPulse(0.22f, 0.54f);

            _segwayHumSource = gameObject.AddComponent<AudioSource>();
            _segwayHumSource.spatialBlend = 0f;
            _segwayHumSource.loop = true;
            _segwayHumSource.playOnAwake = false;
            _segwayHumSource.clip = _segwayHumClip;
            _segwayHumSource.volume = 0f;
            _segwayHumSource.pitch = 0.85f;

            // Procedural 90s Mall Muzak + Dusk Synthwave dual-layer loop (zero external audio files!)
            BuildProceduralMallSoundtrack();
            _musicChillSource = gameObject.AddComponent<AudioSource>();
            _musicChillSource.spatialBlend = 0f;
            _musicChillSource.loop = true;
            _musicChillSource.playOnAwake = false;
            _musicChillSource.clip = _mallMuzakChillClip;
            _musicChillSource.volume = 0f;

            _musicTensionSource = gameObject.AddComponent<AudioSource>();
            _musicTensionSource.spatialBlend = 0f;
            _musicTensionSource.loop = true;
            _musicTensionSource.playOnAwake = false;
            _musicTensionSource.clip = _mallSynthTensionClip;
            _musicTensionSource.volume = 0f;
        }

        public void SetSfxEnabled(bool enabled)
        {
            SfxEnabled = enabled;
            if (_source != null) _source.mute = !enabled;
            if (_segwayHumSource != null) _segwayHumSource.mute = !enabled;
        }

        public void SetMusicEnabled(bool enabled)
        {
            MusicEnabled = enabled;
            if (!enabled)
            {
                if (_musicChillSource != null && _musicChillSource.isPlaying) _musicChillSource.Pause();
                if (_musicTensionSource != null && _musicTensionSource.isPlaying) _musicTensionSource.Pause();
            }
            else
            {
                EnsureMusicPlaying();
            }
        }

        private void EnsureMusicPlaying()
        {
            if (!MusicEnabled) return;
            if (_musicChillSource != null && !_musicChillSource.isPlaying && _mallMuzakChillClip != null)
            {
                _musicChillSource.Play();
            }
            if (_musicTensionSource != null && !_musicTensionSource.isPlaying && _mallSynthTensionClip != null)
            {
                if (_musicChillSource != null) _musicTensionSource.timeSamples = _musicChillSource.timeSamples;
                _musicTensionSource.Play();
            }
        }

        /// <summary>
        /// Dynamically mixes breezy 90s Mall Muzak with driving Dusk Synthwave bass & percussion
        /// as doors breach, Stage Bosses spawn, or Overtime Masterminds arrive!
        /// </summary>
        public void UpdateMusic(float tension01, bool inLobby, float dt)
        {
            if (_musicChillSource == null || _musicTensionSource == null) return;
            if (!MusicEnabled)
            {
                if (_musicChillSource.isPlaying) _musicChillSource.Pause();
                if (_musicTensionSource.isPlaying) _musicTensionSource.Pause();
                return;
            }

            EnsureMusicPlaying();

            float targetTension = inLobby ? 0f : Mathf.Clamp01(tension01);
            _musicTensionSmooth = Mathf.Lerp(_musicTensionSmooth, targetTension, Mathf.Clamp01(Mathf.Max(0.001f, dt) * 2.4f));

            float chillVol = inLobby ? 0.24f : Mathf.Lerp(0.22f, 0.14f, _musicTensionSmooth);
            float tensionVol = inLobby ? 0f : Mathf.Lerp(0.0f, 0.27f, _musicTensionSmooth);
            float targetPitch = inLobby ? 1.0f : Mathf.Lerp(1.0f, 1.055f, _musicTensionSmooth);

            _musicChillSource.volume = Mathf.Lerp(_musicChillSource.volume, chillVol, Mathf.Clamp01(dt * 4.5f));
            _musicTensionSource.volume = Mathf.Lerp(_musicTensionSource.volume, tensionVol, Mathf.Clamp01(dt * 4.5f));
            _musicChillSource.pitch = targetPitch;
            _musicTensionSource.pitch = targetPitch;
        }

        public void PlayUnlockFanfare()
        {
            if (_unlockFanfareClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_unlockFanfareClip, 0.78f);
        }

        public void PlaySoapSplash()
        {
            if (_soapSplashClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.14f);
            _source.PlayOneShot(_soapSplashClip, 0.62f);
        }

        public void PlayNyxPulse()
        {
            if (_nyxPulseClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.90f, 1.12f);
            _source.PlayOneShot(_nyxPulseClip, 0.50f);
        }

        public void PlayShot(bool heavy = false)
        {
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.12f);
            _source.PlayOneShot(heavy ? _shotgunClip : _shotClip, heavy ? 0.52f : 0.35f);
        }

        public void PlaySplat()
        {
            if (Time.unscaledTime - _lastSplatTime < 0.035f) return;
            _lastSplatTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.85f, 1.25f);
            _source.PlayOneShot(_splatClip, 0.28f);
        }

        public void PlayBigSplat()
        {
            if (Time.unscaledTime - _lastBigSplatTime < 0.06f) return;
            _lastBigSplatTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.80f, 1.14f);
            _source.PlayOneShot(_bigSplatClip, 0.72f);
        }

        public void PlayCoinClink()
        {
            if (Time.unscaledTime - _lastCoinClinkTime < 0.032f) return;
            _lastCoinClinkTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.96f, 1.26f);
            _source.PlayOneShot(_coinClinkClip, 0.34f);
        }

        public void PlayXp()
        {
            if (Time.unscaledTime - _lastXpTime < 0.04f) return;
            _lastXpTime = Time.unscaledTime;
            PlayCoinClink();
        }

        public void PlayClang()
        {
            if (Time.unscaledTime - _lastClangTime < 0.04f) return;
            _lastClangTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.90f, 1.24f);
            _source.PlayOneShot(_clangClip, 0.48f);
        }

        public void PlayShutterBreak()
        {
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.06f);
            _source.PlayOneShot(_shutterBreakClip, 0.78f);
        }

        public void PlayChomp()
        {
            _source.pitch = UnityEngine.Random.Range(0.94f, 1.12f);
            _source.PlayOneShot(_chompClip, 0.65f);
        }

        public void PlayLandThud()
        {
            _source.pitch = UnityEngine.Random.Range(0.86f, 1.02f);
            _source.PlayOneShot(_landThudClip, 0.85f);
        }

        public void PlayJump() => _source.PlayOneShot(_jumpClip, 0.35f);
        public void PlayHurt() => _source.PlayOneShot(_hurtClip, 0.55f);
        public void PlayCrateOpen() => _source.PlayOneShot(_crateClip, 0.60f);
        public void PlayBossSpawn() => _source.PlayOneShot(_bossClip, 0.70f);
        public void PlayExplosion() => _source.PlayOneShot(_explosionClip, 0.55f);

        public void PlaySegwayMount()
        {
            _source.pitch = UnityEngine.Random.Range(0.98f, 1.05f);
            _source.PlayOneShot(_segwayMountClip, 0.58f);
        }

        public void PlaySegwayDismount()
        {
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.04f);
            _source.PlayOneShot(_segwayDismountClip, 0.62f);
        }

        public void PlaySegwayLowBattery()
        {
            if (Time.unscaledTime - _lastSegwayBeepTime < 0.45f) return;
            _lastSegwayBeepTime = Time.unscaledTime;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_segwayLowBatClip, 0.42f);
        }

        public void PlaySegwayDead()
        {
            _source.pitch = 1.0f;
            _source.PlayOneShot(_segwayDeadClip, 0.72f);
            StopSegwayHum();
        }

        public void PlaySegwayRam()
        {
            if (Time.unscaledTime - _lastSegwayRamTime < 0.08f) return;
            _lastSegwayRamTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.88f, 1.16f);
            _source.PlayOneShot(_segwayRamClip, 0.56f);
        }

        public void PlayPropClatter(float intensity = 0.7f)
        {
            if (_propClatterClip == null || _source == null) return;
            if (Time.unscaledTime - _lastPropClatterTime < 0.055f) return;
            _lastPropClatterTime = Time.unscaledTime;
            float vol = Mathf.Clamp(intensity, 0.22f, 1.0f) * 0.54f;
            _source.pitch = UnityEngine.Random.Range(0.84f, 1.28f);
            _source.PlayOneShot(_propClatterClip, vol);
        }

        public void PlayMastermindHorn()
        {
            if (_mastermindHornClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_mastermindHornClip, 0.90f);
        }

        public void PlayDoorSlam()
        {
            if (_doorSlamClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.94f, 1.05f);
            _source.PlayOneShot(_doorSlamClip, 0.82f);
        }

        public void PlayStageBossHorn()
        {
            if (_stageBossHornClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_stageBossHornClip, 0.92f);
        }

        public void PlayStageExitUnlock()
        {
            if (_stageExitUnlockClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_stageExitUnlockClip, 0.72f);
        }

        public void PlayStageAdvance()
        {
            if (_stageAdvanceClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_stageAdvanceClip, 0.72f);
        }

        public void PlayVictoryFanfare()
        {
            if (_victoryFanfareClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_victoryFanfareClip, 0.85f);
        }

        public void PlayBossShockwave()
        {
            if (_bossShockwaveClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.82f, 0.98f);
            _source.PlayOneShot(_bossShockwaveClip, 0.80f);
        }

        public void PlayGlassShatter()
        {
            if (_glassShatterClip == null || _source == null) return;
            if (Time.unscaledTime - _lastGlassShatterTime < 0.045f) return;
            _lastGlassShatterTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.18f);
            _source.PlayOneShot(_glassShatterClip, 0.74f);
        }

        public void PlayKillCombo(bool isCrit = false, bool isBoss = false)
        {
            if (_killComboClip == null || _source == null) return;
            float now = Time.unscaledTime;
            if (now - _lastKillComboTime > 1.45f)
            {
                _killComboStep = 0;
            }
            else if (now - _lastKillComboTime >= 0.045f)
            {
                _killComboStep = Mathf.Min(KillComboPentatonicPitches.Length - 1, _killComboStep + 1);
            }
            else
            {
                return;
            }
            _lastKillComboTime = now;

            float basePitch = KillComboPentatonicPitches[_killComboStep];
            if (isCrit) basePitch *= 1.12f;
            if (isBoss) basePitch *= 0.85f;
            _source.pitch = Mathf.Clamp(basePitch, 0.75f, 2.65f);
            float vol = isBoss ? 0.52f : (isCrit ? 0.36f : 0.24f);
            _source.PlayOneShot(_killComboClip, vol);
        }

        public void UpdateSegwayHum(bool mounted, float speedRatio, float dt)
        {
            if (_segwayHumSource == null) return;
            if (!mounted)
            {
                _segwayHumSource.volume = Mathf.MoveTowards(_segwayHumSource.volume, 0f, dt * 3.5f);
                if (_segwayHumSource.volume <= 0.002f && _segwayHumSource.isPlaying)
                    _segwayHumSource.Stop();
                return;
            }

            if (!_segwayHumSource.isPlaying)
                _segwayHumSource.Play();

            float clamped = Mathf.Clamp01(speedRatio);
            float targetVol = clamped > 0.05f ? Mathf.Lerp(0.06f, 0.22f, clamped) : 0.025f;
            float targetPitch = Mathf.Lerp(0.78f, 1.68f, clamped);
            _segwayHumSource.volume = Mathf.Lerp(_segwayHumSource.volume, targetVol, Mathf.Clamp01(dt * 10f));
            _segwayHumSource.pitch = Mathf.Lerp(_segwayHumSource.pitch, targetPitch, Mathf.Clamp01(dt * 8f));
        }

        public void StopSegwayHum()
        {
            if (_segwayHumSource == null) return;
            _segwayHumSource.volume = 0f;
            if (_segwayHumSource.isPlaying) _segwayHumSource.Stop();
        }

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

        private AudioClip MakeMetallicClang(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                p1 += 2f * Mathf.PI * Mathf.Lerp(1520f, 1380f, t) / sr;
                p2 += 2f * Mathf.PI * 2380f / sr;
                p3 += 2f * Mathf.PI * 3810f / sr;
                float env = Mathf.Pow(1f - t, 3.0f);
                float click = t < 0.08f ? (Random.value * 2f - 1f) * (1f - t / 0.08f) * 0.65f : 0f;
                float ring = Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.35f + Mathf.Sin(p3) * 0.25f;
                data[i] = Mathf.Clamp((ring + click) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("clang", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeShutterCrash(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pBass = 0f, pMid = 0f, pHigh = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                pBass += 2f * Mathf.PI * Mathf.Lerp(175f, 46f, t) / sr;
                pMid += 2f * Mathf.PI * Mathf.Lerp(820f, 440f, t) / sr;
                pHigh += 2f * Mathf.PI * Mathf.Lerp(1920f, 1180f, t) / sr;
                float rattle = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(t * 28f * Mathf.PI));
                float env = Mathf.Pow(1f - t, 1.55f) * rattle;
                float noise = (Random.value * 2f - 1f) * 0.55f;
                float metal = Mathf.Sin(pBass) * 0.55f + Mathf.Sin(pMid) * 0.32f + Mathf.Sin(pHigh) * 0.24f;
                data[i] = Mathf.Clamp((metal + noise) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("shutter_crash", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeChomp(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pPop = 0f;
            float pChime = 0f;
            float prevNoise = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;

                // Two crisp crunchy bites: bite 1 (0.00..0.44), bite 2 (0.48..0.96)
                float bite1 = t < 0.44f ? Mathf.Sin((t / 0.44f) * Mathf.PI) * Mathf.Pow(1f - t / 0.44f, 0.7f) : 0f;
                float bite2 = (t >= 0.48f && t < 0.96f)
                    ? Mathf.Sin(((t - 0.48f) / 0.48f) * Mathf.PI) * Mathf.Pow(1f - (t - 0.48f) / 0.48f, 0.75f)
                    : 0f;
                float crunchEnv = bite1 + bite2 * 1.05f;

                // High-passed crunchy noise burst (sounds like crispy pretzel/burger bite)
                float raw = UnityEngine.Random.value * 2f - 1f;
                float crisp = raw - prevNoise * 0.65f;
                prevNoise = raw;

                // Playful mouth pop + happy heal-blip chirp on the second chomp
                float popFreq = t < 0.46f ? Mathf.Lerp(320f, 130f, t / 0.46f) : Mathf.Lerp(260f, 540f, (t - 0.46f) / 0.54f);
                pPop += 2f * Mathf.PI * popFreq / sr;

                float chimeEnv = t > 0.52f ? Mathf.Sin(((t - 0.52f) / 0.48f) * Mathf.PI) * 0.35f : 0f;
                pChime += 2f * Mathf.PI * Mathf.Lerp(587.33f, 880f, Mathf.Clamp01((t - 0.52f) / 0.48f)) / sr;

                float sig = (crisp * 0.62f + Mathf.Sin(pPop) * 0.42f) * crunchEnv + Mathf.Sin(pChime) * chimeEnv;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("chomp", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeLandThud(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pSub = 0f;
            float pCrunch = 0f;
            float lpNoise = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float attack = Mathf.Clamp01(t / 0.012f);

                // Heavy sub-bass floor impact drop (118Hz -> 30Hz)
                float subFreq = Mathf.Lerp(118f, 30f, Mathf.Pow(t, 0.55f));
                pSub += 2f * Mathf.PI * subFreq / sr;
                float subEnv = Mathf.Pow(1f - t, 2.0f) * attack;
                float sub = Mathf.Sin(pSub) * 0.72f + Mathf.Sin(pSub * 2f) * 0.18f;

                // Muffled low-pass body impact noise
                float raw = UnityEngine.Random.value * 2f - 1f;
                lpNoise += 0.14f * (raw - lpNoise);
                float noiseEnv = Mathf.Pow(1f - t, 2.6f) * attack;

                // Brief bone-jarring boot-slam crunch on touchdown (first 22% of clip)
                float crunchEnv = t < 0.22f ? Mathf.Pow(1f - t / 0.22f, 1.4f) * attack : 0f;
                float crunchFreq = Mathf.Lerp(220f, 72f, Mathf.Clamp01(t / 0.22f));
                pCrunch += 2f * Mathf.PI * crunchFreq / sr;
                float crunch = (Mathf.Sign(Mathf.Sin(pCrunch)) * 0.35f + lpNoise * 0.65f) * crunchEnv;

                float sig = sub * subEnv + lpNoise * 0.65f * noiseEnv + crunch * 0.55f;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("land_thud", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeBigSplat(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pThud = 0f;
            float pSquish = 0f;
            float pCrunch = 0f;
            float lpNoise = 0f;
            float prevRaw = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float attack = Mathf.Clamp01(t / 0.008f);

                // Heavy cartoon pancake belly-flop impact drop (168Hz -> 36Hz)
                float thudFreq = Mathf.Lerp(168f, 36f, Mathf.Pow(t, 0.45f));
                pThud += 2f * Mathf.PI * thudFreq / sr;
                float thudEnv = Mathf.Pow(1f - t, 1.85f) * attack;
                float thud = Mathf.Sin(pThud) * 0.68f + Mathf.Sin(pThud * 2f) * 0.16f;

                // Wet cartoon squelch / bubbly splat wobble sweeping down with wobble bursts
                float squishMod = Mathf.Sin(t * 36f * Mathf.PI) * 95f * (1f - t);
                float squishFreq = Mathf.Max(65f, Mathf.Lerp(460f, 92f, Mathf.Pow(t, 0.7f)) + squishMod);
                pSquish += 2f * Mathf.PI * squishFreq / sr;
                float squishEnv = Mathf.Pow(1f - t, 1.35f) * attack * (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(t * 18f * Mathf.PI)));
                float squish = (Mathf.Sin(pSquish) * 0.52f + Mathf.Sign(Mathf.Sin(pSquish)) * 0.18f) * squishEnv;

                // Crispy pancake slap + bone-crunch burst on touchdown
                float raw = UnityEngine.Random.value * 2f - 1f;
                lpNoise += 0.22f * (raw - lpNoise);
                float crispNoise = raw - prevRaw * 0.62f;
                prevRaw = raw;

                float slapEnv = t < 0.24f ? Mathf.Pow(1f - t / 0.24f, 1.35f) * attack : 0f;
                float crunchFreq = Mathf.Lerp(280f, 82f, Mathf.Clamp01(t / 0.24f));
                pCrunch += 2f * Mathf.PI * crunchFreq / sr;
                float slap = (crispNoise * 0.58f + Mathf.Sign(Mathf.Sin(pCrunch)) * 0.28f) * slapEnv;

                // Wet splatter tail noise
                float wetEnv = Mathf.Pow(1f - t, 2.2f) * attack;
                float wet = lpNoise * 0.42f * wetEnv;

                float sig = thud * thudEnv + squish * 0.56f + slap * 0.62f + wet;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("big_splat", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSegwayMountDing(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f1 = t < 0.38f ? 880f : 1318.5f;
                float f2 = f1 * 2.0f;
                p1 += 2f * Mathf.PI * f1 / sr;
                p2 += 2f * Mathf.PI * f2 / sr;
                float segT = t < 0.38f ? (t / 0.38f) : ((t - 0.38f) / 0.62f);
                float env = Mathf.Clamp01(segT / 0.04f) * Mathf.Pow(1f - segT, 1.55f);
                float bell = Mathf.Sin(p1) * 0.72f + Mathf.Sin(p2) * 0.28f;
                data[i] = Mathf.Clamp(bell * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("segway_mount", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSegwayDismountClunk(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pClick = 0f, pClunk = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                // First "ka-" metallic latch click (0.00..0.32)
                float clickEnv = t < 0.30f ? Mathf.Pow(1f - t / 0.30f, 2.4f) : 0f;
                pClick += 2f * Mathf.PI * Mathf.Lerp(920f, 480f, Mathf.Clamp01(t / 0.30f)) / sr;
                float click = (Mathf.Sin(pClick) * 0.55f + (UnityEngine.Random.value * 2f - 1f) * 0.35f) * clickEnv;

                // Second "-clunk" hollow mechanical kickstand thump (0.32..1.00)
                float clunkEnv = t >= 0.32f ? Mathf.Pow(1f - (t - 0.32f) / 0.68f, 2.0f) : 0f;
                float clunkT = Mathf.Clamp01((t - 0.32f) / 0.68f);
                pClunk += 2f * Mathf.PI * Mathf.Lerp(210f, 68f, clunkT) / sr;
                float clunk = (Mathf.Sin(pClunk) * 0.76f + Mathf.Sin(pClunk * 2.1f) * 0.24f) * clunkEnv;

                data[i] = Mathf.Clamp((click * 0.75f + clunk) * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("segway_dismount", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSegwayLowBatteryBeep(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                bool beep1 = t < 0.38f;
                bool beep2 = t >= 0.52f && t < 0.90f;
                float env = 0f;
                if (beep1) env = Mathf.Sin((t / 0.38f) * Mathf.PI);
                else if (beep2) env = Mathf.Sin(((t - 0.52f) / 0.38f) * Mathf.PI);
                float freq = beep2 ? 1120f : 1280f;
                phase += 2f * Mathf.PI * freq / sr;
                float tone = Mathf.Sin(phase) * 0.68f + Mathf.Sign(Mathf.Sin(phase)) * 0.22f;
                data[i] = Mathf.Clamp(tone * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("segway_low_bat", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSegwayDeadWahWah(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq;
                float segEnv;
                if (t < 0.30f)
                {
                    float u = t / 0.30f;
                    freq = Mathf.Lerp(415f, 380f, u);
                    segEnv = Mathf.Sin(u * Mathf.PI) * 0.95f;
                }
                else if (t < 0.60f)
                {
                    float u = (t - 0.30f) / 0.30f;
                    freq = Mathf.Lerp(360f, 320f, u);
                    segEnv = Mathf.Sin(u * Mathf.PI) * 0.95f;
                }
                else
                {
                    float u = (t - 0.60f) / 0.40f;
                    float vib = Mathf.Sin(u * 18f * Mathf.PI) * 14f * (1f - u * 0.5f);
                    freq = Mathf.Lerp(290f, 145f, u) + vib;
                    segEnv = Mathf.Pow(1f - u, 1.15f);
                }
                phase += 2f * Mathf.PI * freq / sr;
                float brass = Mathf.Sin(phase) * 0.62f + Mathf.Sin(phase * 2f) * 0.26f + Mathf.Sign(Mathf.Sin(phase)) * 0.14f;
                data[i] = Mathf.Clamp(brass * segEnv * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("segway_dead", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSegwayRamBonk(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(210f, 72f, Mathf.Pow(t, 0.6f));
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Pow(1f - t, 1.9f);
                float thud = Mathf.Sin(phase) * 0.72f + (UnityEngine.Random.value * 2f - 1f) * 0.25f;
                data[i] = Mathf.Clamp(thud * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("segway_ram", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSegwayHumLoop(float dur, float amp)
        {
            int sr = 22050;
            // Exact integer number of cycles for seamless zero-click looping
            float baseFreq = 110f;
            int cycles = Mathf.Max(8, Mathf.RoundToInt(baseFreq * dur));
            int n = Mathf.RoundToInt((cycles / baseFreq) * sr);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float frac = i / (float)n;
                float p1 = 2f * Mathf.PI * cycles * frac;
                float p2 = 2f * Mathf.PI * (cycles * 2) * frac;
                float p3 = 2f * Mathf.PI * (cycles * 3) * frac;
                float pWhir = 2f * Mathf.PI * (cycles * 5) * frac;
                float sig = Mathf.Sin(p1) * 0.45f + Mathf.Sin(p2) * 0.28f + Mathf.Sin(p3) * 0.14f + Mathf.Sin(pWhir) * 0.08f;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("segway_hum", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeCoinClink(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                // Crisp two-stage arcade gold coin ding-clink: B6 (1975Hz) -> E7 (2637Hz) with metallic overtone shimmer
                bool stage2 = t >= 0.24f;
                float baseFreq = stage2 ? 2637.0f : 1975.5f;
                p1 += 2f * Mathf.PI * baseFreq / sr;
                p2 += 2f * Mathf.PI * (baseFreq * 1.503f) / sr;
                p3 += 2f * Mathf.PI * (baseFreq * 2.41f) / sr;

                float segT = stage2 ? ((t - 0.24f) / 0.76f) : (t / 0.24f);
                float env = Mathf.Clamp01(segT / 0.025f) * Mathf.Pow(1f - segT, stage2 ? 1.85f : 1.35f);
                float ping = Mathf.Sin(p1) * 0.62f + Mathf.Sin(p2) * 0.24f + Mathf.Sin(p3) * 0.14f;
                float click = t < 0.018f ? (UnityEngine.Random.value * 2f - 1f) * (1f - t / 0.018f) * 0.35f : 0f;
                data[i] = Mathf.Clamp((ping + click) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("coin_clink", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakePropClatter(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            float prevRaw = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                // Crisp double-clack plastic/hollow-metal cafeteria chair & trash can tumble!
                float hit1 = t < 0.42f ? Mathf.Pow(1f - t / 0.42f, 2.2f) : 0f;
                float hit2 = (t >= 0.44f && t < 0.96f) ? Mathf.Pow(1f - (t - 0.44f) / 0.52f, 2.0f) * 0.72f : 0f;
                float env = hit1 + hit2;

                float fBase = t < 0.42f ? Mathf.Lerp(540f, 240f, t / 0.42f) : Mathf.Lerp(680f, 320f, Mathf.Clamp01((t - 0.44f) / 0.52f));
                p1 += 2f * Mathf.PI * fBase / sr;
                p2 += 2f * Mathf.PI * (fBase * 1.73f) / sr;
                p3 += 2f * Mathf.PI * (fBase * 2.91f) / sr;

                float raw = UnityEngine.Random.value * 2f - 1f;
                float crisp = raw - prevRaw * 0.58f;
                prevRaw = raw;

                float hollow = Mathf.Sin(p1) * 0.48f + Mathf.Sin(p2) * 0.30f + Mathf.Sin(p3) * 0.16f;
                data[i] = Mathf.Clamp((hollow + crisp * 0.42f) * env * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("prop_clatter", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeMastermindHorn(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float attack = Mathf.Clamp01(t / 0.06f);
                float release = t > 0.65f ? Mathf.Pow(1f - (t - 0.65f) / 0.35f, 1.4f) : 1f;
                float env = attack * release;

                // Deep ominous brass + dissonant tritone psychic shimmer (82Hz + 116Hz + eerie high vibrato)
                float fBase = Mathf.Lerp(92f, 74f, Mathf.Pow(t, 0.7f));
                float fTritone = fBase * 1.414f;
                float fShimmer = 520f + Mathf.Sin(t * 24f * Mathf.PI) * 35f;
                p1 += 2f * Mathf.PI * fBase / sr;
                p2 += 2f * Mathf.PI * fTritone / sr;
                p3 += 2f * Mathf.PI * fShimmer / sr;

                float horn = Mathf.Sin(p1) * 0.50f + Mathf.Sign(Mathf.Sin(p1)) * 0.16f
                    + Mathf.Sin(p2) * 0.28f + Mathf.Sin(p3) * 0.12f * (0.4f + 0.6f * t);
                data[i] = Mathf.Clamp(horn * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("mastermind_horn", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeDoorSlam(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pThud = 0f, pClang = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float attack = Mathf.Clamp01(t / 0.008f);
                pThud += 2f * Mathf.PI * Mathf.Lerp(145f, 34f, Mathf.Pow(t, 0.5f)) / sr;
                pClang += 2f * Mathf.PI * Mathf.Lerp(640f, 310f, t) / sr;
                float env = Mathf.Pow(1f - t, 2.2f) * attack;
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.42f * Mathf.Pow(1f - t, 3.0f);
                float sig = Mathf.Sin(pThud) * 0.72f + Mathf.Sin(pClang) * 0.24f + noise;
                data[i] = Mathf.Clamp(sig * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("door_slam", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeStageBossHorn(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float attack = Mathf.Clamp01(t / 0.045f);
                float release = t > 0.72f ? Mathf.Pow(1f - (t - 0.72f) / 0.28f, 1.3f) : 1f;
                float env = attack * release;

                // Two-stage brass mall PA klaxon + deep sub-horn for Stage Boss arrival
                float fBase = t < 0.38f ? Mathf.Lerp(110f, 98f, t / 0.38f) : Mathf.Lerp(130f, 82f, (t - 0.38f) / 0.62f);
                float fFifth = fBase * 1.498f;
                float fKlaxon = 420f + Mathf.Sin(t * 28f * Mathf.PI) * 55f;
                p1 += 2f * Mathf.PI * fBase / sr;
                p2 += 2f * Mathf.PI * fFifth / sr;
                p3 += 2f * Mathf.PI * fKlaxon / sr;

                float sig = Mathf.Sin(p1) * 0.48f + Mathf.Sign(Mathf.Sin(p1)) * 0.16f
                    + Mathf.Sin(p2) * 0.24f + Mathf.Sin(p3) * 0.14f;
                data[i] = Mathf.Clamp(sig * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("stage_boss_horn", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeGlassShatter(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float prevRaw = 0f;
            float p1 = 0f, p2 = 0f, p3 = 0f, p4 = 0f;
            float[] shardStarts = { 0.00f, 0.035f, 0.075f, 0.125f, 0.185f, 0.245f };
            float[] shardFreqs = { 2850f, 4120f, 3490f, 5280f, 4640f, 6120f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;

                // Sharp crystalline high-pass burst at impact
                float raw = UnityEngine.Random.value * 2f - 1f;
                float hp = raw - prevRaw * 0.82f;
                prevRaw = raw;
                float crashEnv = Mathf.Pow(1f - t, 2.35f);
                float initialCrack = t < 0.045f ? (1f - t / 0.045f) * 0.85f : 0f;

                // Resonant glass ringing overtones
                p1 += 2f * Mathf.PI * Mathf.Lerp(3200f, 2650f, t) / sr;
                p2 += 2f * Mathf.PI * 4880f / sr;
                p3 += 2f * Mathf.PI * 6310f / sr;
                p4 += 2f * Mathf.PI * Mathf.Lerp(540f, 190f, Mathf.Min(1f, t * 4f)) / sr;

                float chime = (Mathf.Sin(p1) * 0.28f + Mathf.Sin(p2) * 0.22f + Mathf.Sin(p3) * 0.16f) * Mathf.Pow(1f - t, 1.9f);
                float impactThump = Mathf.Sin(p4) * initialCrack * 0.35f;

                // Cascading shimmering glass shard tinkles
                float tinkle = 0f;
                for (int s = 0; s < shardStarts.Length; s++)
                {
                    float st = t - shardStarts[s];
                    if (st >= 0f && st < 0.14f)
                    {
                        float u = st / 0.14f;
                        float sEnv = Mathf.Pow(1f - u, 2.6f);
                        float ang = 2f * Mathf.PI * shardFreqs[s] * (st * dur);
                        tinkle += (Mathf.Sin(ang) * 0.55f + Mathf.Sin(ang * 1.47f) * 0.45f) * sEnv * 0.16f;
                    }
                }

                float sig = hp * (0.62f * crashEnv + 0.45f * initialCrack) + chime + impactThump + tinkle;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("glass_shatter", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeKillComboPop(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f1 = Mathf.Lerp(523.25f, 659.25f, Mathf.Pow(t, 0.45f));
                p1 += 2f * Mathf.PI * f1 / sr;
                p2 += 2f * Mathf.PI * (f1 * 1.5f) / sr;
                p3 += 2f * Mathf.PI * (f1 * 2.0f) / sr;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Pow(1f - t, 1.9f);
                float chime = Mathf.Sin(p1) * 0.62f + Mathf.Sin(p2) * 0.24f + Mathf.Sin(p3) * 0.14f;
                data[i] = Mathf.Clamp(chime * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("kill_combo_pop", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeSoapSplash(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pBubble = 0f;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp += 0.28f * (raw - lp);
                float splashEnv = Mathf.Clamp01(t / 0.015f) * Mathf.Pow(1f - t, 1.45f);
                float bubbleFreq = 320f + Mathf.Sin(t * 26f * Mathf.PI) * 140f + t * 280f;
                pBubble += 2f * Mathf.PI * bubbleFreq / sr;
                float bubble = Mathf.Sin(pBubble) * 0.42f * Mathf.Pow(1f - t, 1.2f);
                data[i] = Mathf.Clamp((lp * 0.65f + bubble) * splashEnv * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("soap_splash", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeNyxShockPulse(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f1 = Mathf.Lerp(620f, 118f, Mathf.Pow(t, 0.55f));
                float f2 = f1 * 1.498f;
                p1 += 2f * Mathf.PI * f1 / sr;
                p2 += 2f * Mathf.PI * f2 / sr;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Pow(1f - t, 1.7f);
                float sig = Mathf.Sin(p1) * 0.58f + Mathf.Sign(Mathf.Sin(p2)) * 0.22f + Mathf.Sin(p2 * 2f) * 0.16f;
                data[i] = Mathf.Clamp(sig * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("nyx_pulse", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void BuildProceduralMallSoundtrack()
        {
            // Seamless 4-bar 90s Mall Muzak + Dusk Synthwave loop at 104 BPM (~9.23s, lightweight & instant startup!)
            const int sr = 22050;
            const float bpm = 104f;
            const float beatDur = 60f / bpm;
            const int totalBeats = 16; // 4 bars of 4/4
            int totalSamples = Mathf.RoundToInt(totalBeats * beatDur * sr);

            float[] chill = new float[totalSamples];
            float[] tension = new float[totalSamples];

            // 4 warm retro 90s mall-jazz chords: Fmaj7 -> Em7 -> Dm7 -> Cmaj7 (Hz)
            float[][] chords =
            {
                new[] { 174.61f, 220.00f, 261.63f, 329.63f }, // Fmaj7
                new[] { 164.81f, 196.00f, 246.94f, 293.66f }, // Em7
                new[] { 146.83f, 174.61f, 220.00f, 261.63f }, // Dm7
                new[] { 130.81f, 164.81f, 196.00f, 246.94f }  // Cmaj7
            };
            float[] bassRoots = { 87.31f, 82.41f, 73.42f, 65.41f };
            float[] melodyNotes =
            {
                523.25f, 659.25f, 587.33f, 440.00f,
                493.88f, 587.33f, 523.25f, 392.00f,
                440.00f, 523.25f, 493.88f, 349.23f,
                392.00f, 493.88f, 523.25f, 659.25f
            };
            float[] tensionArp =
            {
                174.61f, 261.63f, 349.23f, 261.63f,
                164.81f, 246.94f, 329.63f, 246.94f,
                146.83f, 220.00f, 293.66f, 220.00f,
                130.81f, 196.00f, 261.63f, 329.63f
            };

            uint rng = 0x9E3779B9u;
            float lpNoise = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float tSec = i / (float)sr;
                float beatPos = tSec / beatDur;
                int bar = Mathf.Clamp((int)(beatPos / 4f), 0, 3);
                float barFrac = (beatPos - bar * 4f) / 4f;
                int beatIdx = Mathf.Clamp((int)beatPos, 0, totalBeats - 1);
                float beatFrac = beatPos - beatIdx;

                // 16th-note index inside the loop (0..63)
                float step16F = beatPos * 4f;
                int step16 = (int)step16F;
                float step16Frac = step16F - step16;

                // Deterministic white noise for crisp hi-hats & snares
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                lpNoise += 0.25f * (noise - lpNoise);

                // --- LAYER 1: BREEZY 90s MALL MUZAK (FM Rhodes Chords + Soft Bass + Bell Lead + Soft Hat) ---
                float[] chord = chords[bar];
                float chordEnv = Mathf.Clamp01(barFrac / 0.03f) * (0.45f + 0.55f * Mathf.Pow(1f - barFrac, 0.75f));
                float rhodes = 0f;
                for (int n = 0; n < chord.Length; n++)
                {
                    float f = chord[n];
                    float p = 2f * Mathf.PI * f * tSec;
                    float fm = Mathf.Sin(p * 2f) * 0.45f * Mathf.Pow(1f - barFrac, 1.8f);
                    rhodes += Mathf.Sin(p + fm) * 0.16f;
                }

                // Warm bouncy mall bass on beats 1 & 3 (with gentle octave lift on beat 4)
                float bassF = bassRoots[bar] * ((beatIdx % 4 == 3) ? 1.5f : 1.0f);
                float bassEnv = Mathf.Clamp01(beatFrac / 0.02f) * Mathf.Pow(1f - beatFrac, 1.35f);
                float chillBass = (Mathf.Sin(2f * Mathf.PI * bassF * tSec) * 0.75f + Mathf.Sin(4f * Mathf.PI * bassF * tSec) * 0.25f) * bassEnv * 0.28f;

                // Quirky retro mall bell-synth melody on 8th/quarter beats
                float melF = melodyNotes[beatIdx];
                float melEnv = Mathf.Clamp01(beatFrac / 0.015f) * Mathf.Pow(1f - beatFrac, 2.2f);
                float mel = (Mathf.Sin(2f * Mathf.PI * melF * tSec) * 0.72f + Mathf.Sin(2f * Mathf.PI * melF * 2f * tSec) * 0.20f) * melEnv * 0.15f;

                // Soft brushed elevator hi-hat on 8th notes
                float hat8Frac = (beatPos * 2f) - Mathf.Floor(beatPos * 2f);
                float softHat = (noise - lpNoise) * Mathf.Pow(1f - hat8Frac, 8.0f) * 0.045f;

                chill[i] = Mathf.Clamp((rhodes * chordEnv + chillBass + mel + softHat) * 0.85f, -0.95f, 0.95f);

                // --- LAYER 2: DUSK SYNTHWAVE TENSION (Driving 16th Saw Bass + Kick/Snare + Dark Arp) ---
                float tBassF = bassRoots[bar] * ((step16 % 4 == 2) ? 2.0f : 1.0f);
                float tBassPhase = (tBassF * tSec) % 1f;
                float saw = (tBassPhase * 2f - 1f) * 0.6f + Mathf.Sin(2f * Mathf.PI * tBassF * tSec) * 0.4f;
                float tBassEnv = Mathf.Clamp01(step16Frac / 0.04f) * Mathf.Pow(1f - step16Frac, 1.3f);
                float drivingBass = saw * tBassEnv * 0.34f;

                // Retro LinnDrum Kick on beats 1 & 3 (and syncopated 3.5)
                float kickEnv = 0f;
                if (beatIdx % 2 == 0)
                {
                    kickEnv = Mathf.Pow(1f - beatFrac, 4.5f);
                }
                float kickFreq = Mathf.Lerp(128f, 44f, Mathf.Clamp01(beatFrac * 3.5f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (beatFrac * beatDur)) * kickEnv * 0.42f;

                // Gated 80s/90s Snare on beats 2 & 4
                float snare = 0f;
                if (beatIdx % 2 == 1 && beatFrac < 0.42f)
                {
                    float sEnv = Mathf.Pow(1f - beatFrac / 0.42f, 2.2f);
                    snare = (noise * 0.55f + Mathf.Sin(2f * Mathf.PI * 195f * tSec) * 0.35f) * sEnv * 0.30f;
                }

                // Driving 16th dusk synthwave arpeggio lead
                float arpF = tensionArp[step16 % tensionArp.Length] * 2f;
                float arpPhase = (arpF * tSec) % 1f;
                float arpWave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * arpPhase)) * 0.45f + (arpPhase * 2f - 1f) * 0.35f;
                float arpEnv = Mathf.Clamp01(step16Frac / 0.05f) * Mathf.Pow(1f - step16Frac, 2.0f);
                float arp = arpWave * arpEnv * 0.16f;

                // Crisp 16th synth hi-hat
                float tHat = (noise - lpNoise) * Mathf.Pow(1f - step16Frac, 6.5f) * ((step16 % 2 == 0) ? 0.09f : 0.05f);

                tension[i] = Mathf.Clamp((drivingBass + kick + snare + arp + tHat) * 0.85f, -0.95f, 0.95f);
            }

            // Tiny crossfade at loop endpoints (128 samples) to guarantee zero click on loop wrap!
            const int fadeN = 128;
            for (int i = 0; i < fadeN; i++)
            {
                float w = i / (float)fadeN;
                chill[i] *= w;
                chill[totalSamples - 1 - i] *= w;
                tension[i] *= w;
                tension[totalSamples - 1 - i] *= w;
            }

            _mallMuzakChillClip = AudioClip.Create("mall_muzak_chill", totalSamples, 1, sr, false);
            _mallMuzakChillClip.SetData(chill, 0);

            _mallSynthTensionClip = AudioClip.Create("mall_synth_tension", totalSamples, 1, sr, false);
            _mallSynthTensionClip.SetData(tension, 0);
        }
    }
}
