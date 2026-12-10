using UnityEngine;

namespace YummySort.Managers
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string SOUND_KEY = "Setting_Sound";
        private const string MUSIC_KEY = "Setting_Music";
        private const string VIBRATE_KEY = "Setting_Vibrate";

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Clips")]
        [SerializeField] private AudioClip buttonClickClip;

        private bool _soundEnabled;
        private bool _musicEnabled;
        private bool _vibrateEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("AudioManager");
            Instance = go.AddComponent<AudioManager>();
            
            GameObject musicGo = new GameObject("MusicSource");
            musicGo.transform.SetParent(go.transform);
            Instance.musicSource = musicGo.AddComponent<AudioSource>();
            Instance.musicSource.loop = true;

            GameObject sfxGo = new GameObject("SFXSource");
            sfxGo.transform.SetParent(go.transform);
            Instance.sfxSource = sfxGo.AddComponent<AudioSource>();
            Instance.sfxSource.playOnAwake = false;

            DontDestroyOnLoad(go);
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
            LoadSettings();
        }

        private void LoadSettings()
        {
            _soundEnabled = PlayerPrefs.GetInt(SOUND_KEY, 1) == 1;
            _musicEnabled = PlayerPrefs.GetInt(MUSIC_KEY, 1) == 1;
            _vibrateEnabled = PlayerPrefs.GetInt(VIBRATE_KEY, 1) == 1;

            ApplyMusic();
        }

        public void SetSound(bool enabled)
        {
            _soundEnabled = enabled;
            PlayerPrefs.SetInt(SOUND_KEY, _soundEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void SetMusic(bool enabled)
        {
            _musicEnabled = enabled;
            PlayerPrefs.SetInt(MUSIC_KEY, _musicEnabled ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMusic();
        }

        public void SetVibrate(bool enabled)
        {
            _vibrateEnabled = enabled;
            PlayerPrefs.SetInt(VIBRATE_KEY, _vibrateEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyMusic()
        {
            if (musicSource != null)
            {
                musicSource.mute = !_musicEnabled;
                if (_musicEnabled && !musicSource.isPlaying && musicSource.clip != null)
                {
                    musicSource.Play();
                }
            }
        }

        public void PlayButtonClick()
        {
            if (buttonClickClip != null)
            {
                PlaySFX(buttonClickClip);
            }
        }

        public void PlaySFX(AudioClip clip)
        {
            if (_soundEnabled && sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        public void TriggerVibrate()
        {
            if (_vibrateEnabled)
            {
#if UNITY_ANDROID || UNITY_IOS
                Handheld.Vibrate();
#endif
            }
        }
    }
}
