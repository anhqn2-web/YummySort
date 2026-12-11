using UnityEngine;
using FMODUnity;
using FMOD.Studio;

namespace YummySort.Managers
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Background Music (FMOD)")]
        [SerializeField] private EventReference mainBgmEvent;

        [Header("UI & Gameplay SFX (FMOD)")]
        [SerializeField] private EventReference buttonClickEvent;
        [SerializeField] private EventReference pickFoodEvent;
        [SerializeField] private EventReference dropFoodEvent;
        [SerializeField] private EventReference invalidMoveEvent;
        [SerializeField] private EventReference tripleMatchEvent;
        [SerializeField] private EventReference boosterWandEvent;
        [SerializeField] private EventReference boosterHammerEvent;
        [SerializeField] private EventReference winEvent;
        [SerializeField] private EventReference loseEvent;

        [Header("Mixer Buses")]
        [SerializeField] private string musicBusPath = "bus:/Music";
        [SerializeField] private string sfxBusPath = "bus:/SFX";

        private const string MUSIC_KEY = "Setting_Music";
        private const string SFX_KEY = "Setting_Sound";
        private EventInstance _bgmInstance;
        private Bus _musicBus;
        private Bus _sfxBus;
        private bool _busesInitialized;

        public bool IsMusicEnabled { get; private set; }
        public bool IsSFXEnabled { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitBuses();
            LoadSettings();
        }

        private void Start()
        {
            StartBGM();
        }

        private void InitBuses()
        {
            try
            {
                if (!string.IsNullOrEmpty(musicBusPath))
                    _musicBus = RuntimeManager.GetBus(musicBusPath);
                if (!string.IsNullOrEmpty(sfxBusPath))
                    _sfxBus = RuntimeManager.GetBus(sfxBusPath);
                _busesInitialized = true;
            }
            catch (BusNotFoundException e)
            {
                Debug.LogWarning($"[AudioManager] Chưa tìm thấy Bus trong FMOD Bank: {e.Message}");
            }
        }

        private void LoadSettings()
        {
            IsMusicEnabled = PlayerPrefs.GetInt(MUSIC_KEY, 1) == 1;
            IsSFXEnabled = PlayerPrefs.GetInt(SFX_KEY, 1) == 1;

            ApplyBusStates();
        }

        private void ApplyBusStates()
        {
            if (!_busesInitialized) return;

            if (_musicBus.isValid()) _musicBus.setMute(!IsMusicEnabled);
            if (_sfxBus.isValid()) _sfxBus.setMute(!IsSFXEnabled);
        }

        public void SetMusicEnabled(bool enabled)
        {
            IsMusicEnabled = enabled;
            PlayerPrefs.SetInt(MUSIC_KEY, enabled ? 1 : 0);
            PlayerPrefs.Save();

            if (_busesInitialized && _musicBus.isValid())
                _musicBus.setMute(!enabled);
        }

        public void SetSFXEnabled(bool enabled)
        {
            IsSFXEnabled = enabled;
            PlayerPrefs.SetInt(SFX_KEY, enabled ? 1 : 0);
            PlayerPrefs.Save();

            if (_busesInitialized && _sfxBus.isValid())
                _sfxBus.setMute(!enabled);
        }

        public void StartBGM()
        {
            if (mainBgmEvent.IsNull) return;

            if (_bgmInstance.isValid())
            {
                _bgmInstance.getPlaybackState(out PLAYBACK_STATE state);
                if (state == PLAYBACK_STATE.PLAYING) return;
            }
            else
            {
                _bgmInstance = RuntimeManager.CreateInstance(mainBgmEvent);
            }

            _bgmInstance.start();
        }

        public void PlayOneShot(EventReference eventRef)
        {
            if (!IsSFXEnabled || eventRef.IsNull) return;
            RuntimeManager.PlayOneShot(eventRef);
        }

        public void PlayButtonClick() => PlayOneShot(buttonClickEvent);
        public void PlayPickFood() => PlayOneShot(pickFoodEvent);
        public void PlayDropFood() => PlayOneShot(dropFoodEvent);
        public void PlayInvalidMove() => PlayOneShot(invalidMoveEvent);

        public void PlayTripleMatch(int comboCount = 0)
        {
            if (!IsSFXEnabled || tripleMatchEvent.IsNull) return;

            EventInstance instance = RuntimeManager.CreateInstance(tripleMatchEvent);
            instance.setParameterByName("Combo", comboCount);
            instance.start();
            instance.release();
        }

        public void PlayBoosterWand() => PlayOneShot(boosterWandEvent);
        public void PlayBoosterHammer() => PlayOneShot(boosterHammerEvent);
        public void PlayWin() => PlayOneShot(winEvent);
        public void PlayLose() => PlayOneShot(loseEvent);

        private void OnDestroy()
        {
            if (_bgmInstance.isValid())
            {
                _bgmInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                _bgmInstance.release();
            }
        }
    }
}