using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sistema de som do jogo. Não precisa colocar em cena: ele se cria sozinho.
//
// Uso em qualquer script:   Sound.Play("sword");
// Os arquivos ficam em Resources/Audio/Sfx e Resources/Audio/Music.
// Para trocar um som, basta substituir o arquivo (mesmo nome) ou editar a tabela abaixo.
public class Sound : MonoBehaviour
{
    public const string MenuScene = "MainMenu";

    // mesmas chaves das configurações do menu inicial
    public const string KeyMaster = "menu_volume_master";
    public const string KeyMusic = "menu_volume_music";
    public const string KeySfx = "menu_volume_sfx";

    private struct Def
    {
        public string[] files;     // varia sorteando um deles
        public float volume;
        public float pitchVariation; // 0.05 = +-5%
        public float minInterval;  // evita metralhadora de sons iguais

        public Def(float volume, float pitchVariation, float minInterval, params string[] files)
        {
            this.files = files;
            this.volume = volume;
            this.pitchVariation = pitchVariation;
            this.minInterval = minInterval;
        }
    }

    // nome -> arquivos em Resources/Audio/Sfx (sem extensão)
    private static readonly Dictionary<string, Def> Table = new Dictionary<string, Def>
    {
        // combate
        { "sword",       new Def(0.70f, 0.08f, 0.05f, "sword1", "sword2", "sword3") },
        { "fire",        new Def(0.80f, 0.04f, 0.10f, "fire") },
        { "ice",         new Def(0.80f, 0.04f, 0.10f, "ice1", "ice2") },
        { "teleport",    new Def(0.70f, 0.03f, 0.10f, "teleport") },
        { "slime_hit",   new Def(0.45f, 0.10f, 0.06f, "slime_hit1", "slime_hit2", "slime_hit3") },
        { "slime_die",   new Def(0.55f, 0.10f, 0.06f, "slime_die1", "slime_die2", "slime_die3") },
        { "player_hurt", new Def(0.90f, 0.03f, 0.15f, "player_hurt") },
        { "game_over",   new Def(1.00f, 0.00f, 0.50f, "game_over") },
        { "flask_break", new Def(0.70f, 0.08f, 0.10f, "flask_break") },

        // alquimia
        { "pickup",      new Def(0.60f, 0.10f, 0.04f, "pickup1", "pickup2", "pickup3") },
        { "upgrade",     new Def(0.80f, 0.00f, 0.20f, "upgrade") },
        { "ready",       new Def(0.45f, 0.00f, 0.20f, "ready") },

        // interface
        { "book_open",   new Def(1.00f, 0.00f, 0.10f, "book_open") },
        { "book_close",  new Def(1.00f, 0.00f, 0.10f, "book_close") },
        { "page",        new Def(0.55f, 0.06f, 0.05f, "page1", "page2", "page3") },
        { "click",       new Def(0.65f, 0.03f, 0.03f, "click") },
        { "hover",       new Def(0.30f, 0.03f, 0.04f, "hover") },
        { "start",       new Def(0.80f, 0.00f, 0.30f, "start") },

        // movimento
        { "step",        new Def(0.22f, 0.12f, 0.08f, "step1", "step2", "step3", "step4") },
    };

    // nome -> arquivo em Resources/Audio/Music, e volume base
    private static readonly Dictionary<string, float> Music = new Dictionary<string, float>
    {
        { "music_menu", 0.55f },
        { "music_game", 0.45f },
        { "music_intense", 0.45f },
    };

    private const float IntenseAfterSeconds = 240f; // depois de 4 min sobrevivendo, entra a música mais agitada
    private const float MusicFade = 1.6f;
    private const int PoolSize = 12;

    private static Sound instance;

    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    private AudioSource[] pool;
    private int poolIndex;

    private AudioSource musicA;
    private AudioSource musicB;
    private AudioSource currentMusic;
    private string currentMusicName;
    private float currentMusicGain;
    private Coroutine fadeRoutine;

    public static float MasterVolume => PlayerPrefs.GetFloat(KeyMaster, 1f);
    public static float MusicVolume => PlayerPrefs.GetFloat(KeyMusic, 0.8f);
    public static float SfxVolume => PlayerPrefs.GetFloat(KeySfx, 0.8f);

    // ---------- API ----------
    public static void Play(string name, float volumeScale = 1f)
    {
        if (string.IsNullOrEmpty(name)) return;
        Ensure();
        instance.PlaySfx(name, volumeScale);
    }

    // toca depois de um atraso (usa tempo real, funciona com o jogo pausado)
    public static void PlayLater(string name, float delay, float volumeScale = 1f)
    {
        Ensure();
        instance.StartCoroutine(instance.PlayAfter(name, delay, volumeScale));
    }

    // abrir o livro: capa abrindo + folhas virando + brilho magico, no ritmo da animacao
    public static void PlayBookOpen()
    {
        Play("book_open");
        PlayLater("page", 0.30f, 1.3f);
        PlayLater("page", 0.62f, 1.3f);
        PlayLater("page", 0.95f, 1.3f);
        PlayLater("ready", 0.55f, 1.4f);
    }

    public static void PlayBookClose()
    {
        Play("page", 1.3f);
        PlayLater("book_close", 0.25f);
    }

    public static void PlayMusic(string name)
    {
        Ensure();
        instance.StartMusic(name);
    }

    public static void StopMusic(float fade = 1.5f)
    {
        if (instance == null) return;
        instance.StartMusic(null, fade);
    }

    // chamar quando mexer nos sliders de volume
    public static void ApplyVolumes()
    {
        AudioListener.volume = MasterVolume;
        if (instance != null && instance.currentMusic != null && instance.fadeRoutine == null)
            instance.currentMusic.volume = MusicVolume * instance.currentMusicGain;
    }

    // ---------- criação automática ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        Ensure();
        instance.OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void Ensure()
    {
        if (instance != null) return;

        GameObject go = new GameObject("Sound");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Sound>();
        instance.Init();
    }

    private void Init()
    {
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
            pool[i] = NewSource("Sfx" + i, false);

        musicA = NewSource("MusicA", true);
        musicB = NewSource("MusicB", true);

        AudioListener.volume = MasterVolume;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private AudioSource NewSource(string name, bool loop)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f; // 2D
        return source;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;

        if (scene.name == MenuScene)
        {
            StartMusic("music_menu");
        }
        else
        {
            StartMusic("music_game");
            PauseMenu.CreateFor(scene);
        }
    }

    private void Update()
    {
        // quanto mais tempo sobrevivendo, mais agitada a música
        if (SceneManager.GetActiveScene().name == MenuScene) return;

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.SurvivalTime > IntenseAfterSeconds && currentMusicName == "music_game")
            StartMusic("music_intense");
    }

    // ---------- efeitos ----------
    private IEnumerator PlayAfter(string name, float delay, float volumeScale)
    {
        yield return new WaitForSecondsRealtime(delay);
        PlaySfx(name, volumeScale);
    }

    private void PlaySfx(string name, float volumeScale)
    {
        if (!Table.TryGetValue(name, out Def def))
        {
            Debug.LogWarning("Sound: som desconhecido '" + name + "'.");
            return;
        }

        float now = Time.unscaledTime;
        if (def.minInterval > 0f && lastPlayed.TryGetValue(name, out float last) && now - last < def.minInterval)
            return;
        lastPlayed[name] = now;

        AudioClip clip = LoadClip("Audio/Sfx/" + def.files[Random.Range(0, def.files.Length)]);
        if (clip == null) return;

        AudioSource source = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;

        source.pitch = 1f + Random.Range(-def.pitchVariation, def.pitchVariation);
        source.volume = Mathf.Clamp01(def.volume * volumeScale * SfxVolume);
        source.clip = clip;
        source.Play();
    }

    private AudioClip LoadClip(string path)
    {
        if (clipCache.TryGetValue(path, out AudioClip cached))
            return cached;

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip == null)
            Debug.LogWarning("Sound: não achei Resources/" + path);

        clipCache[path] = clip;
        return clip;
    }

    // ---------- música ----------
    private void StartMusic(string name, float fade = MusicFade)
    {
        if (name == currentMusicName && currentMusic != null && currentMusic.isPlaying)
            return;

        AudioClip clip = null;
        float gain = 0f;

        if (name != null)
        {
            if (!Music.TryGetValue(name, out gain)) { Debug.LogWarning("Sound: música desconhecida '" + name + "'."); return; }
            clip = LoadClip("Audio/Music/" + name);
            if (clip == null) return;
        }

        currentMusicName = name;

        AudioSource from = currentMusic;
        AudioSource to = null;

        if (clip != null)
        {
            to = (from == musicA) ? musicB : musicA;
            to.clip = clip;
            to.volume = 0f;
            to.Play();
        }

        currentMusic = to;
        currentMusicGain = gain;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(from, to, gain, fade));
    }

    private IEnumerator Crossfade(AudioSource from, AudioSource to, float gain, float duration)
    {
        float fromStart = from != null ? from.volume : 0f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));

            if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
            if (to != null) to.volume = Mathf.Lerp(0f, MusicVolume * gain, k);
            yield return null;
        }

        if (from != null) { from.Stop(); from.volume = 0f; }
        if (to != null) to.volume = MusicVolume * gain;

        // o AudioSource.Stop acima pode ter parado o que acabou de virar atual (se a troca foi A->A); garante o play
        if (to != null && !to.isPlaying) to.Play();
        fadeRoutine = null;
    }
}
