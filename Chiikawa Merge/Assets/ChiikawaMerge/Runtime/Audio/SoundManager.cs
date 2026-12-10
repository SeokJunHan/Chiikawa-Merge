using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class SoundManager : MonoBehaviour
    {
        [SerializeField, Tooltip("BGM과 효과음 클립 목록입니다.")]
        private SoundCatalog catalog;

        [SerializeField, Tooltip("이 오브젝트에만 두는 오디오 리스너입니다. 복제본에서는 꺼 둡니다.")]
        private AudioListener listener;

        [SerializeField, Tooltip("반복 재생하는 BGM 소스입니다.")]
        private AudioSource bgmSource;

        [SerializeField, Tooltip("PlayOneShot으로 효과음을 겹쳐 재생하는 소스입니다.")]
        private AudioSource sfxSource;

        private static readonly UnityAction PlayButtonAction = PlayButton;
        private static SoundManager instance;
        private bool bgmPaused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureSources();
            listener.enabled = true;
            if (catalog == null) Debug.LogError("SoundManager에 SoundCatalog가 필요합니다.", this);
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplySavedSettings();
            BindButtons();
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }

        public static void PlayDrop()
        {
            if (instance == null) return;
            instance.PlaySfx(instance.catalog != null ? instance.catalog.DropClip : null);
        }

        public static void PlayMerge()
        {
            if (instance == null) return;
            instance.PlaySfx(instance.catalog != null ? instance.catalog.MergeClip : null);
        }

        public static void PlayButton()
        {
            if (instance == null) return;
            instance.PlaySfx(instance.catalog != null ? instance.catalog.ButtonClip : null);
        }

        public static void PlayGameOver()
        {
            if (instance == null) return;
            instance.PlaySfx(instance.catalog != null ? instance.catalog.GameOverClip : null);
        }

        public static void ApplySettings() => instance?.ApplySavedSettings();

        public static bool SelectBgm(int index)
        {
            if (instance == null || instance.catalog == null || !instance.catalog.Select(index)) return false;
            instance.PlaySelected(restart: true);
            return true;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindButtons();

        private void ApplySavedSettings()
        {
            if (bgmSource == null || sfxSource == null) EnsureSources();
            bgmSource.volume = BgmVolume;
            sfxSource.volume = 1f;
            PlaySelected(restart: false);
        }

        private void PlaySelected(bool restart)
        {
            if (bgmSource == null || catalog == null) return;
            AudioClip selected = catalog.SelectedClip;
            if (selected == null) return;

            bool sameClip = bgmSource.clip == selected;
            if (restart || !sameClip)
            {
                bgmPaused = false;
                bgmSource.clip = selected;
                if (!LocalSave.BgmEnabled) return;
                bgmSource.Play();
                return;
            }

            if (!LocalSave.BgmEnabled)
            {
                if (bgmSource.isPlaying)
                {
                    bgmSource.Pause();
                    bgmPaused = true;
                }
                return;
            }

            if (bgmPaused)
            {
                bgmSource.UnPause();
                bgmPaused = false;
                return;
            }

            if (!bgmSource.isPlaying) bgmSource.Play();
        }

        private void PlaySfx(AudioClip clip)
        {
            if (!LocalSave.SfxEnabled || clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, SfxVolume);
        }

        private void EnsureSources()
        {
            if (listener == null) listener = GetComponent<AudioListener>();
            if (listener == null) listener = gameObject.AddComponent<AudioListener>();
            if (bgmSource == null) bgmSource = gameObject.AddComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();

            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
            bgmSource.dopplerLevel = 0f;
            bgmSource.volume = BgmVolume;

            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.dopplerLevel = 0f;
            sfxSource.volume = 1f;
        }

        private float BgmVolume => catalog != null ? catalog.BgmVolume : 0.45f;
        private float SfxVolume => catalog != null ? catalog.SfxVolume : 0.8f;

        private static void BindButtons()
        {
            Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;
                button.onClick.RemoveListener(PlayButtonAction);
                button.onClick.AddListener(PlayButtonAction);
            }
        }
    }
}
