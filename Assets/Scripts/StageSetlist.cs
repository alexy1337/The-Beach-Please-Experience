using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

// Un artist pe scena, care isi canta setlistul piesa cu piesa.
// Se pune pe radacina unei scene (StageA, StageB, Stage_Ring_StageC).
//
// Un singur VideoPlayer (ecranul principal) decodeaza clipul si scoate sunetul 3D.
// Celelalte ecrane ale scenei copiaza imaginea lui in fiecare cadru, deci raman
// sincronizate si Quest-ul decodeaza un singur video pe scena, nu 13.
[DefaultExecutionOrder(-100)]
public class StageSetlist : MonoBehaviour
{
    [Tooltip("Cine canta pe scena asta.")]
    public ArtistSetlist artist;

    [Tooltip("Ecranul care decodeaza clipul si scoate sunetul. Gol = il alege singur " +
             "(cel care are deja AudioSource, altfel cel mai mare ecran).")]
    public VideoPlayer mainScreen;

    [Tooltip("Piesele intra in ordine amestecata. Cand se termina setlistul, se reia.")]
    public bool shuffle = false;

    [Tooltip("Secunde de liniste intre piese.")]
    public float pauseBetweenSongs = 2f;

    [Header("Sunet 3D")]
    [Tooltip("Pana la distanta asta (m) sunetul e la volum maxim.")]
    public float fullVolumeDistance = 15f;
    [Tooltip("De la distanta asta (m) nu se mai aude nimic.")]
    public float silentDistance = 60f;
    [Range(0f, 1f)] public float volume = 1f;

    // Volumul de la silentDistance incolo (aproximativ -50 dB, nu se aude).
    public const float FarVolume = 0.003f;

    readonly List<RenderTexture> mirrors = new List<RenderTexture>();
    readonly List<int> order = new List<int>();
    AudioSource speaker;
    int position = -1;
    long lastFrame = -1;
    bool betweenSongs;

    void Awake()
    {
        var players = GetComponentsInChildren<VideoPlayer>(true);
        if (mainScreen == null) mainScreen = PickMainScreen(players);
        if (mainScreen == null)
        {
            Debug.LogWarning($"{name}: nu am gasit niciun ecran (VideoPlayer).", this);
            enabled = false;
            return;
        }

        // Celelalte ecrane nu mai decodeaza nimic: primesc imaginea de la ecranul principal.
        foreach (var vp in players)
        {
            if (vp == mainScreen) continue;
            vp.playOnAwake = false;
            vp.Stop();
            vp.enabled = false;
            if (vp.targetTexture != null && vp.targetTexture != mainScreen.targetTexture)
                mirrors.Add(vp.targetTexture);
        }

        mainScreen.playOnAwake = false;
        mainScreen.Stop();
        mainScreen.isLooping = false;
        mainScreen.source = VideoSource.VideoClip;
        mainScreen.loopPointReached += OnSongEnded;
        mainScreen.errorReceived += (vp, msg) =>
        {
            Debug.LogWarning($"{name}: nu pot reda {vp.clip?.name}: {msg}", this);
            OnSongEnded(vp);
        };

        SetUpSpeaker();
    }

    void Start()
    {
        if (artist == null || artist.songs.Count == 0)
        {
            Debug.LogWarning($"{name}: setlistul e gol.", this);
            return;
        }
        BuildOrder();
        PlayNext();
    }

    static VideoPlayer PickMainScreen(VideoPlayer[] players)
    {
        VideoPlayer best = null;
        int bestArea = -1;
        foreach (var vp in players)
        {
            if (vp.audioOutputMode == VideoAudioOutputMode.AudioSource && vp.GetTargetAudioSource(0) != null)
                return vp;
            int area = vp.targetTexture != null ? vp.targetTexture.width * vp.targetTexture.height : 0;
            if (area > bestArea) { best = vp; bestArea = area; }
        }
        return best;
    }

    void SetUpSpeaker()
    {
        speaker = mainScreen.GetTargetAudioSource(0);
        if (speaker == null) speaker = mainScreen.GetComponent<AudioSource>();
        if (speaker == null) speaker = mainScreen.gameObject.AddComponent<AudioSource>();

        speaker.playOnAwake = false;
        speaker.loop = false;
        speaker.spatialBlend = 1f;
        speaker.minDistance = fullVolumeDistance;
        speaker.maxDistance = silentDistance;
        // Volum plin pana la fullVolumeDistance, apoi scade liniar pana la silentDistance.
        // Nu ajunge chiar la zero (FarVolume nu se aude): Unity opreste de tot sursele mute,
        // iar luminile (StageMusic) trebuie sa "auda" muzica si de departe.
        float knee = Mathf.Clamp01(fullVolumeDistance / Mathf.Max(0.01f, silentDistance));
        float slope = (FarVolume - 1f) / Mathf.Max(0.001f, 1f - knee);
        speaker.rolloffMode = AudioRolloffMode.Custom;
        speaker.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
            new Keyframe(0f, 1f, 0f, 0f),
            new Keyframe(knee, 1f, 0f, slope),
            new Keyframe(1f, FarVolume, slope, 0f)));
        speaker.dopplerLevel = 0f;
        speaker.spread = 60f;
        speaker.volume = volume;

        mainScreen.audioOutputMode = VideoAudioOutputMode.AudioSource;
        mainScreen.controlledAudioTrackCount = 1;
        mainScreen.EnableAudioTrack(0, true);
        mainScreen.SetTargetAudioSource(0, speaker);
    }

    void BuildOrder()
    {
        order.Clear();
        for (int i = 0; i < artist.songs.Count; i++)
            if (artist.songs[i] != null) order.Add(i);

        if (shuffle)
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        position = -1;
    }

    void PlayNext()
    {
        if (order.Count == 0) return;
        position++;
        if (position >= order.Count) BuildOrder();
        if (position < 0) position = 0;

        betweenSongs = false;
        lastFrame = -1;
        mainScreen.clip = artist.songs[order[position]];
        mainScreen.Play();
    }

    void OnSongEnded(VideoPlayer vp)
    {
        if (betweenSongs) return;
        betweenSongs = true;
        StartCoroutine(PauseThenNext());
    }

    IEnumerator PauseThenNext()
    {
        mainScreen.Stop();
        ClearScreens();
        yield return new WaitForSeconds(pauseBetweenSongs);
        PlayNext();
    }

    void ClearScreens()
    {
        var old = RenderTexture.active;
        foreach (var rt in mirrors) { RenderTexture.active = rt; GL.Clear(true, true, Color.black); }
        if (mainScreen.targetTexture != null)
        {
            RenderTexture.active = mainScreen.targetTexture;
            GL.Clear(true, true, Color.black);
        }
        RenderTexture.active = old;
    }

    void LateUpdate()
    {
        if (betweenSongs || mirrors.Count == 0 || !mainScreen.isPlaying) return;
        Texture src = mainScreen.texture != null ? mainScreen.texture : mainScreen.targetTexture;
        if (src == null || mainScreen.frame == lastFrame) return;
        lastFrame = mainScreen.frame;
        foreach (var rt in mirrors) Graphics.Blit(src, rt);
    }

    void OnDestroy()
    {
        if (mainScreen != null) mainScreen.loopPointReached -= OnSongEnded;
    }
}
