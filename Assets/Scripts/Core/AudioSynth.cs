using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Core
{
    /// <summary>
    /// Procedural cheeky retro audio synthesizer using Unity AudioClip.Create.
    /// Generates punchy gunshots, splats, XP dings, crate fanfare, boss roars, and
    /// 4-Biome adaptive procedural soundtracks at startup so zero external audio files are needed.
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
        public MallBiomeType ActiveBiomeTrack { get; private set; } = MallBiomeType.ClassicMall;

        public string CurrentBiomeMusicTrackName
        {
            get
            {
                switch (ActiveBiomeTrack)
                {
                    case MallBiomeType.BlackFriday:   return "BLACK_FRIDAY";
                    case MallBiomeType.FloodedMall:   return "FLOODED_MALL";
                    case MallBiomeType.BackroomsWing: return "BACKROOMS_WING";
                    default:                          return "CLASSIC_MALL";
                }
            }
        }

        public const int WeaponAudioProfileCount = 9;
        private readonly AudioClip[] _weaponShotClips = new AudioClip[WeaponAudioProfileCount];
        private readonly float[] _lastWeaponShotTimes = new float[WeaponAudioProfileCount];
        private AudioClip _comboMilestoneClip;

        // Wave K (Spec 036 / T-039): Playable Retro 90s Mall Jukebox (4 procedural synth tracks) + Propane Hiss SFX
        public const int JukeboxTrackCount = 4;
        public static readonly string[] JukeboxTrackNames =
        {
            "90s Mall Muzak",
            "Black Friday Bassline",
            "Flooded Synthwave",
            "Backrooms Industrial"
        };
        public int JukeboxTrackOverrideIndex { get; private set; } = -1;
        public int ActiveJukeboxTrackIndex => JukeboxTrackOverrideIndex >= 0
            ? JukeboxTrackOverrideIndex
            : Mathf.Clamp((int)ActiveBiomeTrack, 0, JukeboxTrackCount - 1);
        public string ActiveJukeboxTrackName => GetJukeboxTrackName(ActiveJukeboxTrackIndex);

        public static string GetJukeboxTrackName(int trackIndex)
        {
            int idx = ((trackIndex % JukeboxTrackCount) + JukeboxTrackCount) % JukeboxTrackCount;
            return JukeboxTrackNames[idx];
        }

        private AudioClip _propaneHissClip;
        private AudioClip _jukeboxScratchClip;
        private float _lastPropaneHissTime;
        private float _lastJukeboxScratchTime;

        private AudioClip _glassShatterClip;
        private AudioClip _killComboClip;
        private AudioClip _unlockFanfareClip;
        private AudioClip _soapSplashClip;
        private AudioClip _nyxPulseClip;
        private AudioClip _vendingSparkClip;
        private AudioClip _reviveDefibClip;
        private AudioClip _paChimeClip;
        private AudioClip _paChimeEndClip;
        private AudioClip _cashRegisterClip;
        private AudioClip _shieldClinkClip;
        private AudioClip _shieldShatterClip;
        private AudioClip _cartSqueakClip;
        private AudioClip _mallMuzakChillClip;
        private AudioClip _mallSynthTensionClip;
        private readonly AudioClip[] _biomeChillClips = new AudioClip[4];
        private readonly AudioClip[] _biomeTensionClips = new AudioClip[4];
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
        private float _lastVendingSparkTime;
        private float _lastKillComboTime;
        private float _lastShieldClinkTime;
        private float _lastCartSqueakTime;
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
            _vendingSparkClip = MakeVendingSpark(0.22f, 0.66f);
            _reviveDefibClip = MakeReviveDefib(0.46f, 0.86f);
            _paChimeClip = MakePaChime(descending: false, amp: 0.72f);
            _paChimeEndClip = MakePaChime(descending: true, amp: 0.62f);
            _cashRegisterClip = MakeCashRegister(0.44f, 0.80f);
            _shieldClinkClip = MakeShieldClink(0.13f, 0.62f);
            _shieldShatterClip = MakeShieldShatter(0.42f, 0.90f);
            _cartSqueakClip = MakeCartSqueak(0.42f, 0.68f);

            // Wave J (Spec 035 / T-038): 9 distinct procedural weapon audio signatures + ascending combo milestone arpeggio
            _weaponShotClips[(int)WeaponId.Shotgun]         = MakeShotgunBoomChug(0.21f, 0.78f);
            _weaponShotClips[(int)WeaponId.Pistol]          = MakePistolSnap(0.10f, 0.56f);
            _weaponShotClips[(int)WeaponId.BrassKnuckles]   = MakeKnucklesPunch(0.14f, 0.70f);
            _weaponShotClips[(int)WeaponId.Sniper]          = MakeSniperBoltCrack(0.26f, 0.86f);
            _weaponShotClips[(int)WeaponId.AR]              = MakeArTacticalThump(0.11f, 0.54f);
            _weaponShotClips[(int)WeaponId.SMG]             = MakeSmgZipChatter(0.068f, 0.44f);
            _weaponShotClips[(int)WeaponId.GrenadeLauncher] = MakeGrenadeThoomp(0.24f, 0.78f);
            _weaponShotClips[(int)WeaponId.FlameThrower]    = MakeFlameWhoosh(0.18f, 0.48f);
            _weaponShotClips[(int)WeaponId.ChastityBelt]    = MakeChastityBeltZing(0.19f, 0.56f);
            _comboMilestoneClip = MakeComboMilestoneArpeggio(0.36f, 0.72f);

            // Wave K (Spec 036 / T-039): Pressurized propane hiss & playful retro jukebox record-scratch
            _propaneHissClip = MakePropaneHiss(0.36f, 0.72f);
            _jukeboxScratchClip = MakeJukeboxScratch(0.19f, 0.64f);

            _segwayHumSource = gameObject.AddComponent<AudioSource>();
            _segwayHumSource.spatialBlend = 0f;
            _segwayHumSource.loop = true;
            _segwayHumSource.playOnAwake = false;
            _segwayHumSource.clip = _segwayHumClip;
            _segwayHumSource.volume = 0f;
            _segwayHumSource.pitch = 0.85f;

            // Procedural 4-Biome Adaptive Soundtrack (ClassicMall, BlackFriday, FloodedMall, BackroomsWing — zero external audio files!)
            BuildProceduralMallSoundtrack();
            _musicChillSource = gameObject.AddComponent<AudioSource>();
            _musicChillSource.spatialBlend = 0f;
            _musicChillSource.loop = true;
            _musicChillSource.playOnAwake = false;
            _musicChillSource.clip = _biomeChillClips[0] ?? _mallMuzakChillClip;
            _musicChillSource.volume = 0f;

            _musicTensionSource = gameObject.AddComponent<AudioSource>();
            _musicTensionSource.spatialBlend = 0f;
            _musicTensionSource.loop = true;
            _musicTensionSource.playOnAwake = false;
            _musicTensionSource.clip = _biomeTensionClips[0] ?? _mallSynthTensionClip;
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

        public int CycleJukeboxTrack(bool playRecordScratch = false)
        {
            int nextIdx = (ActiveJukeboxTrackIndex + 1) % JukeboxTrackCount;
            JukeboxTrackOverrideIndex = nextIdx;
            ApplyActiveTrackImmediate((MallBiomeType)nextIdx);
            if (playRecordScratch)
            {
                PlayJukeboxScratch();
            }
            return nextIdx;
        }

        public void ClearJukeboxOverride()
        {
            JukeboxTrackOverrideIndex = -1;
        }

        private void ApplyActiveTrackImmediate(MallBiomeType desiredBiome)
        {
            int idx = Mathf.Clamp((int)desiredBiome, 0, JukeboxTrackCount - 1);
            ActiveBiomeTrack = desiredBiome;
            if (_musicChillSource == null || _musicTensionSource == null) return;
            AudioClip nextChill = _biomeChillClips[idx] ?? _mallMuzakChillClip;
            AudioClip nextTension = _biomeTensionClips[idx] ?? _mallSynthTensionClip;
            _musicChillSource.Stop();
            _musicTensionSource.Stop();
            _musicChillSource.clip = nextChill;
            _musicTensionSource.clip = nextTension;
            _musicChillSource.timeSamples = 0;
            _musicTensionSource.timeSamples = 0;
            if (MusicEnabled)
            {
                if (_musicChillSource.clip != null) _musicChillSource.Play();
                if (_musicTensionSource.clip != null) _musicTensionSource.Play();
            }
        }

        private void EnsureMusicPlaying()
        {
            if (!MusicEnabled) return;
            if (_musicChillSource != null && !_musicChillSource.isPlaying && _musicChillSource.clip != null)
            {
                _musicChillSource.Play();
            }
            if (_musicTensionSource != null && !_musicTensionSource.isPlaying && _musicTensionSource.clip != null)
            {
                if (_musicChillSource != null && _musicChillSource.clip != null && _musicTensionSource.clip.samples == _musicChillSource.clip.samples)
                {
                    _musicTensionSource.timeSamples = _musicChillSource.timeSamples;
                }
                _musicTensionSource.Play();
            }
        }

        /// <summary>
        /// Backward-compatible overload mixing the currently active biome's chill & tension layers.
        /// </summary>
        public void UpdateMusic(float tension01, bool inLobby, float dt)
        {
            UpdateMusic(tension01, inLobby, dt, inLobby ? MallBiomeType.ClassicMall : ActiveBiomeTrack);
        }

        /// <summary>
        /// Dynamically switches and mixes all 4 procedural Mall Biome soundtracks:
        /// ClassicMall (90s electric-piano & synth-brass -> synth-rock tension),
        /// BlackFriday (twinkling minor holiday celesta over dark synthwave),
        /// FloodedMall (atmospheric detuned pad + echoing water-drop plucks),
        /// BackroomsWing (60Hz fluorescent hum + pulsing industrial arpeggio).
        /// Honors live Retro 90s Mall Jukebox track override during active runs!
        /// </summary>
        public void UpdateMusic(float tension01, bool inLobby, float dt, MallBiomeType biome)
        {
            if (_musicChillSource == null || _musicTensionSource == null) return;

            MallBiomeType desiredBiome = inLobby
                ? MallBiomeType.ClassicMall
                : (JukeboxTrackOverrideIndex >= 0 ? (MallBiomeType)Mathf.Clamp(JukeboxTrackOverrideIndex, 0, 3) : biome);
            int idx = Mathf.Clamp((int)desiredBiome, 0, 3);
            if (desiredBiome != ActiveBiomeTrack ||
                (_biomeChillClips[idx] != null && _musicChillSource.clip != _biomeChillClips[idx]))
            {
                ApplyActiveTrackImmediate(desiredBiome);
            }

            if (!MusicEnabled)
            {
                if (_musicChillSource.isPlaying) _musicChillSource.Pause();
                if (_musicTensionSource.isPlaying) _musicTensionSource.Pause();
                return;
            }

            EnsureMusicPlaying();

            float targetTension = inLobby ? 0f : Mathf.Clamp01(tension01);
            _musicTensionSmooth = Mathf.Lerp(_musicTensionSmooth, targetTension, Mathf.Clamp01(Mathf.Max(0.001f, dt) * 2.4f));

            float chillVol = inLobby ? 0.24f : Mathf.Lerp(0.23f, 0.14f, _musicTensionSmooth);
            float tensionVol = inLobby ? 0f : Mathf.Lerp(0.0f, 0.28f, _musicTensionSmooth);
            float targetPitch = inLobby ? 1.0f : Mathf.Lerp(1.0f, 1.055f, _musicTensionSmooth);

            _musicChillSource.volume = Mathf.Lerp(_musicChillSource.volume, chillVol, Mathf.Clamp01(dt * 4.5f));
            _musicTensionSource.volume = Mathf.Lerp(_musicTensionSource.volume, tensionVol, Mathf.Clamp01(dt * 4.5f));
            _musicChillSource.pitch = targetPitch;
            _musicTensionSource.pitch = targetPitch;
        }

        public void PlayVendingSpark()
        {
            if (_vendingSparkClip == null || _source == null) return;
            if (Time.unscaledTime - _lastVendingSparkTime < 0.06f) return;
            _lastVendingSparkTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.18f);
            _source.PlayOneShot(_vendingSparkClip, 0.64f);
        }

        public void PlayReviveDefib()
        {
            if (_reviveDefibClip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(_reviveDefibClip, 0.84f);
        }

        public void PlayPaChime(bool descending = false)
        {
            AudioClip clip = descending ? _paChimeEndClip : _paChimeClip;
            if (clip == null || _source == null) return;
            _source.pitch = 1.0f;
            _source.PlayOneShot(clip, descending ? 0.62f : 0.78f);
        }

        public void PlayCashRegister()
        {
            if (_cashRegisterClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.97f, 1.04f);
            _source.PlayOneShot(_cashRegisterClip, 0.82f);
        }

        public void PlayShieldClink()
        {
            if (_shieldClinkClip == null || _source == null) return;
            if (Time.unscaledTime - _lastShieldClinkTime < 0.045f) return;
            _lastShieldClinkTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.24f);
            _source.PlayOneShot(_shieldClinkClip, 0.56f);
        }

        public void PlayShieldShatter()
        {
            if (_shieldShatterClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.94f, 1.08f);
            _source.PlayOneShot(_shieldShatterClip, 0.88f);
        }

        public void PlayCartSqueak()
        {
            if (_cartSqueakClip == null || _source == null) return;
            if (Time.unscaledTime - _lastCartSqueakTime < 0.12f) return;
            _lastCartSqueakTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.94f, 1.10f);
            _source.PlayOneShot(_cartSqueakClip, 0.66f);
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
            if (_source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.92f, 1.12f);
            _source.PlayOneShot(heavy ? _shotgunClip : _shotClip, heavy ? 0.52f : 0.35f);
        }

        public static string GetWeaponAudioProfileName(WeaponId weaponId)
        {
            switch (weaponId)
            {
                case WeaponId.Shotgun:         return "shotgun_boom_chug";
                case WeaponId.Pistol:          return "pistol_crisp_snap";
                case WeaponId.BrassKnuckles:   return "knuckles_leather_thud";
                case WeaponId.Sniper:          return "sniper_bolt_crack";
                case WeaponId.AR:              return "ar_tactical_thump";
                case WeaponId.SMG:             return "smg_zippy_chatter";
                case WeaponId.GrenadeLauncher: return "grenade_hollow_thoomp";
                case WeaponId.FlameThrower:    return "flame_gas_whoosh";
                case WeaponId.ChastityBelt:    return "chastity_spring_zing";
                default:                       return "generic_shot";
            }
        }

        /// <summary>
        /// Wave J (Spec 035 / T-038): Plays the distinct synthesized weapon audio profile for all 9 base weapons.
        /// </summary>
        public void PlayWeaponShot(WeaponId weaponId, bool isHackJob = false)
        {
            if (_source == null) return;
            int idx = (int)weaponId;
            if (idx < 0 || idx >= WeaponAudioProfileCount)
            {
                PlayShot(isHackJob);
                return;
            }

            float minGap = weaponId == WeaponId.SMG ? 0.032f
                : (weaponId == WeaponId.FlameThrower ? 0.085f
                : (weaponId == WeaponId.AR ? 0.040f : 0.024f));
            float now = Time.unscaledTime;
            if (now - _lastWeaponShotTimes[idx] < minGap) return;
            _lastWeaponShotTimes[idx] = now;

            AudioClip clip = _weaponShotClips[idx];
            if (clip == null)
            {
                PlayShot(isHackJob);
                return;
            }

            float pitchMin = 0.94f;
            float pitchMax = 1.08f;
            float vol = 0.48f;
            switch (weaponId)
            {
                case WeaponId.Shotgun:         pitchMin = 0.90f; pitchMax = 1.04f; vol = 0.62f; break;
                case WeaponId.Pistol:          pitchMin = 0.96f; pitchMax = 1.12f; vol = 0.44f; break;
                case WeaponId.BrassKnuckles:   pitchMin = 0.88f; pitchMax = 1.14f; vol = 0.56f; break;
                case WeaponId.Sniper:          pitchMin = 0.94f; pitchMax = 1.04f; vol = 0.68f; break;
                case WeaponId.AR:              pitchMin = 0.95f; pitchMax = 1.10f; vol = 0.44f; break;
                case WeaponId.SMG:             pitchMin = 1.00f; pitchMax = 1.18f; vol = 0.34f; break;
                case WeaponId.GrenadeLauncher: pitchMin = 0.92f; pitchMax = 1.05f; vol = 0.64f; break;
                case WeaponId.FlameThrower:    pitchMin = 0.90f; pitchMax = 1.12f; vol = 0.36f; break;
                case WeaponId.ChastityBelt:    pitchMin = 0.94f; pitchMax = 1.10f; vol = 0.46f; break;
            }

            float pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            if (isHackJob)
            {
                pitch *= (weaponId == WeaponId.Pistol || weaponId == WeaponId.Shotgun) ? 0.92f : 1.05f;
                vol = Mathf.Min(0.78f, vol * 1.14f);
            }
            _source.pitch = Mathf.Clamp(pitch, 0.72f, 1.35f);
            _source.PlayOneShot(clip, vol);
        }

        /// <summary>
        /// Wave J (Spec 035 / T-038): Ascending comic synth arpeggio when hitting 25/50/100/150/200+ kill-combo milestones.
        /// </summary>
        public void PlayComboMilestone()
        {
            if (_comboMilestoneClip == null || _source == null) return;
            _source.pitch = UnityEngine.Random.Range(0.98f, 1.04f);
            _source.PlayOneShot(_comboMilestoneClip, 0.76f);
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039): Pressurized valve hiss + rising metallic whistle before propane tank detonation.
        /// </summary>
        public void PlayPropaneHiss()
        {
            if (_propaneHissClip == null || _source == null) return;
            if (Time.unscaledTime - _lastPropaneHissTime < 0.05f) return;
            _lastPropaneHissTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.94f, 1.08f);
            _source.PlayOneShot(_propaneHissClip, 0.72f);
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039): Playful retro vinyl record-scratch blip when shooting or cycling the 90s Mall Jukebox.
        /// </summary>
        public void PlayJukeboxScratch()
        {
            if (_jukeboxScratchClip == null || _source == null) return;
            if (Time.unscaledTime - _lastJukeboxScratchTime < 0.08f) return;
            _lastJukeboxScratchTime = Time.unscaledTime;
            _source.pitch = UnityEngine.Random.Range(0.96f, 1.06f);
            _source.PlayOneShot(_jukeboxScratchClip, 0.68f);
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

        /// <summary>
        /// Spec 034: Deep brass synth boss-arrival horn cue (layered sub-octave horn + fifth + PA klaxon).
        /// </summary>
        public void PlayBossHorn()
        {
            if (_stageBossHornClip == null || _source == null) return;
            _source.pitch = 0.96f;
            _source.PlayOneShot(_stageBossHornClip, 0.96f);
        }

        public void PlayStageBossHorn()
        {
            PlayBossHorn();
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
            float pSub = 0f, p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float attack = Mathf.Clamp01(t / 0.055f);
                float release = t > 0.70f ? Mathf.Pow(1f - (t - 0.70f) / 0.30f, 1.35f) : 1f;
                float env = attack * release;

                // Deep cinematic mall-boss brass horn (sub-octave + fundamental saw brass + resonant fifth + PA klaxon)
                float fBase = t < 0.36f ? Mathf.Lerp(104f, 92f, t / 0.36f) : Mathf.Lerp(123.5f, 77.8f, (t - 0.36f) / 0.64f);
                float fSub = fBase * 0.5f;
                float fFifth = fBase * 1.498f;
                float fKlaxon = 390f + Mathf.Sin(t * 24f * Mathf.PI) * 44f;

                pSub += 2f * Mathf.PI * fSub / sr;
                p1 += 2f * Mathf.PI * fBase / sr;
                p2 += 2f * Mathf.PI * fFifth / sr;
                p3 += 2f * Mathf.PI * fKlaxon / sr;

                float brassSaw = (Mathf.Sin(p1) + 0.45f * Mathf.Sin(p1 * 2f) + 0.25f * Mathf.Sin(p1 * 3f)) * 0.42f;
                float subHorn = Mathf.Sin(pSub) * 0.36f + Mathf.Sign(Mathf.Sin(pSub)) * 0.08f;
                float fifthBrass = (Mathf.Sin(p2) * 0.22f + Mathf.Sin(p2 * 2f) * 0.08f);
                float klaxon = Mathf.Sin(p3) * 0.11f;

                float sig = subHorn + brassSaw + fifthBrass + klaxon;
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

        private AudioClip MakeVendingSpark(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pZap = 0f, pClunk = 0f;
            float prevRaw = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                // Crisp electrical crackle spark (0.00..0.55) + metallic can-chute drop clunk (0.38..1.00)
                float raw = UnityEngine.Random.value * 2f - 1f;
                float hp = raw - prevRaw * 0.78f;
                prevRaw = raw;

                float zapEnv = t < 0.52f ? Mathf.Pow(1f - t / 0.52f, 1.8f) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 68f * Mathf.PI))) : 0f;
                pZap += 2f * Mathf.PI * Mathf.Lerp(2650f, 920f, Mathf.Clamp01(t / 0.52f)) / sr;
                float zap = (hp * 0.55f + Mathf.Sign(Mathf.Sin(pZap)) * 0.30f) * zapEnv;

                float clunkEnv = t >= 0.36f ? Mathf.Pow(1f - (t - 0.36f) / 0.64f, 2.2f) : 0f;
                float u = Mathf.Clamp01((t - 0.36f) / 0.64f);
                pClunk += 2f * Mathf.PI * Mathf.Lerp(520f, 190f, u) / sr;
                float clunk = (Mathf.Sin(pClunk) * 0.65f + Mathf.Sin(pClunk * 2.4f) * 0.35f) * clunkEnv;

                data[i] = Mathf.Clamp((zap * 0.75f + clunk * 0.85f) * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("vending_spark", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void ApplyLoopEdgeFade(float[] buf, int fadeSamples = 128)
        {
            int n = Mathf.Min(fadeSamples, buf.Length / 4);
            for (int i = 0; i < n; i++)
            {
                float w = i / (float)n;
                buf[i] *= w;
                buf[buf.Length - 1 - i] *= w;
            }
        }

        private void BuildProceduralMallSoundtrack()
        {
            BuildClassicMallTrack(out _biomeChillClips[0], out _biomeTensionClips[0]);
            BuildBlackFridayTrack(out _biomeChillClips[1], out _biomeTensionClips[1]);
            BuildFloodedMallTrack(out _biomeChillClips[2], out _biomeTensionClips[2]);
            BuildBackroomsTrack(out _biomeChillClips[3], out _biomeTensionClips[3]);

            _mallMuzakChillClip = _biomeChillClips[0];
            _mallSynthTensionClip = _biomeTensionClips[0];
        }

        /// <summary>
        /// Stage 1 — Classic 90s Mall (104 BPM):
        /// Breezy upbeat 90s electric-piano (Rhodes) & soft synth-brass mall groove ->
        /// shifts into punchy arcade synth-rock bass & crisp hi-hats on door breach / boss!
        /// </summary>
        private void BuildClassicMallTrack(out AudioClip chillClip, out AudioClip tensionClip)
        {
            const int sr = 22050;
            const float bpm = 104f;
            const float beatDur = 60f / bpm;
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(totalBeats * beatDur * sr);

            float[] chill = new float[totalSamples];
            float[] tension = new float[totalSamples];

            // Warm retro 90s mall-jazz chords: Fmaj7 -> Em7 -> Dm7 -> Cmaj7
            float[][] chords =
            {
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 164.81f, 196.00f, 246.94f, 293.66f },
                new[] { 146.83f, 174.61f, 220.00f, 261.63f },
                new[] { 130.81f, 164.81f, 196.00f, 246.94f }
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

                float step16F = beatPos * 4f;
                int step16 = (int)step16F;
                float step16Frac = step16F - step16;

                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                lpNoise += 0.25f * (noise - lpNoise);

                // --- CHILL: 90s Electric Piano + Soft Synth-Brass Swell + Warm Mall Bass + Bell Lead ---
                float[] chord = chords[bar];
                float chordEnv = Mathf.Clamp01(barFrac / 0.03f) * (0.45f + 0.55f * Mathf.Pow(1f - barFrac, 0.75f));
                float brassEnv = Mathf.Clamp01(barFrac / 0.22f) * Mathf.Clamp01((1f - barFrac) / 0.14f);
                float rhodes = 0f;
                float brass = 0f;
                for (int n = 0; n < chord.Length; n++)
                {
                    float f = chord[n];
                    float p = 2f * Mathf.PI * f * tSec;
                    float fm = Mathf.Sin(p * 2f) * 0.45f * Mathf.Pow(1f - barFrac, 1.8f);
                    rhodes += Mathf.Sin(p + fm) * 0.15f;
                    // Soft detuned warm synth-brass swell
                    float bSaw = ((f * tSec) % 1f) * 2f - 1f;
                    brass += (Mathf.Sin(p) * 0.55f + bSaw * 0.22f + Mathf.Sin(p * 2f) * 0.15f) * 0.065f;
                }

                float bassF = bassRoots[bar] * ((beatIdx % 4 == 3) ? 1.5f : 1.0f);
                float bassEnv = Mathf.Clamp01(beatFrac / 0.02f) * Mathf.Pow(1f - beatFrac, 1.35f);
                float chillBass = (Mathf.Sin(2f * Mathf.PI * bassF * tSec) * 0.75f + Mathf.Sin(4f * Mathf.PI * bassF * tSec) * 0.25f) * bassEnv * 0.27f;

                float melF = melodyNotes[beatIdx];
                float melEnv = Mathf.Clamp01(beatFrac / 0.015f) * Mathf.Pow(1f - beatFrac, 2.2f);
                float mel = (Mathf.Sin(2f * Mathf.PI * melF * tSec) * 0.72f + Mathf.Sin(2f * Mathf.PI * melF * 2f * tSec) * 0.20f) * melEnv * 0.14f;

                float hat8Frac = (beatPos * 2f) - Mathf.Floor(beatPos * 2f);
                float softHat = (noise - lpNoise) * Mathf.Pow(1f - hat8Frac, 8.0f) * 0.045f;

                chill[i] = Mathf.Clamp((rhodes * chordEnv + brass * brassEnv + chillBass + mel + softHat) * 0.85f, -0.95f, 0.95f);

                // --- TENSION: Punchy Arcade Synth-Rock Driving 16th Bass + Kick/Snare + Arp + Hi-Hats ---
                float tBassF = bassRoots[bar] * ((step16 % 4 == 2) ? 2.0f : 1.0f);
                float tBassPhase = (tBassF * tSec) % 1f;
                float saw = (tBassPhase * 2f - 1f) * 0.62f + Mathf.Sin(2f * Mathf.PI * tBassF * tSec) * 0.38f;
                float tBassEnv = Mathf.Clamp01(step16Frac / 0.04f) * Mathf.Pow(1f - step16Frac, 1.3f);
                float drivingBass = saw * tBassEnv * 0.34f;

                float kickEnv = (beatIdx % 2 == 0) ? Mathf.Pow(1f - beatFrac, 4.5f) : 0f;
                float kickFreq = Mathf.Lerp(128f, 44f, Mathf.Clamp01(beatFrac * 3.5f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (beatFrac * beatDur)) * kickEnv * 0.42f;

                float snare = 0f;
                if (beatIdx % 2 == 1 && beatFrac < 0.42f)
                {
                    float sEnv = Mathf.Pow(1f - beatFrac / 0.42f, 2.2f);
                    snare = (noise * 0.55f + Mathf.Sin(2f * Mathf.PI * 195f * tSec) * 0.35f) * sEnv * 0.30f;
                }

                float arpF = tensionArp[step16 % tensionArp.Length] * 2f;
                float arpPhase = (arpF * tSec) % 1f;
                float arpWave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * arpPhase)) * 0.45f + (arpPhase * 2f - 1f) * 0.35f;
                float arpEnv = Mathf.Clamp01(step16Frac / 0.05f) * Mathf.Pow(1f - step16Frac, 2.0f);
                float arp = arpWave * arpEnv * 0.16f;

                float tHat = (noise - lpNoise) * Mathf.Pow(1f - step16Frac, 6.5f) * ((step16 % 2 == 0) ? 0.09f : 0.05f);

                tension[i] = Mathf.Clamp((drivingBass + kick + snare + arp + tHat) * 0.85f, -0.95f, 0.95f);
            }

            ApplyLoopEdgeFade(chill);
            ApplyLoopEdgeFade(tension);

            chillClip = AudioClip.Create("mall_classic_chill", totalSamples, 1, sr, false);
            chillClip.SetData(chill, 0);
            tensionClip = AudioClip.Create("mall_classic_tension", totalSamples, 1, sr, false);
            tensionClip.SetData(tension, 0);
        }

        /// <summary>
        /// Stage 2 — Black Friday Night Mall (114 BPM):
        /// Playful minor-key twinkling holiday celesta/bell arpeggio over driving dark synthwave bass!
        /// </summary>
        private void BuildBlackFridayTrack(out AudioClip chillClip, out AudioClip tensionClip)
        {
            const int sr = 22050;
            const float bpm = 114f;
            const float beatDur = 60f / bpm;
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(totalBeats * beatDur * sr);

            float[] chill = new float[totalSamples];
            float[] tension = new float[totalSamples];

            // Minor-key holiday progression: Am -> F -> Dm -> E7 (Carol-of-the-Bells x dark synthwave vibe!)
            float[] bassRoots = { 110.00f, 87.31f, 73.42f, 82.41f };
            float[][] celestaArps =
            {
                new[] { 880.00f, 830.61f, 880.00f, 659.25f, 1046.50f, 987.77f, 880.00f, 659.25f }, // Am
                new[] { 698.46f, 880.00f, 1046.50f, 880.00f, 698.46f, 659.25f, 698.46f, 523.25f }, // F
                new[] { 587.33f, 698.46f, 880.00f, 698.46f, 1174.66f, 1046.50f, 880.00f, 698.46f }, // Dm
                new[] { 659.25f, 830.61f, 987.77f, 1318.51f, 987.77f, 830.61f, 783.99f, 659.25f }   // E7
            };
            float[][] padChords =
            {
                new[] { 220.00f, 261.63f, 329.63f },
                new[] { 174.61f, 220.00f, 261.63f },
                new[] { 146.83f, 174.61f, 220.00f },
                new[] { 164.81f, 207.65f, 246.94f }
            };

            uint rng = 0x51A7BEEFu;
            float lpNoise = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float tSec = i / (float)sr;
                float beatPos = tSec / beatDur;
                int bar = Mathf.Clamp((int)(beatPos / 4f), 0, 3);
                float barFrac = (beatPos - bar * 4f) / 4f;
                int beatIdx = Mathf.Clamp((int)beatPos, 0, totalBeats - 1);
                float beatFrac = beatPos - beatIdx;

                float step8F = beatPos * 2f;
                int step8 = (int)step8F;
                float step8Frac = step8F - step8;

                float step16F = beatPos * 4f;
                int step16 = (int)step16F;
                float step16Frac = step16F - step16;

                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                lpNoise += 0.22f * (noise - lpNoise);

                // --- CHILL: Twinkling Holiday Celesta Arpeggio + Dark Night Pad + Sleigh Shimmer ---
                float celF = celestaArps[bar][step8 % 8];
                float celEnv = Mathf.Clamp01(step8Frac / 0.015f) * Mathf.Pow(1f - step8Frac, 2.8f);
                float cel = (Mathf.Sin(2f * Mathf.PI * celF * tSec) * 0.62f
                    + Mathf.Sin(2f * Mathf.PI * (celF * 2.0f) * tSec) * 0.24f
                    + Mathf.Sin(2f * Mathf.PI * (celF * 3.01f) * tSec) * 0.12f) * celEnv * 0.24f;

                float pad = 0f;
                float[] pch = padChords[bar];
                for (int n = 0; n < pch.Length; n++)
                {
                    pad += Mathf.Sin(2f * Mathf.PI * pch[n] * tSec) * 0.11f;
                }
                float padEnv = 0.55f + 0.45f * Mathf.Sin(barFrac * Mathf.PI);

                float darkBassF = bassRoots[bar];
                float bassEnv = Mathf.Clamp01(step8Frac / 0.03f) * Mathf.Pow(1f - step8Frac, 1.5f);
                float darkBass = (((darkBassF * tSec) % 1f) * 2f - 1f) * 0.42f + Mathf.Sin(2f * Mathf.PI * darkBassF * tSec) * 0.58f;
                darkBass *= bassEnv * 0.28f;

                // Subtle icy sleigh-bell jingle on offbeats
                float sleigh = (noise - lpNoise) * Mathf.Pow(1f - step8Frac, 9.0f) * ((step8 % 2 == 1) ? 0.07f : 0.025f);

                chill[i] = Mathf.Clamp((cel + pad * padEnv + darkBass + sleigh) * 0.86f, -0.95f, 0.95f);

                // --- TENSION: Driving Dark Synthwave Saw Bass + Rapid Holiday Bell 16ths + Punchy 4-on-Floor ---
                float tBassF = bassRoots[bar] * ((step16 % 4 == 3) ? 2.0f : 1.0f);
                float tSaw = (((tBassF * tSec) % 1f) * 2f - 1f) * 0.68f + Mathf.Sin(2f * Mathf.PI * tBassF * tSec) * 0.32f;
                float tBass = tSaw * Mathf.Clamp01(step16Frac / 0.03f) * Mathf.Pow(1f - step16Frac, 1.35f) * 0.36f;

                // Twinkling 16th holiday bell-synth overdrive
                float arpF = celestaArps[bar][step16 % 8];
                float arpEnv = Mathf.Clamp01(step16Frac / 0.02f) * Mathf.Pow(1f - step16Frac, 2.5f);
                float bellLead = (Mathf.Sin(2f * Mathf.PI * arpF * tSec) * 0.55f + Mathf.Sin(2f * Mathf.PI * arpF * 2.005f * tSec) * 0.30f) * arpEnv * 0.20f;

                // Driving synthwave kick on every quarter beat!
                float kickEnv = Mathf.Pow(1f - beatFrac, 4.8f);
                float kickFreq = Mathf.Lerp(136f, 42f, Mathf.Clamp01(beatFrac * 3.8f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (beatFrac * beatDur)) * kickEnv * 0.42f;

                float snare = 0f;
                if (beatIdx % 2 == 1 && beatFrac < 0.38f)
                {
                    float sEnv = Mathf.Pow(1f - beatFrac / 0.38f, 2.1f);
                    snare = (noise * 0.60f + Mathf.Sin(2f * Mathf.PI * 210f * tSec) * 0.30f) * sEnv * 0.30f;
                }
                float hat = (noise - lpNoise) * Mathf.Pow(1f - step16Frac, 7.0f) * 0.08f;

                tension[i] = Mathf.Clamp((tBass + bellLead + kick + snare + hat) * 0.85f, -0.95f, 0.95f);
            }

            ApplyLoopEdgeFade(chill);
            ApplyLoopEdgeFade(tension);

            chillClip = AudioClip.Create("mall_blackfriday_chill", totalSamples, 1, sr, false);
            chillClip.SetData(chill, 0);
            tensionClip = AudioClip.Create("mall_blackfriday_tension", totalSamples, 1, sr, false);
            tensionClip.SetData(tension, 0);
        }

        /// <summary>
        /// Stage 3 — Abandoned Flooded Mall (88 BPM):
        /// Atmospheric detuned synth pad with echoing water-drop plucks & deep tense sub-bass pulse!
        /// </summary>
        private void BuildFloodedMallTrack(out AudioClip chillClip, out AudioClip tensionClip)
        {
            const int sr = 22050;
            const float bpm = 88f;
            const float beatDur = 60f / bpm;
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(totalBeats * beatDur * sr);

            float[] chill = new float[totalSamples];
            float[] tension = new float[totalSamples];

            // Haunting Cm9 -> Abmaj7 -> Fm7 -> Gsus4 atmospheric progression
            float[][] padChords =
            {
                new[] { 130.81f, 155.56f, 196.00f, 233.08f }, // Cm7
                new[] { 103.83f, 130.81f, 155.56f, 196.00f }, // Abmaj7
                new[] { 116.54f, 138.59f, 174.61f, 207.65f }, // Fm/Bb mood
                new[] { 98.00f,  130.81f, 146.83f, 196.00f }  // Gsus4
            };
            float[] subRoots = { 65.41f, 51.91f, 58.27f, 49.00f };
            float[] dropFreqs = { 783.99f, 622.25f, 932.33f, 523.25f, 698.46f, 1046.50f, 587.33f, 783.99f };

            uint rng = 0x42F100D3u;
            float lpNoise = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float tSec = i / (float)sr;
                float beatPos = tSec / beatDur;
                int bar = Mathf.Clamp((int)(beatPos / 4f), 0, 3);
                float barFrac = (beatPos - bar * 4f) / 4f;
                int beatIdx = Mathf.Clamp((int)beatPos, 0, totalBeats - 1);
                float beatFrac = beatPos - beatIdx;

                float step8F = beatPos * 2f;
                int step8 = (int)step8F;
                float step8Frac = step8F - step8;

                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                lpNoise += 0.14f * (noise - lpNoise);

                // --- CHILL: Atmospheric Detuned Dual-Osc Pad + Echoing Water-Drop Plucks + Deep Sub ---
                float[] chord = padChords[bar];
                float pad = 0f;
                float slowLfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.25f * tSec);
                for (int n = 0; n < chord.Length; n++)
                {
                    float f = chord[n];
                    // Slight warm detune (+/- 0.7%) for lush flooded-atrium shimmer
                    pad += (Mathf.Sin(2f * Mathf.PI * (f * 0.994f) * tSec) + Mathf.Sin(2f * Mathf.PI * (f * 1.006f) * tSec)) * 0.085f;
                }
                pad *= (0.65f + 0.35f * slowLfo);

                // Echoing water-drop plucks (upward pitch-blip sine droplet + 2 decaying rhythmic echoes)
                float drop = 0f;
                for (int echo = 0; echo < 3; echo++)
                {
                    float echoBeat = beatPos - echo * 0.375f;
                    if (echoBeat < 0f) echoBeat += totalBeats;
                    int eBeatIdx = Mathf.Clamp((int)echoBeat, 0, totalBeats - 1);
                    float eFrac = echoBeat - eBeatIdx;
                    if (eBeatIdx % 2 == 0 && eFrac < 0.28f)
                    {
                        float u = eFrac / 0.28f;
                        float baseDropF = dropFreqs[(eBeatIdx / 2) % dropFreqs.Length];
                        float bendF = baseDropF * Mathf.Lerp(0.76f, 1.18f, Mathf.Pow(u, 0.45f));
                        float env = Mathf.Clamp01(u / 0.04f) * Mathf.Pow(1f - u, 3.2f);
                        float gain = echo == 0 ? 0.22f : (echo == 1 ? 0.11f : 0.055f);
                        drop += Mathf.Sin(2f * Mathf.PI * bendF * (eFrac * beatDur)) * env * gain;
                    }
                }

                float subF = subRoots[bar];
                float subPulse = Mathf.Sin(2f * Mathf.PI * subF * tSec) * (0.20f + 0.14f * Mathf.Sin(barFrac * Mathf.PI));
                float ambientWater = lpNoise * 0.032f;

                chill[i] = Mathf.Clamp((pad + drop + subPulse + ambientWater) * 0.88f, -0.95f, 0.95f);

                // --- TENSION: Deep Tense Sub-Bass Heartbeat Pulse + Dark Sonar Plucks + Filtered Splash Perc ---
                float pulseEnv = Mathf.Clamp01(step8Frac / 0.04f) * Mathf.Pow(1f - step8Frac, 1.55f);
                float deepPulse = (Mathf.Sin(2f * Mathf.PI * subF * tSec) * 0.65f
                    + Mathf.Sin(2f * Mathf.PI * subF * 2f * tSec) * 0.25f
                    + (((subF * tSec) % 1f) * 2f - 1f) * 0.20f) * pulseEnv * 0.44f;

                float kickEnv = (beatIdx % 2 == 0) ? Mathf.Pow(1f - beatFrac, 3.8f) : 0f;
                float kickFreq = Mathf.Lerp(102f, 36f, Mathf.Clamp01(beatFrac * 3.0f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (beatFrac * beatDur)) * kickEnv * 0.40f;

                float splashPerc = 0f;
                if (beatIdx % 2 == 1 && beatFrac < 0.36f)
                {
                    splashPerc = lpNoise * Mathf.Pow(1f - beatFrac / 0.36f, 2.0f) * 0.36f;
                }

                tension[i] = Mathf.Clamp((pad * 0.60f + drop * 1.15f + deepPulse + kick + splashPerc) * 0.86f, -0.95f, 0.95f);
            }

            ApplyLoopEdgeFade(chill);
            ApplyLoopEdgeFade(tension);

            chillClip = AudioClip.Create("mall_flooded_chill", totalSamples, 1, sr, false);
            chillClip.SetData(chill, 0);
            tensionClip = AudioClip.Create("mall_flooded_tension", totalSamples, 1, sr, false);
            tensionClip.SetData(tension, 0);
        }

        /// <summary>
        /// Stage 4 — Employees-Only Backrooms Wing (120 BPM):
        /// Hypnotic 60Hz fluorescent hum undertone + tense pulsing industrial arpeggio!
        /// </summary>
        private void BuildBackroomsTrack(out AudioClip chillClip, out AudioClip tensionClip)
        {
            const int sr = 22050;
            const float bpm = 120f;
            const float beatDur = 60f / bpm; // exact 0.50s -> 16 beats = 8.00s -> exact 480 cycles of 60Hz!
            const int totalBeats = 16;
            int totalSamples = Mathf.RoundToInt(totalBeats * beatDur * sr);

            float[] chill = new float[totalSamples];
            float[] tension = new float[totalSamples];

            // Tense Phrygian industrial arpeggio pattern (E - F - G - Bb - B - G - F - E)
            float[] indArp =
            {
                164.81f, 174.61f, 196.00f, 233.08f,
                246.94f, 196.00f, 174.61f, 164.81f,
                164.81f, 233.08f, 246.94f, 329.63f,
                246.94f, 233.08f, 174.61f, 155.56f
            };
            float[] droneRoots = { 82.41f, 82.41f, 87.31f, 77.78f };

            uint rng = 0xBAC00060u;
            float lpNoise = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float tSec = i / (float)sr;
                float beatPos = tSec / beatDur;
                int bar = Mathf.Clamp((int)(beatPos / 4f), 0, 3);
                int beatIdx = Mathf.Clamp((int)beatPos, 0, totalBeats - 1);
                float beatFrac = beatPos - beatIdx;

                float step16F = beatPos * 4f;
                int step16 = (int)step16F;
                float step16Frac = step16F - step16;

                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                lpNoise += 0.20f * (noise - lpNoise);

                // Hypnotic 60Hz fluorescent ballast hum (60Hz + 120Hz + faint 180Hz flicker shimmer)
                float humFlicker = 0.88f + 0.12f * Mathf.Sin(2f * Mathf.PI * 1.5f * tSec);
                float fluorHum = (Mathf.Sin(2f * Mathf.PI * 60f * tSec) * 0.55f
                    + Mathf.Sin(2f * Mathf.PI * 120f * tSec) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * 180f * tSec) * 0.14f) * humFlicker * 0.22f;

                // --- CHILL: Liminal 60Hz Fluorescent Hum + Eerie Sparse Industrial Drone & Ticks ---
                float rootF = droneRoots[bar];
                float drone = (Mathf.Sin(2f * Mathf.PI * rootF * tSec) * 0.55f
                    + Mathf.Sin(2f * Mathf.PI * (rootF * 1.414f) * tSec) * 0.18f) * 0.20f;

                // Subtle hypnotic muted 8th-note industrial arpeggio pulse
                float quietArpF = indArp[step16 % indArp.Length];
                float quietArpEnv = (step16 % 2 == 0) ? (Mathf.Clamp01(step16Frac / 0.04f) * Mathf.Pow(1f - step16Frac, 2.8f)) : 0f;
                float quietArp = (Mathf.Sin(2f * Mathf.PI * quietArpF * tSec) * 0.65f + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * quietArpF * tSec)) * 0.20f) * quietArpEnv * 0.14f;

                float relayTick = (noise - lpNoise) * Mathf.Pow(1f - beatFrac, 14f) * 0.055f;

                chill[i] = Mathf.Clamp((fluorHum + drone + quietArp + relayTick) * 0.88f, -0.95f, 0.95f);

                // --- TENSION: 60Hz Hum + Tense Pulsing Industrial 16th Arpeggio + Stomp Kick + Metallic Clank ---
                float arpF = indArp[step16 % indArp.Length] * ((bar >= 2 && step16 % 4 == 0) ? 2.0f : 1.0f);
                float arpPhase = (arpF * tSec) % 1f;
                float indWave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * arpPhase)) * 0.48f + (arpPhase * 2f - 1f) * 0.42f;
                float indEnv = Mathf.Clamp01(step16Frac / 0.03f) * Mathf.Pow(1f - step16Frac, 1.85f);
                float indLead = indWave * indEnv * 0.26f;

                float indBass = ((((rootF * tSec) % 1f) * 2f - 1f) * 0.62f + Mathf.Sin(2f * Mathf.PI * rootF * tSec) * 0.38f)
                    * Mathf.Pow(1f - step16Frac, 1.45f) * 0.30f;

                float stompEnv = Mathf.Pow(1f - beatFrac, 4.2f);
                float stompFreq = Mathf.Lerp(118f, 38f, Mathf.Clamp01(beatFrac * 3.6f));
                float stomp = Mathf.Sin(2f * Mathf.PI * stompFreq * (beatFrac * beatDur)) * stompEnv * 0.42f;

                float metalSnare = 0f;
                if (beatIdx % 2 == 1 && beatFrac < 0.32f)
                {
                    float sEnv = Mathf.Pow(1f - beatFrac / 0.32f, 2.4f);
                    metalSnare = (noise * 0.52f + Mathf.Sin(2f * Mathf.PI * 340f * tSec) * 0.25f + Mathf.Sin(2f * Mathf.PI * 710f * tSec) * 0.18f) * sEnv * 0.30f;
                }

                tension[i] = Mathf.Clamp((fluorHum * 0.75f + indLead + indBass + stomp + metalSnare) * 0.86f, -0.95f, 0.95f);
            }

            ApplyLoopEdgeFade(chill);
            ApplyLoopEdgeFade(tension);

            chillClip = AudioClip.Create("mall_backrooms_chill", totalSamples, 1, sr, false);
            chillClip.SetData(chill, 0);
            tensionClip = AudioClip.Create("mall_backrooms_tension", totalSamples, 1, sr, false);
            tensionClip.SetData(tension, 0);
        }

        private AudioClip MakeReviveDefib(float dur, float amp)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pWhine = 0f;
            float pZap = 0f;
            float pChime1 = 0f;
            float pChime2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float sig = 0f;

                // Phase 1 (0.00..0.34): rising electric capacitor whine
                if (t < 0.34f)
                {
                    float u = t / 0.34f;
                    float f = Mathf.Lerp(320f, 1520f, u * u);
                    pWhine += 2f * Mathf.PI * f / sr;
                    float env = Mathf.Clamp01(u / 0.08f) * (0.45f + 0.55f * u);
                    sig += (Mathf.Sin(pWhine) * 0.65f + Mathf.Sign(Mathf.Sin(pWhine * 2f)) * 0.16f) * env * 0.45f;
                }
                else
                {
                    // Phase 2 (0.34..0.58): punchy electric defibrillator discharge thump + crackle
                    float u = (t - 0.34f) / 0.66f;
                    if (u < 0.36f)
                    {
                        float zU = u / 0.36f;
                        float zFreq = Mathf.Lerp(170f, 44f, zU);
                        pZap += 2f * Mathf.PI * zFreq / sr;
                        float zEnv = Mathf.Pow(1f - zU, 1.8f);
                        float crackle = (UnityEngine.Random.value * 2f - 1f) * 0.55f * Mathf.Pow(1f - zU, 2.4f);
                        sig += (Mathf.Sin(pZap) * 0.85f + crackle) * zEnv * 0.92f;
                    }
                    // Phase 3 (0.42..1.00): bright triumphant harmonic revive chime (E5 + B5)
                    if (t >= 0.42f)
                    {
                        float cU = (t - 0.42f) / 0.58f;
                        pChime1 += 2f * Mathf.PI * 659.25f / sr;
                        pChime2 += 2f * Mathf.PI * 987.77f / sr;
                        float cEnv = Mathf.Clamp01(cU / 0.05f) * Mathf.Pow(1f - cU, 1.65f);
                        sig += (Mathf.Sin(pChime1) * 0.55f + Mathf.Sin(pChime2) * 0.45f) * cEnv * 0.58f;
                    }
                }

                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("revive_defib", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Warm nostalgic 90s mall PA intercom 3-note chime (E5 -> C5 -> G5, or descending on expiry)
        /// with subtle ceiling-speaker band-pass warmth and mic open/close click (Spec 031).
        /// </summary>
        private AudioClip MakePaChime(bool descending, float amp)
        {
            const int sr = 22050;
            const float dur = 1.08f;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float[] notes = descending
                ? new[] { 783.99f, 523.25f, 392.00f } // G5 -> C5 -> G4
                : new[] { 659.25f, 523.25f, 783.99f }; // E5 -> C5 -> G5
            float[] starts = { 0.045f, 0.265f, 0.485f };
            float[] decays = { 0.42f, 0.42f, 0.56f };
            float lp = 0f;
            float hpPrev = 0f;

            for (int i = 0; i < n; i++)
            {
                float tSec = i / (float)sr;
                float sig = 0f;

                // Subtle intercom PTT open/close speaker click
                if (tSec < 0.022f)
                {
                    float cEnv = 1f - (tSec / 0.022f);
                    sig += (UnityEngine.Random.value * 2f - 1f) * cEnv * 0.28f;
                }
                else if (tSec > dur - 0.028f)
                {
                    float cEnv = Mathf.Clamp01((dur - tSec) / 0.028f);
                    sig += (UnityEngine.Random.value * 2f - 1f) * cEnv * 0.16f;
                }

                // Soft warm PA room crackle bed
                sig += (UnityEngine.Random.value * 2f - 1f) * 0.016f;

                // Overlapping warm vibraphone/bell intercom chime tones
                for (int k = 0; k < 3; k++)
                {
                    float dtNote = tSec - starts[k];
                    if (dtNote < 0f) continue;
                    float attack = Mathf.Clamp01(dtNote / 0.010f);
                    float env = attack * Mathf.Exp(-dtNote / decays[k]);
                    float f = notes[k];
                    float bell = Mathf.Sin(2f * Mathf.PI * f * dtNote) * 0.68f
                               + Mathf.Sin(2f * Mathf.PI * (f * 2.0f) * dtNote) * 0.22f * Mathf.Exp(-dtNote * 5.0f)
                               + Mathf.Sin(2f * Mathf.PI * (f * 3.0f) * dtNote) * 0.08f * Mathf.Exp(-dtNote * 9.0f);
                    sig += bell * env * 0.62f;
                }

                // Band-pass PA horn warmth (gentle HP + warm LP + subtle soft clip)
                float hp = sig - hpPrev * 0.72f;
                hpPrev = sig;
                lp += 0.34f * (hp - lp);
                float warm = Mathf.Sin(Mathf.Clamp(lp * 1.45f, -1.2f, 1.2f));
                data[i] = Mathf.Clamp(warm * amp, -1f, 1f);
            }

            var clip = AudioClip.Create(descending ? "pa_chime_end" : "pa_chime", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Crisp mechanical register drawer slide + gleaming double bell "ka-ching!" + coin shimmer (Spec 031).
        /// </summary>
        private AudioClip MakeCashRegister(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pBell1 = 0f;
            float pBell2 = 0f;
            float pBell3 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float tSec = i / (float)sr;
                float sig = 0f;

                // Mechanical drawer "ka-" slide clack (0.00..0.11s)
                if (tSec < 0.11f)
                {
                    float u = tSec / 0.11f;
                    float mechEnv = Mathf.Sin(u * Mathf.PI);
                    float rattle = (UnityEngine.Random.value * 2f - 1f) * 0.50f + Mathf.Sin(2f * Mathf.PI * 580f * tSec) * 0.35f;
                    sig += rattle * mechEnv * 0.55f;
                }

                // Bright cash register "-ching!" harmonic bell + coin shimmer (0.08s..end)
                if (tSec >= 0.08f)
                {
                    float dtBell = tSec - 0.08f;
                    float bAttack = Mathf.Clamp01(dtBell / 0.004f);
                    float bEnv = bAttack * Mathf.Exp(-dtBell * 6.8f);
                    pBell1 += 2f * Mathf.PI * 1760f / sr;
                    pBell2 += 2f * Mathf.PI * 2637f / sr;
                    pBell3 += 2f * Mathf.PI * 3520f / sr;
                    float bell = Mathf.Sin(pBell1) * 0.52f + Mathf.Sin(pBell2) * 0.38f + Mathf.Sin(pBell3) * 0.28f;
                    float shimmer = 0.82f + 0.18f * Mathf.Sin(dtBell * 48f * Mathf.PI);
                    sig += bell * bEnv * shimmer * 0.88f;
                }

                // Subtle trailing coin rattle
                if (t > 0.22f && t < 0.72f)
                {
                    float cEnv = Mathf.Sin(((t - 0.22f) / 0.50f) * Mathf.PI);
                    float coin = Mathf.Sin(2f * Mathf.PI * 4420f * tSec) * 0.16f * (UnityEngine.Random.value > 0.5f ? 1f : 0.4f);
                    sig += coin * cEnv * 0.45f;
                }

                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("cash_register", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// High-pitched metallic/polycarbonate ricochet clink for Cart Pusher & Riot Cop frontal hits (Spec 031).
        /// </summary>
        private AudioClip MakeShieldClink(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float p1 = 0f, p2 = 0f, p3 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                p1 += 2f * Mathf.PI * Mathf.Lerp(2680f, 2120f, t) / sr;
                p2 += 2f * Mathf.PI * Mathf.Lerp(4180f, 3620f, t) / sr;
                p3 += 2f * Mathf.PI * 1480f / sr;
                float env = Mathf.Pow(1f - t, 3.4f);
                float snap = t < 0.09f ? (UnityEngine.Random.value * 2f - 1f) * (1f - t / 0.09f) * 0.72f : 0f;
                float ping = Mathf.Sin(p1) * 0.50f + Mathf.Sin(p2) * 0.36f + Mathf.Sin(p3) * 0.22f;
                data[i] = Mathf.Clamp((ping + snap) * env * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("shield_clink", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Dramatic polycarbonate riot-shield shatter crack + cascading acrylic shards (Spec 031).
        /// </summary>
        private AudioClip MakeShieldShatter(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float prevRaw = 0f;
            float pBass = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float tSec = i / (float)sr;

                // Initial thick polycarbonate snap-crack
                float raw = UnityEngine.Random.value * 2f - 1f;
                float crisp = raw - prevRaw * 0.78f;
                prevRaw = raw;
                float crackEnv = t < 0.18f ? Mathf.Pow(1f - t / 0.18f, 1.35f) : 0f;

                pBass += 2f * Mathf.PI * Mathf.Lerp(240f, 62f, Mathf.Clamp01(t * 2.4f)) / sr;
                float thump = Mathf.Sin(pBass) * Mathf.Pow(1f - t, 2.2f) * 0.55f;

                // Cascading shimmering acrylic shards
                float shardBurst = (Mathf.Sin(tSec * 2f * Mathf.PI * 3120f) * 0.32f
                                  + Mathf.Sin(tSec * 2f * Mathf.PI * 4680f) * 0.28f
                                  + Mathf.Sin(tSec * 2f * Mathf.PI * 6140f) * 0.22f)
                                  * (0.5f + 0.5f * Mathf.Sin(t * 44f * Mathf.PI));
                float shardEnv = Mathf.Pow(1f - t, 1.45f) * 0.72f;

                float sig = crisp * crackEnv * 0.95f + thump + shardBurst * shardEnv + crisp * shardEnv * 0.35f;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("shield_shatter", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Rusty shopping-cart caster wheel squeak-squeak telegraph SFX (Spec 031).
        /// </summary>
        private AudioClip MakeCartSqueak(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            float rattlePhase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                // Two distinct caster wheel squeak pulses (0.00..0.46 and 0.52..0.96)
                float pulse1 = t < 0.46f ? Mathf.Sin((t / 0.46f) * Mathf.PI) : 0f;
                float pulse2 = (t >= 0.52f && t < 0.96f) ? Mathf.Sin(((t - 0.52f) / 0.44f) * Mathf.PI) : 0f;
                float env = pulse1 + pulse2 * 0.92f;

                float baseFreq = t < 0.50f
                    ? Mathf.Lerp(1420f, 2180f, Mathf.Sin((t / 0.50f) * Mathf.PI))
                    : Mathf.Lerp(1580f, 2320f, Mathf.Sin(((t - 0.50f) / 0.50f) * Mathf.PI));
                float vibrato = Mathf.Sin(t * 36f * Mathf.PI) * 95f;
                phase += 2f * Mathf.PI * (baseFreq + vibrato) / sr;
                rattlePhase += 2f * Mathf.PI * 310f / sr;

                float squeak = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2.0f) * 0.24f;
                float metalRattle = (Mathf.Sin(rattlePhase) * 0.30f + (UnityEngine.Random.value * 2f - 1f) * 0.22f) * (1f - t * 0.4f);
                data[i] = Mathf.Clamp((squeak * env * 0.78f + metalRattle * 0.22f) * amp, -1f, 1f);
            }

            var clip = AudioClip.Create("cart_squeak", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // =====================================================================
        // WAVE J (Spec 035 / T-038): 9 TACTILE WEAPON SIGNATURES & COMBO MILESTONE
        // =====================================================================

        /// <summary>1. Shotgun: meaty low-mid boom-chug + slight chamber click.</summary>
        private AudioClip MakeShotgunBoomChug(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pBoom = 0f, pClick = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                pBoom += 2f * Mathf.PI * Mathf.Lerp(165f, 44f, Mathf.Pow(t, 0.55f)) / sr;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp += 0.28f * (raw - lp);
                float boomEnv = Mathf.Pow(1f - t, 1.85f);
                float blast = (Mathf.Sin(pBoom) * 0.65f + lp * 0.72f + raw * 0.22f) * boomEnv;

                // Subtle crisp pump/chamber click near tail
                float clickEnv = (t > 0.62f && t < 0.84f) ? Mathf.Sin(((t - 0.62f) / 0.22f) * Mathf.PI) : 0f;
                pClick += 2f * Mathf.PI * Mathf.Lerp(1850f, 1120f, Mathf.Clamp01((t - 0.62f) / 0.22f)) / sr;
                float click = (Mathf.Sin(pClick) * 0.35f + raw * 0.25f) * clickEnv * 0.32f;
                data[i] = Mathf.Clamp((blast + click) * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_shotgun", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>2. Pistol: crisp punchy mid-high snap.</summary>
        private AudioClip MakePistolSnap(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f, prevRaw = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += 2f * Mathf.PI * Mathf.Lerp(920f, 240f, Mathf.Pow(t, 0.65f)) / sr;
                float raw = UnityEngine.Random.value * 2f - 1f;
                float hp = raw - prevRaw * 0.70f;
                prevRaw = raw;
                float env = Mathf.Pow(1f - t, 2.35f);
                float sig = (Mathf.Sign(Mathf.Sin(phase)) * 0.42f + Mathf.Sin(phase) * 0.32f + hp * 0.56f) * env;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_pistol", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>3. Brass Knuckles: heavy cushioned leather-thud punch whoosh.</summary>
        private AudioClip MakeKnucklesPunch(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pThud = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp += 0.16f * (raw - lp);
                // Air whoosh leading into meaty leather impact thud at t=0.22
                float whooshEnv = t < 0.35f ? Mathf.Sin((t / 0.35f) * Mathf.PI) * 0.48f : 0f;
                float hitT = Mathf.Clamp01((t - 0.14f) / 0.86f);
                float hitEnv = t >= 0.14f ? Mathf.Pow(1f - hitT, 2.15f) : 0f;
                pThud += 2f * Mathf.PI * Mathf.Lerp(155f, 52f, hitT) / sr;
                float thud = (Mathf.Sin(pThud) * 0.78f + lp * 0.55f) * hitEnv;
                data[i] = Mathf.Clamp((lp * whooshEnv + thud) * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_knuckles", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>4. Sniper: thunderous sharp high-caliber bolt crack.</summary>
        private AudioClip MakeSniperBoltCrack(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pSub = 0f, pCrack = 0f, prevRaw = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                float hp = raw - prevRaw * 0.78f;
                prevRaw = raw;
                pSub += 2f * Mathf.PI * Mathf.Lerp(210f, 38f, Mathf.Pow(t, 0.50f)) / sr;
                pCrack += 2f * Mathf.PI * Mathf.Lerp(2600f, 620f, Mathf.Pow(t, 0.40f)) / sr;
                float crackEnv = Mathf.Pow(1f - t, 3.2f);
                float tailEnv = Mathf.Pow(1f - t, 1.45f);
                float sig = (hp * 0.82f + Mathf.Sin(pCrack) * 0.48f) * crackEnv
                          + (Mathf.Sin(pSub) * 0.62f + raw * 0.28f) * tailEnv;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_sniper", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>5. AR: tight punchy tactical burst thump.</summary>
        private AudioClip MakeArTacticalThump(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pMid = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp += 0.34f * (raw - lp);
                pMid += 2f * Mathf.PI * Mathf.Lerp(540f, 145f, Mathf.Pow(t, 0.60f)) / sr;
                float env = Mathf.Pow(1f - t, 2.2f);
                float sig = (Mathf.Sin(pMid) * 0.58f + Mathf.Sign(Mathf.Sin(pMid * 1.5f)) * 0.22f + lp * 0.55f) * env;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_ar", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>6. SMG: rapid light zippy chatter.</summary>
        private AudioClip MakeSmgZipChatter(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f, prevRaw = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                float hp = raw - prevRaw * 0.76f;
                prevRaw = raw;
                phase += 2f * Mathf.PI * Mathf.Lerp(1380f, 480f, t) / sr;
                float env = Mathf.Pow(1f - t, 2.6f);
                float sig = (Mathf.Sin(phase) * 0.44f + hp * 0.62f) * env;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_smg", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>7. Grenade Launcher: hollow metallic thoomp tube launch.</summary>
        private AudioClip MakeGrenadeThoomp(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pTube = 0f, pRing = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp += 0.20f * (raw - lp);
                pTube += 2f * Mathf.PI * Mathf.Lerp(260f, 78f, Mathf.Pow(t, 0.48f)) / sr;
                pRing += 2f * Mathf.PI * Mathf.Lerp(620f, 410f, t) / sr;
                float attack = Mathf.Clamp01(t / 0.03f);
                float env = Mathf.Pow(1f - t, 1.75f) * attack;
                float sig = (Mathf.Sin(pTube) * 0.74f + Mathf.Sin(pRing) * 0.28f + lp * 0.34f) * env;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_grenade", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>8. Flame Thrower: warm pressurized gas-whoosh crackle.</summary>
        private AudioClip MakeFlameWhoosh(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp1 += 0.24f * (raw - lp1);
                lp2 += 0.08f * (lp1 - lp2);
                float bp = lp1 - lp2;
                float env = Mathf.Sin(t * Mathf.PI);
                float crackle = UnityEngine.Random.value > 0.965f ? (UnityEngine.Random.value * 2f - 1f) * 0.55f : 0f;
                data[i] = Mathf.Clamp((bp * 1.15f + lp2 * 0.45f + crackle) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_flame", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>9. Chastity Belt: metallic spring-zing electric hum.</summary>
        private AudioClip MakeChastityBeltZing(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float pSpring = 0f, pHum = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float wobble = Mathf.Sin(t * 26f * Mathf.PI) * 140f;
                pSpring += 2f * Mathf.PI * (Mathf.Lerp(980f, 1620f, t) + wobble) / sr;
                pHum += 2f * Mathf.PI * 240f / sr;
                float env = Mathf.Pow(1f - t, 1.55f);
                float sig = (Mathf.Sin(pSpring) * 0.54f + Mathf.Sin(pSpring * 2.15f) * 0.26f + Mathf.Sign(Mathf.Sin(pHum)) * 0.22f) * env;
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("wep_chastity", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Ascending comic synth arpeggio chime for Kill-Combo milestones (25/50/100/150/200+).</summary>
        private AudioClip MakeComboMilestoneArpeggio(float dur, float amp)
        {
            const int sr = 22050;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            int stepN = Mathf.Max(1, n / notes.Length);
            for (int s = 0; s < notes.Length; s++)
            {
                float phase = 0f;
                int start = s * stepN;
                int end = (s == notes.Length - 1) ? n : Mathf.Min(n, start + stepN);
                int len = Mathf.Max(1, end - start);
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    phase += 2f * Mathf.PI * notes[s] / sr;
                    float env = Mathf.Clamp01(t / 0.08f) * (1f - t * 0.62f);
                    float tone = Mathf.Sin(phase) * 0.62f + Mathf.Sin(phase * 2f) * 0.26f + Mathf.Sin(phase * 3f) * 0.12f;
                    data[start + i] = Mathf.Clamp(tone * env * amp, -1f, 1f);
                }
            }
            var clip = AudioClip.Create("combo_milestone", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Wave K: Pressurized propane tank rupture hiss (band-pass white noise + rising metallic valve squeal).</summary>
        private AudioClip MakePropaneHiss(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float lp1 = 0f, lp2 = 0f, whistlePhase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float raw = UnityEngine.Random.value * 2f - 1f;
                lp1 += 0.42f * (raw - lp1);
                lp2 += 0.14f * (lp1 - lp2);
                float hiss = lp1 - lp2;
                float freq = Mathf.Lerp(2150f, 3650f, t * t);
                whistlePhase += 2f * Mathf.PI * freq / sr;
                float whistle = Mathf.Sin(whistlePhase) * 0.24f;
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Lerp(0.82f, 1.15f, t) * (1f - Mathf.Pow(t, 5f) * 0.35f);
                data[i] = Mathf.Clamp((hiss * 1.15f + whistle) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("propane_hiss", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Wave K: Playful retro vinyl record-scratch whip + neon jukebox synth blip.</summary>
        private AudioClip MakeJukeboxScratch(float dur, float amp)
        {
            const int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float sig;
                if (t < 0.58f)
                {
                    // Vinyl forward-back scratch whip
                    float u = t / 0.58f;
                    float freq = u < 0.5f ? Mathf.Lerp(260f, 1480f, u * 2f) : Mathf.Lerp(1480f, 340f, (u - 0.5f) * 2f);
                    phase += 2f * Mathf.PI * freq / sr;
                    float gritty = (UnityEngine.Random.value * 2f - 1f) * 0.22f;
                    float env = Mathf.Sin(u * Mathf.PI);
                    sig = (Mathf.Sin(phase) * 0.65f + Mathf.Sign(Mathf.Sin(phase * 1.5f)) * 0.20f + gritty) * env;
                }
                else
                {
                    // Crisp neon synth confirmation chime
                    float u = (t - 0.58f) / 0.42f;
                    phase += 2f * Mathf.PI * 880f / sr;
                    float env = Mathf.Pow(1f - u, 1.6f);
                    sig = (Mathf.Sin(phase) * 0.60f + Mathf.Sin(phase * 1.5f) * 0.30f) * env;
                }
                data[i] = Mathf.Clamp(sig * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("jukebox_scratch", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
