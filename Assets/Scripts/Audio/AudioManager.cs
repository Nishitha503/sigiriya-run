using System;
using UnityEngine;
using SigiriyaRun.Core;
using SigiriyaRun.Player;

namespace SigiriyaRun.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private PlayerController playerController;

        [Header("Optional Custom Clips (Leave empty for built-in Bera synthesis)")]
        [SerializeField] private AudioClip customBeraMusic;
        [SerializeField] private AudioClip customCoinSfx;
        [SerializeField] private AudioClip customJumpSfx;
        [SerializeField] private AudioClip customSlideSfx;
        [SerializeField] private AudioClip customLaneSfx;
        [SerializeField] private AudioClip customYakkaRoarSfx;
        [SerializeField] private AudioClip customCrashSfx;

        [Header("Volume")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

        private const int SampleRate = 44100;
        private const string BgmVolumeKey = "SigiriyaRun_BgmVolume";
        private const string SfxVolumeKey = "SigiriyaRun_SfxVolume";
        private const string MutedKey = "SigiriyaRun_Muted";

        public float BgmVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public bool IsMuted { get; private set; }

        public event Action OnAudioSettingsChanged;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;

        private AudioClip _beraLoopClip;
        private AudioClip _coinClip;
        private AudioClip _jumpClip;
        private AudioClip _slideClip;
        private AudioClip _laneClip;
        private AudioClip _roarClip;
        private AudioClip _crashClip;

        private int _lastCoinCount;
        private bool _subscribedGame;
        private bool _subscribedPlayer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            musicVolume = PlayerPrefs.GetFloat(BgmVolumeKey, musicVolume);
            sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);
            IsMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.mute = IsMuted;
            _musicSource.volume = musicVolume * 0.45f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.mute = IsMuted;
            _sfxSource.volume = sfxVolume;

            GenerateOrAssignClips();
        }

        private void Start()
        {
            TrySubscribe();
            if (_beraLoopClip != null)
            {
                _musicSource.clip = _beraLoopClip;
                _musicSource.Play();
            }
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            TrySubscribe();
            if (GameManager.Instance == null || _musicSource == null)
                return;

            GameState state = GameManager.Instance.State;
            if (state == GameState.Playing)
            {
                float speedNorm = GameManager.Instance.StartSpeed > 0.1f
                    ? Mathf.InverseLerp(GameManager.Instance.StartSpeed, GameManager.Instance.MaxSpeed, GameManager.Instance.CurrentRunSpeed)
                    : 0f;
                _musicSource.pitch = Mathf.Lerp(_musicSource.pitch, Mathf.Lerp(1.0f, 1.18f, speedNorm), 2.5f * Time.unscaledDeltaTime);
                _musicSource.volume = Mathf.Lerp(_musicSource.volume, musicVolume, 3f * Time.unscaledDeltaTime);
            }
            else if (state == GameState.Ready)
            {
                _musicSource.pitch = Mathf.Lerp(_musicSource.pitch, 0.88f, 2f * Time.unscaledDeltaTime);
                _musicSource.volume = Mathf.Lerp(_musicSource.volume, musicVolume * 0.42f, 2f * Time.unscaledDeltaTime);
            }
            else if (state == GameState.GameOver)
            {
                _musicSource.pitch = Mathf.Lerp(_musicSource.pitch, 0.72f, 1.8f * Time.unscaledDeltaTime);
                _musicSource.volume = Mathf.Lerp(_musicSource.volume, musicVolume * 0.25f, 2f * Time.unscaledDeltaTime);
            }
        }

        private void TrySubscribe()
        {
            if (!_subscribedGame && GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnCoinsChanged += HandleCoinsChanged;
                GameManager.Instance.OnGameOver += HandleGameOver;
                _subscribedGame = true;
            }

            if (!_subscribedPlayer)
            {
                if (playerController == null)
                {
                    playerController = FindFirstObjectByType<PlayerController>();
                }
                if (playerController != null)
                {
                    playerController.OnJumped += PlayJump;
                    playerController.OnSlid += PlaySlide;
                    playerController.OnLaneSwitched += PlayLaneSwipe;
                    _subscribedPlayer = true;
                }
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedGame && GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                GameManager.Instance.OnGameOver -= HandleGameOver;
                _subscribedGame = false;
            }

            if (_subscribedPlayer && playerController != null)
            {
                playerController.OnJumped -= PlayJump;
                playerController.OnSlid -= PlaySlide;
                playerController.OnLaneSwitched -= PlayLaneSwipe;
                _subscribedPlayer = false;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Paused)
            {
                _musicSource?.Pause();
            }
            else if (state == GameState.Playing)
            {
                if (_musicSource != null && !_musicSource.isPlaying)
                {
                    _musicSource.UnPause();
                    if (!_musicSource.isPlaying && _beraLoopClip != null)
                    {
                        _musicSource.Play();
                    }
                }
                PlayYakkaRoar();
            }
            else if (state == GameState.Ready)
            {
                _lastCoinCount = 0;
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            if (coins > _lastCoinCount)
            {
                PlayOneShot(_coinClip, 0.72f);
            }
            _lastCoinCount = coins;
        }

        private void HandleGameOver()
        {
            PlayOneShot(_crashClip, 1.0f);
            PlayOneShot(_roarClip, 0.85f);
        }

        public void PlayJump() => PlayOneShot(_jumpClip, 0.65f);
        public void PlaySlide() => PlayOneShot(_slideClip, 0.70f);
        public void PlayLaneSwipe() => PlayOneShot(_laneClip, 0.45f);
        public void PlayYakkaRoar() => PlayOneShot(_roarClip, 0.82f);

        public void SetBgmVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(BgmVolumeKey, musicVolume);
            PlayerPrefs.Save();

            if (_musicSource != null)
            {
                float stateScale = GetMusicStateScale();
                _musicSource.volume = musicVolume * stateScale;
            }
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
            PlayerPrefs.Save();

            if (_sfxSource != null)
            {
                _sfxSource.volume = sfxVolume;
            }
            OnAudioSettingsChanged?.Invoke();
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();

            if (_musicSource != null) _musicSource.mute = IsMuted;
            if (_sfxSource != null) _sfxSource.mute = IsMuted;
            OnAudioSettingsChanged?.Invoke();
        }

        public void ToggleMute() => SetMuted(!IsMuted);

        private float GetMusicStateScale()
        {
            if (GameManager.Instance == null) return 0.45f;
            switch (GameManager.Instance.State)
            {
                case GameState.Playing: return 1.0f;
                case GameState.Ready: return 0.45f;
                case GameState.Paused: return 0.35f;
                case GameState.GameOver: return 0.25f;
                default: return 0.6f;
            }
        }

        private void PlayOneShot(AudioClip clip, float volumeScale)
        {
            if (clip != null && _sfxSource != null && !IsMuted)
            {
                _sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
            }
        }

        private void GenerateOrAssignClips()
        {
            _beraLoopClip = customBeraMusic != null ? customBeraMusic : SynthesizeBeraChaseLoop();
            _coinClip = customCoinSfx != null ? customCoinSfx : SynthesizeCoinChime();
            _jumpClip = customJumpSfx != null ? customJumpSfx : SynthesizeWhoosh(0.24f, 180f, 520f);
            _slideClip = customSlideSfx != null ? customSlideSfx : SynthesizeSlideScrape();
            _laneClip = customLaneSfx != null ? customLaneSfx : SynthesizeWhoosh(0.11f, 320f, 200f);
            _roarClip = customYakkaRoarSfx != null ? customYakkaRoarSfx : SynthesizeYakkaRoar();
            _crashClip = customCrashSfx != null ? customCrashSfx : SynthesizeCrashImpact();
        }

        /// <summary>
        /// Synthesizes an energetic 8-bar Sri Lankan Yak Bera / Geta Bera chase loop
        /// with deep Dom bass strokes, crisp Jith rim slaps, Thalampata brass accents,
        /// and syncopated Vattam drum rolls at 136 BPM.
        /// </summary>
        private static AudioClip SynthesizeBeraChaseLoop()
        {
            const float bpm = 136f;
            const int bars = 8;
            const int beatsPerBar = 4;
            const int subdivisionsPerBeat = 4; // 16th-note grid
            float stepDuration = (60f / bpm) / subdivisionsPerBeat;
            int totalSteps = bars * beatsPerBar * subdivisionsPerBeat;
            float totalDuration = totalSteps * stepDuration;
            int totalSamples = Mathf.RoundToInt(totalDuration * SampleRate);

            float[] data = new float[totalSamples];

            // Subtle atmospheric jungle wind bed underneath the drums
            float windFilter = 0f;
            uint rng = 123456789u;
            for (int i = 0; i < totalSamples; i++)
            {
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng & 0xFFFFu) / 32768f) - 1f;
                windFilter = Mathf.Lerp(windFilter, white, 0.008f);
                float t = (float)i / SampleRate;
                float swell = 0.65f + 0.35f * Mathf.Sin(t * 0.85f);
                data[i] = windFilter * 0.08f * swell;
            }

            // 16-step pattern per bar: D=Dom (deep Yak Bera bass), J=Jith (treble rim), T=Thalampata (brass cymbal), B=strong combined hit
            string basePattern = "B.J.D.J.B.JD.J.J";
            string altPattern  = "B.J.DDJ.B.J.DJJJ";
            string rollPattern = "B.J.D.JJDJDJBJJJ";

            for (int bar = 0; bar < bars; bar++)
            {
                string pat = (bar == 3 || bar == 7) ? rollPattern : ((bar % 2 == 1) ? altPattern : basePattern);
                for (int step = 0; step < 16; step++)
                {
                    char c = pat[step];
                    if (c == '.')
                        continue;

                    int startSample = Mathf.RoundToInt((bar * 16 + step) * stepDuration * SampleRate);
                    float accent = (step % 4 == 0) ? 1.0f : ((step % 2 == 0) ? 0.78f : 0.62f);

                    if (c == 'B')
                    {
                        AddBeraBass(data, totalSamples, startSample, 1.0f * accent, 152f, 68f);
                        AddBeraTreble(data, totalSamples, startSample, 0.62f * accent, 315f);
                        if (step == 0 || step == 8)
                        {
                            AddThalampata(data, totalSamples, startSample, 0.28f * accent);
                        }
                    }
                    else if (c == 'D')
                    {
                        AddBeraBass(data, totalSamples, startSample, 0.90f * accent, 162f, 74f);
                    }
                    else if (c == 'J')
                    {
                        float pitchVar = (step % 4 == 3) ? 395f : 330f;
                        AddBeraTreble(data, totalSamples, startSample, 0.78f * accent, pitchVar);
                    }
                }
            }

            // Soft limiter/normalize for rich punch without clipping
            float peak = 0.001f;
            for (int i = 0; i < totalSamples; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a > peak) peak = a;
            }
            float gain = 0.92f / peak;
            for (int i = 0; i < totalSamples; i++)
            {
                data[i] = Mathf.Clamp(data[i] * gain, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("BeraChaseLoop_Procedural", totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void AddBeraBass(float[] buf, int totalSamples, int start, float amp, float startFreq, float endFreq)
        {
            int len = Mathf.RoundToInt(0.36f * SampleRate);
            float phase = 0f;
            uint rng = (uint)(start + 7919);

            for (int i = 0; i < len; i++)
            {
                int idx = (start + i) % totalSamples; // wraps seamlessly across loop edge
                float t = (float)i / SampleRate;
                float norm = (float)i / len;

                float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(norm, 0.32f));
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float body = Mathf.Sin(phase) + 0.32f * Mathf.Sin(phase * 1.98f);
                rng = rng * 1664525u + 1013904223u;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                float slap = noise * Mathf.Exp(-t * 68f) * 0.45f;

                float env = Mathf.Exp(-t * 8.2f) * (1f - Mathf.Exp(-t * 420f));
                buf[idx] += (body * env + slap) * amp * 0.72f;
            }
        }

        private static void AddBeraTreble(float[] buf, int totalSamples, int start, float amp, float baseFreq)
        {
            int len = Mathf.RoundToInt(0.15f * SampleRate);
            float phase = 0f;
            uint rng = (uint)(start * 3 + 1337);

            for (int i = 0; i < len; i++)
            {
                int idx = (start + i) % totalSamples;
                float t = (float)i / SampleRate;

                float freq = baseFreq * (1f + 0.25f * Mathf.Exp(-t * 45f));
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float tone = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2.43f) * 0.25f;
                rng = rng * 1664525u + 1013904223u;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;
                float skinTransient = noise * Mathf.Exp(-t * 95f) * 0.55f;

                float env = Mathf.Exp(-t * 24f) * (1f - Mathf.Exp(-t * 600f));
                buf[idx] += (tone * env + skinTransient) * amp * 0.55f;
            }
        }

        private static void AddThalampata(float[] buf, int totalSamples, int start, float amp)
        {
            int len = Mathf.RoundToInt(0.45f * SampleRate);
            for (int i = 0; i < len; i++)
            {
                int idx = (start + i) % totalSamples;
                float t = (float)i / SampleRate;
                float ring = Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.45f +
                             Mathf.Sin(2f * Mathf.PI * 2670f * t) * 0.35f +
                             Mathf.Sin(2f * Mathf.PI * 4120f * t) * 0.20f;
                float env = Mathf.Exp(-t * 7.5f) * (1f - Mathf.Exp(-t * 800f));
                buf[idx] += ring * env * amp;
            }
        }

        private static AudioClip SynthesizeCoinChime()
        {
            float dur = 0.24f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float freq = t < 0.06f ? 1174.66f : 1567.98f; // D6 -> G6 golden chime
                float env = Mathf.Exp(-t * 14f) * (1f - Mathf.Exp(-t * 500f));
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f) * env * 0.7f;
            }
            AudioClip clip = AudioClip.Create("CoinChime_Procedural", len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeWhoosh(float dur, float fStart, float fEnd)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            uint rng = 424242u;
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / len;
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng & 0xFFFFu) / 32768f) - 1f;
                lp = Mathf.Lerp(lp, white, Mathf.Lerp(0.08f, 0.35f, norm));

                float freq = Mathf.Lerp(fStart, fEnd, norm);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Sin(norm * Mathf.PI);
                data[i] = (lp * 0.65f + Mathf.Sin(phase) * 0.22f) * env * 0.65f;
            }

            AudioClip clip = AudioClip.Create("Whoosh_Procedural", len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeSlideScrape()
        {
            float dur = 0.40f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            uint rng = 99991u;
            float lp = 0f;

            for (int i = 0; i < len; i++)
            {
                float norm = (float)i / len;
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng & 0xFFFFu) / 32768f) - 1f;
                lp = Mathf.Lerp(lp, white, 0.22f);
                float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-norm * 1.4f);
                data[i] = lp * env * 0.72f;
            }

            AudioClip clip = AudioClip.Create("Slide_Procedural", len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeYakkaRoar()
        {
            float dur = 0.92f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            uint rng = 666777u;
            float lp = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / len;

                float pitch = Mathf.Lerp(118f, 64f, Mathf.Pow(norm, 0.55f)) + Mathf.Sin(t * 28f) * 14f;
                phase += (2f * Mathf.PI * pitch) / SampleRate;

                float growl = Mathf.Sin(phase) + 0.65f * Mathf.Sin(phase * 1.52f) + 0.45f * Mathf.Sin(phase * 2.13f);
                growl = (float)System.Math.Tanh(growl * 1.6f); // gritty saturation

                rng = rng * 1664525u + 1013904223u;
                float white = ((rng & 0xFFFFu) / 32768f) - 1f;
                lp = Mathf.Lerp(lp, white, 0.14f);

                float env = Mathf.Sin(Mathf.Clamp01(norm / 0.14f) * Mathf.PI * 0.5f) * Mathf.Exp(-Mathf.Max(0f, norm - 0.18f) * 3.2f);
                data[i] = (growl * 0.68f + lp * 0.42f) * env * 0.85f;
            }

            AudioClip clip = AudioClip.Create("YakkaRoar_Procedural", len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeCrashImpact()
        {
            float dur = 0.55f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            uint rng = 314159u;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(135f, 38f, Mathf.Clamp01(t / 0.25f));
                phase += (2f * Mathf.PI * freq) / SampleRate;

                rng = rng * 1664525u + 1013904223u;
                float noise = ((rng & 0xFFFFu) / 32768f) - 1f;

                float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 7f);
                float crunch = noise * Mathf.Exp(-t * 14f) * 0.6f;
                data[i] = Mathf.Clamp((thud + crunch) * 0.9f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("CrashImpact_Procedural", len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
