using System.Collections.Generic;
using UnityEngine;

namespace CatDogTD
{
    /// <summary>
    /// Self-contained procedural sound-effects manager for PC and Android.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private const string KeyMuted = "CatDogTD_Muted";
        private int sampleRate = 44100;

        private AudioSource sfxSource;
        private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> nextSfxTime = new Dictionary<string, float>();

        public bool IsMuted { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            Instance = null;
        }

        public static SoundManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("SoundManager");
            return go.AddComponent<SoundManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 44100;
            IsMuted = PlayerPrefs.GetInt(KeyMuted, 0) == 1;

            EnsureAudioListener();

#if UNITY_EDITOR
            Debug.Log($"[SoundManager] Editor audio initialized. Muted={IsMuted}, outputRate={sampleRate}, listenerPaused={AudioListener.pause}, listenerVolume={AudioListener.volume}. If silent with Muted=False, check the Game View Mute Audio button and the active Windows output device.");
#endif

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.ignoreListenerPause = true;
            sfxSource.volume = 0.85f;
            sfxSource.mute = IsMuted;
        }

        private void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            if (Camera.main != null)
                Camera.main.gameObject.AddComponent<AudioListener>();
            else
                gameObject.AddComponent<AudioListener>();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(KeyMuted, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            if (sfxSource != null) sfxSource.mute = IsMuted;
        }

        public void PlayClick()       => PlayTone("Click", 880f, 520f, 0.075f, 0.28f, false);
        public void PlayBuild()       => PlayTone("Build", 250f, 690f, 0.2f, 0.48f, true);
        public void PlayUpgrade()     => PlayTone("Upgrade", 430f, 1120f, 0.34f, 0.5f, true);
        public void PlaySell()        => PlayTone("Sell", 780f, 300f, 0.2f, 0.38f, true);
        public void PlayShootArrow()  => PlayTone("Arrow", 1250f, 360f, 0.105f, 0.24f, true);
        public void PlayShootMage()   => PlayTone("Mage", 480f, 1320f, 0.23f, 0.24f, false);
        public void PlayThrowStone()  => PlayTone("Stone", 320f, 80f, 0.2f, 0.34f, true);
        public void PlaySlash()       => PlayTone("Slash", 920f, 150f, 0.16f, 0.3f, true);
        public void PlayWaveHorn()    => PlayTone("Horn", 190f, 390f, 0.52f, 0.5f, false);
        public void PlayVictory()     => PlayFanfare("Victory", new float[] { 523f, 659f, 784f, 1046f }, 0.13f);
        public void PlayDefeat()      => PlayFanfare("Defeat", new float[] { 392f, 349f, 311f, 261f }, 0.18f);
        public void PlayEarthquake()  => PlayTone("Quake", 110f, 48f, 0.65f, 0.8f, true);
        public void PlayMeteor()      => PlayTone("Meteor", 760f, 55f, 0.62f, 0.68f, true);
        public void PlayHeroSummon()  => PlayFanfare("Hero", new float[] { 440f, 554f, 659f, 880f }, 0.09f);
        public void PlayEnemyHit()    => PlayTone("EnemyHit", 260f, 95f, 0.105f, 0.28f, true);
        public void PlayEnemyDeath()  => PlayTone("EnemyDeath", 360f, 75f, 0.28f, 0.32f, true);
        public void PlayUnitHit()     => PlayTone("UnitHit", 190f, 70f, 0.14f, 0.34f, true);
        public void PlayBaseHit()     => PlayTone("BaseHit", 145f, 48f, 0.24f, 0.52f, true);
        public void PlayCoin()        => PlayTone("Coin", 1040f, 1560f, 0.22f, 0.42f, false);

        public void PlayElementImpact(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: PlayTone("FireImpact", 760f, 170f, 0.19f, 0.23f, true); break;
                case ElementType.Ice: PlayTone("IceImpact", 1240f, 620f, 0.2f, 0.22f, true); break;
                case ElementType.Earth: PlayTone("EarthImpact", 180f, 68f, 0.26f, 0.28f, true); break;
                case ElementType.Dark: PlayTone("DarkImpact", 320f, 78f, 0.24f, 0.24f, true); break;
            }
        }

        private bool CanPlaySfx(string key)
        {
            float cooldown = key switch
            {
                "Arrow" => 0.035f,
                "Mage" => 0.045f,
                "EnemyHit" => 0.055f,
                "EnemyDeath" => 0.06f,
                "UnitHit" => 0.08f,
                "BaseHit" => 0.12f,
                "FireImpact" => 0.12f,
                "IceImpact" => 0.12f,
                "EarthImpact" => 0.16f,
                _ => 0f
            };
            if (cooldown <= 0f) return true;
            if (nextSfxTime.TryGetValue(key, out float next) && Time.unscaledTime < next) return false;
            nextSfxTime[key] = Time.unscaledTime + cooldown;
            return true;
        }

        private void PlayTone(string key, float f0, float f1, float dur, float vol, bool addNoise)
        {
            if (IsMuted || sfxSource == null || !CanPlaySfx(key)) return;
            if (!clipCache.TryGetValue(key, out var clip))
            {
                int len = Mathf.Max(256, Mathf.RoundToInt(sampleRate * dur));
                float[] data = new float[len];
                float phase = 0f;
                float filteredNoise = 0f;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    float curve = key == "Arrow" || key == "Slash" || key == "Meteor" || key == "Stone" || key == "FireImpact" ? t * t : t;
                    float freq = Mathf.Lerp(f0, f1, curve);
                    phase += 2f * Mathf.PI * freq / sampleRate;
                    float sine = Mathf.Sin(phase);
                    float harmonics = sine * 0.58f + Mathf.Sin(phase * 2f + 0.2f) * 0.23f + Mathf.Sin(phase * 3f + 0.6f) * 0.1f;
                    float white = Random.Range(-1f, 1f);
                    filteredNoise += (white - filteredNoise) * (key == "Quake" || key == "BaseHit" ? 0.035f : 0.24f);
                    float noise = addNoise ? Mathf.Lerp(white, filteredNoise, key == "Slash" || key == "Arrow" ? 0.25f : 0.8f) : 0f;
                    float attack = Mathf.Clamp01(t * (key == "Click" || key == "Coin" ? 90f : 35f));
                    float decay = Mathf.Exp(-t * (key == "Upgrade" || key == "Mage" || key == "Coin" ? 5.2f : 8.5f));
                    float transient = Mathf.Exp(-t * (key == "Slash" || key == "Arrow" || key == "EnemyHit" || key == "UnitHit" ? 34f : 22f));
                    float sample;

                    switch (key)
                    {
                        case "Click":
                            sample = harmonics * decay;
                            break;
                        case "Coin":
                        case "IceImpact":
                        case "Mage":
                        case "Upgrade":
                        case "Horn":
                        case "Hero":
                        case "Victory":
                        case "Defeat":
                            sample = harmonics * decay + Mathf.Sin(phase * 2.51f) * decay * 0.18f;
                            break;
                        case "Arrow":
                        case "Slash":
                        case "FireImpact":
                            sample = harmonics * transient * 0.42f + noise * transient * 0.72f;
                            break;
                        case "Quake":
                        case "BaseHit":
                        case "Stone":
                        case "EnemyHit":
                        case "EnemyDeath":
                        case "UnitHit":
                        case "EarthImpact":
                        case "Meteor":
                            sample = harmonics * decay * 0.72f + noise * transient * 0.58f;
                            break;
                        case "Build":
                            sample = harmonics * decay * 0.7f + noise * transient * 0.32f;
                            break;
                        case "Sell":
                            sample = harmonics * decay * 0.75f + noise * transient * 0.2f;
                            break;
                        default:
                            sample = harmonics * decay;
                            break;
                    }

                    data[i] = Mathf.Clamp(sample * attack * 0.82f, -1f, 1f);
                }
                clip = AudioClip.Create(key, len, 1, sampleRate, false);
                clip.SetData(data, 0);
                clipCache[key] = clip;
            }
            sfxSource.PlayOneShot(clip, vol * Random.Range(0.94f, 1.06f));
        }

        private void PlayFanfare(string key, float[] notes, float noteDur)
        {
            if (IsMuted || sfxSource == null) return;
            if (!clipCache.TryGetValue(key, out var clip))
            {
                int perNote = Mathf.RoundToInt(sampleRate * noteDur);
                int len = perNote * notes.Length;
                float[] data = new float[len];
                for (int n = 0; n < notes.Length; n++)
                {
                    float freq = notes[n];
                    for (int i = 0; i < perNote; i++)
                    {
                        float t = i / (float)perNote;
                        float env = Mathf.Sin(t * Mathf.PI);
                        float s = Mathf.Sin(2f * Mathf.PI * freq * i / sampleRate) * 0.55f
                                + Mathf.Sin(2f * Mathf.PI * freq * 2f * i / sampleRate) * 0.2f;
                        data[n * perNote + i] = s * env * 0.65f;
                    }
                }
                clip = AudioClip.Create(key, len, 1, sampleRate, false);
                clip.SetData(data, 0);
                clipCache[key] = clip;
            }
            sfxSource.PlayOneShot(clip, 0.75f);
        }

    }
}
