using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public const string VolumePrefsKey = "MusicVolume";
    public const string MusicResourcePath = "Audio/derevnja-durakov-soundtrack-kalambur";
    public const float DefaultVolume = 0.6f;

    [Range(0f, 1f)]
    public float musicVolume = DefaultVolume;

    private AudioSource source;

    // создаём один объект на всю игру, он переживает смену сцен
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("AudioManager");
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        AudioClip clip = Resources.Load<AudioClip>(MusicResourcePath);
        if (clip == null) {
            Debug.LogError("[AudioManager] нет файла музыки Resources/" + MusicResourcePath + ".mp3");
            return;
        }
        source.clip = clip;

        musicVolume = PlayerPrefs.GetFloat(VolumePrefsKey, DefaultVolume);
        source.volume = musicVolume;
        source.Play();
    }

    public void SetVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (source != null) source.volume = musicVolume;
        PlayerPrefs.SetFloat(VolumePrefsKey, musicVolume);
        PlayerPrefs.Save();
    }
}
