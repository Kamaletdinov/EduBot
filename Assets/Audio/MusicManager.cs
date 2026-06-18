using UnityEngine;

/// <summary>
/// Фоновая музыка, которая играет на протяжении ВСЕЙ игры (во всех сценах, по кругу).
///
/// ╔═══════════════════════════════════════════════════════════════════════════╗
/// ║  КАК ВКЛЮЧИТЬ МУЗЫКУ — нужно сделать только одно:                          ║
/// ║    положите аудиофайл (.mp3 / .ogg / .wav) в папку:                        ║
/// ║        Assets/Resources/Music/                                             ║
/// ║    и запустите игру. Больше ничего настраивать не надо —                   ║
/// ║    объект на сцену добавлять не нужно, он создаётся сам.                   ║
/// ╚═══════════════════════════════════════════════════════════════════════════╝
///
/// Рекомендуется назвать файл  BackgroundMusic  (тогда он берётся в первую очередь),
/// но подойдёт ЛЮБОЕ имя — берётся первый найденный аудиофайл в Resources/Music.
///
/// Громкость музыки управляется общим ползунком громкости в настройках
/// (он задаёт AudioListener.volume, который масштабирует всю аудиосистему).
/// </summary>
[DisallowMultipleComponent]
public class MusicManager : MonoBehaviour
{
    /// <summary>Единственный экземпляр (живёт между сценами).</summary>
    public static MusicManager Instance { get; private set; }

    [Tooltip("Необязательно: можно перетащить клип вручную. Если пусто — музыка берётся из папки Resources/Music.")]
    [SerializeField] private AudioClip musicClip;

    [Range(0f, 1f)]
    [Tooltip("Базовая громкость музыки. Поверх неё ещё работает общий ползунок громкости из настроек.")]
    [SerializeField] private float volume = 0.6f;

    [Tooltip("Имя аудиофайла в Resources/Music, который грузится в первую очередь.")]
    [SerializeField] private string preferredClipName = "BackgroundMusic";

    private AudioSource _source;

    // Автозапуск при старте игры: создаём объект сами, чтобы не добавлять его на каждую сцену вручную.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreate()
    {
        if (Instance != null) return;
        var go = new GameObject("MusicManager (auto)");
        go.AddComponent<MusicManager>();
    }

    private void Awake()
    {
        // Singleton + сохранение между сценами.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _source = GetComponent<AudioSource>();
        if (_source == null)
            _source = gameObject.AddComponent<AudioSource>();

        _source.loop = true;          // музыка по кругу
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;    // 2D-звук, слышно одинаково везде
        _source.priority = 0;         // не вытесняется другими звуками
        _source.volume = volume;

        AudioClip clip = ResolveClip();
        if (clip == null)
        {
            Debug.LogWarning(
                "[MusicManager] Аудиофайл не найден. Положите музыку в папку " +
                "Assets/Resources/Music/ (любой .mp3 / .ogg / .wav) — и она заиграет автоматически.");
            return;
        }

        _source.clip = clip;
        _source.Play();
        Debug.Log($"[MusicManager] Фоновая музыка запущена: «{clip.name}».");
    }

    /// <summary>Ищет клип: вручную заданный → по имени → любой в Resources/Music → любой в Resources.</summary>
    private AudioClip ResolveClip()
    {
        if (musicClip != null)
            return musicClip;

        if (!string.IsNullOrEmpty(preferredClipName))
        {
            var byName = Resources.Load<AudioClip>($"Music/{preferredClipName}");
            if (byName != null)
                return byName;
        }

        var inMusicFolder = Resources.LoadAll<AudioClip>("Music");
        if (inMusicFolder != null && inMusicFolder.Length > 0)
            return inMusicFolder[0];

        // Запасной вариант: любой аудиоклип в любой папке Resources.
        var anyClip = Resources.LoadAll<AudioClip>("");
        if (anyClip != null && anyClip.Length > 0)
            return anyClip[0];

        return null;
    }

    /// <summary>Сменить базовую громкость музыки во время игры (0..1).</summary>
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        if (_source != null)
            _source.volume = volume;
    }

    /// <summary>Поставить музыку на паузу / снять с паузы.</summary>
    public void SetPaused(bool paused)
    {
        if (_source == null) return;
        if (paused) _source.Pause();
        else _source.UnPause();
    }
}
