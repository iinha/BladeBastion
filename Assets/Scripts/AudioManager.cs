using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Serializable]
    public class Sound
    {
        public string key;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchRandom = 0f;
        public float minInterval = 0.05f;
        public bool muteAtNight;
        [NonSerialized] public float lastPlayTime = -999f;
    }

    const string ResourcePath = "AudioManager";
    const string MusicKey = "MusicVolume", SfxKey = "SfxVolume";
    static AudioManager instance;
    static bool quitting;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                var prefab = Resources.Load<AudioManager>(ResourcePath);
                if (prefab != null) Instantiate(prefab).name = "AudioManager";
                else new GameObject("AudioManager").AddComponent<AudioManager>();
            }
            return instance;
        }
    }

    [Header("Âm lượng")]
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("Nhạc nền")]
    public string startBgm = "inn";
    public float bgmFadeTime = 1f;
    public List<Sound> bgms = new List<Sound>();

    [Header("Hiệu ứng")]
    public int sfxChannels = 12;
    public List<Sound> sfxs = new List<Sound>();

    readonly Dictionary<string, Sound> bgmMap = new Dictionary<string, Sound>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Sound> sfxMap = new Dictionary<string, Sound>(StringComparer.OrdinalIgnoreCase);
    AudioSource bgmSource;
    AudioSource[] sfxSources;
    int nextChannel;
    Sound currentBgm;
    Coroutine fadeRoutine;

    public string CurrentBgmKey => currentBgm?.key;
    public bool IsNight { get; private set; }

    public void SetNight(bool night) => IsNight = night;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        quitting = false;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxKey, sfxVolume);

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;

        sfxSources = new AudioSource[Mathf.Max(1, sfxChannels)];
        for (int i = 0; i < sfxSources.Length; i++)
        {
            sfxSources[i] = gameObject.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
        }

        BuildMap(bgms, bgmMap);
        BuildMap(sfxs, sfxMap);
    }

    void Start()
    {
        if (instance != this) return;
        if (currentBgm == null && !string.IsNullOrEmpty(startBgm)) ChangeBgm(startBgm);
    }

    void OnApplicationQuit() => quitting = true;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void OnValidate()
    {
        if (Application.isPlaying && bgmSource != null && fadeRoutine == null && currentBgm != null)
            bgmSource.volume = BgmTargetVolume();
    }

    static void BuildMap(List<Sound> list, Dictionary<string, Sound> map)
    {
        map.Clear();
        foreach (var s in list)
        {
            if (s == null || string.IsNullOrEmpty(s.key)) continue;
            if (map.ContainsKey(s.key)) Debug.LogWarning($"[AudioManager] Trùng key '{s.key}', bỏ qua bản sau.");
            else map.Add(s.key, s);
        }
    }

    static AudioClip PickClip(Sound s)
    {
        if (s.clips == null || s.clips.Length == 0) return null;
        return s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
    }

    public void PlaySound(string key) => PlaySound(key, 1f);

    public void PlaySound(string key, float volumeScale)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (!sfxMap.TryGetValue(key, out var s))
        {
            Debug.LogWarning($"[AudioManager] Không tìm thấy SFX '{key}'.");
            return;
        }
        if (IsNight && s.muteAtNight) return;
        if (Time.unscaledTime - s.lastPlayTime < s.minInterval) return;

        var clip = PickClip(s);
        if (clip == null) return;
        s.lastPlayTime = Time.unscaledTime;

        var src = GetFreeChannel();
        src.clip = clip;
        src.volume = s.volume * sfxVolume * volumeScale;
        src.pitch = 1f + UnityEngine.Random.Range(-s.pitchRandom, s.pitchRandom);
        src.Play();
    }

    AudioSource GetFreeChannel()
    {
        for (int i = 0; i < sfxSources.Length; i++)
        {
            var src = sfxSources[(nextChannel + i) % sfxSources.Length];
            if (!src.isPlaying) return src;
        }
        var oldest = sfxSources[nextChannel];
        nextChannel = (nextChannel + 1) % sfxSources.Length;
        return oldest;
    }

    public void ChangeBgm(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (!bgmMap.TryGetValue(key, out var s))
        {
            Debug.LogWarning($"[AudioManager] Không tìm thấy BGM '{key}'.");
            return;
        }
        if (currentBgm == s && bgmSource.isPlaying) return;

        currentBgm = s;
        StartFade(PickClip(s));
    }

    public void StopBgm()
    {
        currentBgm = null;
        StartFade(null);
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, musicVolume);
        if (fadeRoutine == null && currentBgm != null) bgmSource.volume = BgmTargetVolume();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, sfxVolume);
    }

    float BgmTargetVolume() => currentBgm != null ? currentBgm.volume * musicVolume : 0f;

    void StartFade(AudioClip next)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeTo(next));
    }

    IEnumerator FadeTo(AudioClip next)
    {
        float half = Mathf.Max(0f, bgmFadeTime) * 0.5f;

        if (bgmSource.isPlaying && half > 0f)
        {
            float from = bgmSource.volume;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                bgmSource.volume = Mathf.Lerp(from, 0f, t / half);
                yield return null;
            }
        }
        bgmSource.Stop();

        if (next != null)
        {
            bgmSource.clip = next;
            bgmSource.volume = 0f;
            bgmSource.Play();
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                bgmSource.volume = Mathf.Lerp(0f, BgmTargetVolume(), t / half);
                yield return null;
            }
            bgmSource.volume = BgmTargetVolume();
        }
        fadeRoutine = null;
    }
}
