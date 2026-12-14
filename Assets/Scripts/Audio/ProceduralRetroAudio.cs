using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Synthesizes retro arcade / Quake-style sound effects procedurally into AudioClips at runtime.
    /// Zero external WAV files required.
    /// </summary>
    public class ProceduralRetroAudio : MonoBehaviour
    {
        private static ProceduralRetroAudio _instance;
        private AudioSource _source;
        private AudioSource _hitSource;
        private AudioSource _windSource;
        private AudioSource _musicSource;

        private AudioClip _pistol;
        private AudioClip _rail;
        private AudioClip _rocket;
        private AudioClip _explosion;
        private AudioClip _shotgun;
        private AudioClip _smg;
        private AudioClip _lightning;
        private AudioClip _grenadeLauncher;
        private AudioClip _hit;
        private AudioClip _critHit;
        private AudioClip _jumpPad;
        private AudioClip _bhop;
        private AudioClip _step;
        private AudioClip _pickup;
        private AudioClip _horn;
        private AudioClip _frag;
        private AudioClip _death;
        private AudioClip _grenadeThrow;
        private AudioClip _grenadeTick;
        private AudioClip _dryFire;
        private AudioClip _meleeSwing;
        private AudioClip _meleeHit;
        private AudioClip _meleeParry;
        private AudioClip _grapple;
        private AudioClip _teleporter;
        private AudioClip _bridgeCrack;
        private AudioClip _clash;
        private AudioClip _wallKick;
        private AudioClip _suddenDeath;
        private AudioClip _tripmine;
        private AudioClip _discLaunch;
        private AudioClip _discBounce;
        private AudioClip _vortex;
        private AudioClip _quadPickup;
        private AudioClip _dash;
        private AudioClip _tauntBlip;
        private AudioClip _windLoop;
        private AudioClip _musicLoop;

        private const int SampleRate = 22050;

        public static float MasterVolume { get; private set; } = 0.85f;
        public static float SfxVolume { get; private set; } = 0.80f;
        public static float HitVolume { get; private set; } = 0.90f;
        public static float WindVolume { get; private set; } = 0.70f;
        public static float MusicVolume { get; private set; } = 0.35f;
        public static bool MusicEnabled { get; private set; } = true;
        public static bool IsMuted { get; private set; }
        private static bool _musicIntense;

        public static void EnsureInitialized()
        {
            if (_instance != null) return;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("LowFi_VolMaster", 0.85f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("LowFi_VolSfx", 0.80f));
            HitVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("LowFi_VolHit", 0.90f));
            WindVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("LowFi_VolWind", 0.70f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("LowFi_VolMusic", 0.35f));
            MusicEnabled = PlayerPrefs.GetInt("LowFi_MusicOn", 1) == 1;
            IsMuted = PlayerPrefs.GetInt("LowFi_VolMuted", 0) == 1;

            GameObject go = new GameObject("ProceduralRetroAudio");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ProceduralRetroAudio>();
            _instance.Init();
        }

        public static void SetVolumes(float master, float sfx, float hitsound, float wind, bool muted)
        {
            SetVolumes(master, sfx, hitsound, wind, MusicVolume, MusicEnabled, muted);
        }

        public static void SetVolumes(float master, float sfx, float hitsound, float wind, float music, bool musicOn, bool muted)
        {
            MasterVolume = Mathf.Clamp01(master);
            SfxVolume = Mathf.Clamp01(sfx);
            HitVolume = Mathf.Clamp01(hitsound);
            WindVolume = Mathf.Clamp01(wind);
            MusicVolume = Mathf.Clamp01(music);
            MusicEnabled = musicOn;
            IsMuted = muted;

            PlayerPrefs.SetFloat("LowFi_VolMaster", MasterVolume);
            PlayerPrefs.SetFloat("LowFi_VolSfx", SfxVolume);
            PlayerPrefs.SetFloat("LowFi_VolHit", HitVolume);
            PlayerPrefs.SetFloat("LowFi_VolWind", WindVolume);
            PlayerPrefs.SetFloat("LowFi_VolMusic", MusicVolume);
            PlayerPrefs.SetInt("LowFi_MusicOn", MusicEnabled ? 1 : 0);
            PlayerPrefs.SetInt("LowFi_VolMuted", IsMuted ? 1 : 0);
            ApplyVolumes();
        }

        public static void SetMusicIntensity(bool intense)
        {
            _musicIntense = intense;
            if (_instance != null && _instance._musicSource != null)
                _instance._musicSource.pitch = intense ? 1.18f : 1.0f;
        }

        public static void ApplyVolumes()
        {
            AudioListener.volume = IsMuted ? 0f : MasterVolume;
            if (_instance == null) return;
            if (_instance._source != null) _instance._source.volume = 0.65f * SfxVolume;
            if (_instance._hitSource != null) _instance._hitSource.volume = 0.78f * HitVolume;
            if (_instance._musicSource != null)
            {
                _instance._musicSource.volume = MusicEnabled ? 0.28f * MusicVolume : 0f;
                _instance._musicSource.pitch = _musicIntense ? 1.18f : 1.0f;
                if (MusicEnabled && !_instance._musicSource.isPlaying && _instance._musicLoop != null)
                    _instance._musicSource.Play();
            }
        }

        private void Init()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.spatialBlend = 0f;
            _source.volume = 0.55f;

            _hitSource = gameObject.AddComponent<AudioSource>();
            _hitSource.spatialBlend = 0f;
            _hitSource.volume = 0.65f;

            _windSource = gameObject.AddComponent<AudioSource>();
            _windSource.spatialBlend = 0f;
            _windSource.loop = true;
            _windSource.volume = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.spatialBlend = 0f;
            _musicSource.loop = true;
            _musicSource.volume = 0f;

            _pistol = MakeNoiseSweep("Pistol", 0.095f, 640f, 165f, 0.42f);
            _rail = MakeSweep("Rail", 0.24f, 1100f, 180f, 0.35f, true);
            _rocket = MakeNoiseSweep("Rocket", 0.16f, 260f, 70f, 0.45f);
            _explosion = MakeNoiseSweep("Explosion", 0.40f, 150f, 38f, 0.70f);
            _shotgun = MakeNoiseSweep("Shotgun", 0.18f, 340f, 95f, 0.55f);
            _smg = MakeNoiseSweep("SMG", 0.065f, 520f, 240f, 0.28f);
            _lightning = MakeNoiseSweep("Lightning", 0.085f, 980f, 620f, 0.34f);
            _grenadeLauncher = MakeSweep("ArrowTwang", 0.14f, 620f, 240f, 0.46f, false);
            _hit = MakeTone("Hit", 0.055f, 920f, 0.30f);
            _critHit = MakeSweep("Crit", 0.11f, 1150f, 1650f, 0.38f, false);
            _jumpPad = MakeSweep("JumpPad", 0.28f, 220f, 880f, 0.38f, false);
            _bhop = MakeSweep("Bhop", 0.07f, 160f, 280f, 0.16f, false);
            _step = MakeNoiseSweep("Step", 0.045f, 180f, 90f, 0.10f);
            _pickup = MakeSweep("Pickup", 0.18f, 480f, 960f, 0.32f, false);
            _horn = MakeSweep("Horn", 0.42f, 220f, 218f, 0.42f, true);
            _frag = MakeSweep("Frag", 0.22f, 660f, 1320f, 0.45f, true);
            _death = MakeSweep("Death", 0.38f, 360f, 75f, 0.48f, true);
            _grenadeThrow = MakeSweep("GrenThrow", 0.11f, 240f, 480f, 0.30f, false);
            _grenadeTick = MakeTone("GrenTick", 0.04f, 1450f, 0.22f);
            _dryFire = MakeTone("DryFire", 0.032f, 210f, 0.30f);
            _meleeSwing = MakeNoiseSweep("MeleeSwing", 0.12f, 440f, 150f, 0.35f);
            _meleeHit = MakeNoiseSweep("MeleeHit", 0.16f, 280f, 65f, 0.65f);
            _meleeParry = MakeSweep("MeleeParry", 0.18f, 950f, 1850f, 0.55f, true);
            _grapple = MakeSweep("Grapple", 0.14f, 520f, 1240f, 0.36f, true);
            _teleporter = MakeSweep("Teleporter", 0.22f, 340f, 1420f, 0.40f, false);
            _bridgeCrack = MakeNoiseSweep("BridgeCrack", 0.16f, 420f, 120f, 0.44f);
            _clash = MakeSweep("Clash", 0.24f, 1400f, 2200f, 0.60f, true);
            _wallKick = MakeSweep("WallKick", 0.10f, 180f, 480f, 0.34f, false);
            _suddenDeath = MakeSweep("SuddenDeath", 0.45f, 440f, 280f, 0.45f, true);
            _tripmine = MakeTone("Tripmine", 0.09f, 1780f, 0.32f);
            _discLaunch = MakeSweep("DiscLaunch", 0.14f, 440f, 1380f, 0.40f, true);
            _discBounce = MakeTone("DiscBounce", 0.045f, 1520f, 0.34f);
            _vortex = MakeSweep("Vortex", 0.45f, 820f, 110f, 0.45f, false);
            _quadPickup = MakeSweep("QuadPickup", 0.36f, 320f, 1180f, 0.50f, true);
            _dash = MakeNoiseSweep("Dash", 0.10f, 520f, 190f, 0.38f);
            _tauntBlip = MakeSweep("TauntBlip", 0.11f, 660f, 990f, 0.32f, true);
            _windLoop = MakeWindLoop();
            _windSource.clip = _windLoop;
            _windSource.Play();
            _musicLoop = MakeChiptuneMusicLoop();
            _musicSource.clip = _musicLoop;
            if (MusicEnabled) _musicSource.Play();
            ApplyVolumes();
        }

        public static void PlayWeapon(WeaponSlot slot)
        {
            EnsureInitialized();
            switch (slot)
            {
                case WeaponSlot.Pistol: _instance.Play(_instance._pistol, 0.58f); break;
                case WeaponSlot.Railgun: _instance.Play(_instance._rail, 0.65f); break;
                case WeaponSlot.RocketLauncher: _instance.Play(_instance._rocket, 0.65f); break;
                case WeaponSlot.Shotgun: _instance.Play(_instance._shotgun, 0.65f); break;
                case WeaponSlot.SMG: _instance.Play(_instance._smg, 0.48f); break;
                case WeaponSlot.LightningGun: _instance.Play(_instance._lightning, 0.44f); break;
                case WeaponSlot.GrenadeLauncher: _instance.Play(_instance._grenadeLauncher, 0.62f); break;
                case WeaponSlot.DiscLauncher: _instance.Play(_instance._discLaunch, 0.55f); break;
            }
        }

        public static void PlayExplosion() { EnsureInitialized(); _instance.Play(_instance._explosion, 0.75f); }
        public static void PlayHit(bool crit) { PlayHitScaled(crit ? 80 : 25, crit); }

        public static void PlayHitScaled(int damage, bool crit)
        {
            EnsureInitialized();
            if (_instance._hitSource == null) return;
            // Classic Quake Live hitsound: higher pitch on chip, lower heavy crunch on high dmg
            float t = Mathf.Clamp01(damage / 90f);
            _instance._hitSource.pitch = crit ? 0.88f : Mathf.Lerp(1.32f, 0.72f, t);
            AudioClip clip = crit ? _instance._critHit : _instance._hit;
            if (clip != null) _instance._hitSource.PlayOneShot(clip, 0.72f);
        }

        public static void UpdateSpeedWind(float horizontalSpeed)
        {
            if (_instance == null || _instance._windSource == null) return;
            float targetVol = Mathf.Clamp01((horizontalSpeed - 15f) / 18f) * 0.24f * WindVolume;
            _instance._windSource.volume = Mathf.Lerp(_instance._windSource.volume, targetVol, Time.unscaledDeltaTime * 8f);
            _instance._windSource.pitch = Mathf.Lerp(0.85f, 1.45f, Mathf.Clamp01((horizontalSpeed - 12f) / 24f));
        }

        public static void PlayJumpPad() { EnsureInitialized(); _instance.Play(_instance._jumpPad, 0.55f); }
        public static void PlayBhopJump() { EnsureInitialized(); _instance.Play(_instance._bhop, 0.32f); }
        public static void PlayFootstep() { EnsureInitialized(); _instance.Play(_instance._step, 0.22f); }
        public static void PlayPickup() { EnsureInitialized(); _instance.Play(_instance._pickup, 0.55f); }
        public static void PlayHorn() { EnsureInitialized(); _instance.Play(_instance._horn, 0.55f); }
        public static void PlayFrag() { EnsureInitialized(); _instance.Play(_instance._frag, 0.60f); }
        public static void PlayDeath() { EnsureInitialized(); _instance.Play(_instance._death, 0.65f); }
        public static void PlayGrenadeThrow() { EnsureInitialized(); _instance.Play(_instance._grenadeThrow, 0.50f); }
        public static void PlayGrenadeTick() { EnsureInitialized(); _instance.Play(_instance._grenadeTick, 0.35f); }
        public static void PlayDryFire() { EnsureInitialized(); _instance.Play(_instance._dryFire, 0.45f); }
        public static void PlayMeleeSwing() { EnsureInitialized(); _instance.Play(_instance._meleeSwing, 0.48f); }
        public static void PlayMeleeHit() { EnsureInitialized(); _instance.Play(_instance._meleeHit, 0.72f); }
        public static void PlayMeleeParry() { EnsureInitialized(); _instance.Play(_instance._meleeParry, 0.65f); }
        public static void PlayGrapple() { EnsureInitialized(); _instance.Play(_instance._grapple, 0.50f); }
        public static void PlayTeleporter() { EnsureInitialized(); _instance.Play(_instance._teleporter, 0.55f); }
        public static void PlayBridgeCrack() { EnsureInitialized(); _instance.Play(_instance._bridgeCrack, 0.52f); }
        public static void PlayClashClang() { EnsureInitialized(); _instance.Play(_instance._clash, 0.70f); }
        public static void PlayWallKick() { EnsureInitialized(); _instance.Play(_instance._wallKick, 0.46f); }
        public static void PlaySuddenDeath() { EnsureInitialized(); _instance.Play(_instance._suddenDeath, 0.60f); }
        public static void PlayTripminePlant() { EnsureInitialized(); _instance.Play(_instance._tripmine, 0.48f); }
        public static void PlayDiscBounce() { EnsureInitialized(); _instance.Play(_instance._discBounce, 0.44f); }
        public static void PlayVortex() { EnsureInitialized(); _instance.Play(_instance._vortex, 0.60f); }
        public static void PlayQuadPowerup() { EnsureInitialized(); _instance.Play(_instance._quadPickup, 0.68f); }
        public static void PlayDash() { EnsureInitialized(); _instance.Play(_instance._dash, 0.45f); }
        public static void PlayTauntBlip() { EnsureInitialized(); _instance.Play(_instance._tauntBlip, 0.42f); }

        private void Play(AudioClip clip, float vol)
        {
            if (_source != null && clip != null)
                _source.PlayOneShot(clip, vol);
        }

        private static AudioClip MakeTone(string name, float duration, float freq, float amp)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = 1f - (i / (float)count);
                data[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * amp * env * env;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeSweep(string name, float duration, float fStart, float fEnd, float amp, bool square)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float norm = i / (float)count;
                float freq = Mathf.Lerp(fStart, fEnd, norm);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float wave = square ? Mathf.Sign(Mathf.Sin(phase)) : Mathf.Sin(phase);
                float env = 1f - norm;
                data[i] = wave * amp * env;
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeNoiseSweep(string name, float duration, float fStart, float fEnd, float amp)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float norm = i / (float)count;
                float freq = Mathf.Lerp(fStart, fEnd, norm);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float tone = Mathf.Sin(phase) * 0.5f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.65f;
                float env = Mathf.Pow(1f - norm, 1.4f);
                data[i] = Mathf.Clamp((tone + noise) * amp * env, -1f, 1f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip MakeWindLoop()
        {
            int count = SampleRate;
            float[] data = new float[count];
            System.Random rng = new System.Random(90210);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.08f);
                data[i] = Mathf.Clamp(lp * 0.55f, -1f, 1f);
            }
            return BuildClip("WindLoop", data);
        }

        private static AudioClip MakeChiptuneMusicLoop()
        {
            // 16-beat seamless cyber-arena synthwave loop at ~140 BPM (6.857s)
            const int totalSteps = 32;
            const float stepSec = 0.2142857f; // 140 BPM eighth notes
            int totalSamples = Mathf.RoundToInt(totalSteps * stepSec * SampleRate);
            float[] data = new float[totalSamples];

            float[] bassHz = { 110f, 110f, 130.81f, 110f, 98f, 98f, 146.83f, 130.81f }; // A2, C3, G2, D3
            float[] arpHz = { 440f, 523.25f, 659.25f, 523.25f, 392f, 493.88f, 587.33f, 493.88f };
            System.Random rng = new System.Random(133742);
            float bassPhase = 0f;
            float arpPhase = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                int step = Mathf.Min(totalSteps - 1, Mathf.FloorToInt(t / stepSec));
                float stepLocal = (t - step * stepSec) / stepSec;

                float bFreq = bassHz[(step / 4) % bassHz.Length];
                float aFreq = arpHz[step % arpHz.Length];

                bassPhase += 2f * Mathf.PI * bFreq / SampleRate;
                arpPhase += 2f * Mathf.PI * aFreq / SampleRate;

                float bassEnv = Mathf.Exp(-stepLocal * 3.2f);
                float bassWave = Mathf.Sign(Mathf.Sin(bassPhase)) * 0.24f * bassEnv;

                float arpEnv = Mathf.Exp(-stepLocal * 5.0f);
                float arpWave = Mathf.Sign(Mathf.Sin(arpPhase)) * 0.14f * arpEnv;

                float kick = (step % 4 == 0) ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 42f, stepLocal) * stepLocal) * Mathf.Exp(-stepLocal * 9f) * 0.32f : 0f;
                float hat = (step % 2 == 1) ? (((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-stepLocal * 18f) * 0.10f) : 0f;

                data[i] = Mathf.Clamp(bassWave + arpWave + kick + hat, -0.85f, 0.85f);
            }
            return BuildClip("ChiptuneArenaLoop", data);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
