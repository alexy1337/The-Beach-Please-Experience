using UnityEngine;

// Asculta muzica de pe o scena (sunetul din StageSetlist) si spune luminilor
// cat de tare e, cat bas are si cand vine beat-ul.
// Fara muzica (de exemplu fara StageSetlist) bate singur un tempo de 120 BPM, ca luminile sa mearga oricum.
[DefaultExecutionOrder(-50)]
public class StageMusic : MonoBehaviour
{
    public StageSetlist setlist;

    [Tooltip("Cat trebuie sa sara basul peste media lui ca sa conteze ca beat. Mai mic = mai multe beat-uri.")]
    [Range(1.05f, 2f)] public float beatSensitivity = 1.3f;
    [Tooltip("Pauza minima intre doua beat-uri (secunde).")]
    public float minBeatInterval = 0.3f;

    public float Level { get; private set; }     // 0..1, cat de tare e acum
    public float Bass { get; private set; }      // 0..1, cat bas e acum
    public float Energy { get; private set; }    // 0..1, media pe cateva secunde
    public float BeatPulse { get; private set; } // 1 pe beat, apoi scade repede
    public bool Beat { get; private set; }       // adevarat doar in cadrul cu beat
    public int BeatCount { get; private set; }
    public bool HasMusic { get; private set; }

    const int N = 512;
    readonly float[] spectrum = new float[N];
    readonly float[] samples = new float[N];
    AudioSource source;
    AudioListener listener;
    AnimationCurve rolloff;
    float levelSmooth, bassSmooth, bassAvg, levelPeak = 0.05f, bassPeak = 0.0005f, lastBeat = -10f, silentTime = 10f;

    void Update()
    {
        float dt = Time.deltaTime;
        Beat = false;

        if (source == null && setlist != null && setlist.mainScreen != null)
            source = setlist.mainScreen.GetTargetAudioSource(0);

        if (setlist == null)
        {
            FakeTempo(dt);
            return;
        }

        float rawLevel = 0f, rawBass = 0f;
        if (source != null)
        {
            float gain = DistanceGain();
            source.GetOutputData(samples, 0);
            float sum = 0f;
            for (int i = 0; i < N; i++) sum += samples[i] * samples[i];
            rawLevel = Mathf.Sqrt(sum / N);

            source.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            float binHz = AudioSettings.outputSampleRate * 0.5f / N;
            int lo = Mathf.Max(1, Mathf.FloorToInt(40f / binHz));
            int hi = Mathf.Max(lo + 1, Mathf.CeilToInt(160f / binHz));
            for (int i = lo; i <= hi; i++) rawBass += spectrum[i];

            // Unity da sunetul deja atenuat cu distanta; il aducem inapoi la nivelul de langa scena.
            rawLevel /= gain;
            rawBass /= gain;
        }

        silentTime = rawLevel < 0.002f ? silentTime + dt : 0f;
        HasMusic = silentTime < 0.5f;

        // Normalizare: comparam cu varful recent (netezit, ca un singur pocnet sa nu-l urce),
        // care scade incet. Asa si piesele mai incete misca luminile.
        levelSmooth = Mathf.Lerp(levelSmooth, rawLevel, 1f - Mathf.Exp(-dt * 10f));
        bassSmooth = Mathf.Lerp(bassSmooth, rawBass, 1f - Mathf.Exp(-dt * 20f));
        levelPeak = Mathf.Max(levelSmooth, levelPeak - levelPeak * 0.05f * dt, 0.02f);
        bassPeak = Mathf.Max(bassSmooth, bassPeak - bassPeak * 0.05f * dt, 0.0005f);

        Level = Mathf.Clamp01(levelSmooth / levelPeak * 1.15f);
        Bass = Mathf.Clamp01(bassSmooth / bassPeak * 1.15f);
        float bass = Mathf.Clamp01(rawBass / bassPeak);
        Energy = Mathf.Lerp(Energy, Level, 1f - Mathf.Exp(-dt * 0.4f));

        bool beat = HasMusic
            && rawBass > bassAvg * beatSensitivity
            && bass > 0.35f
            && Time.time - lastBeat > minBeatInterval;
        bassAvg = Mathf.Lerp(bassAvg, rawBass, 1f - Mathf.Exp(-dt * 3f));

        if (beat) OnBeat();
        else BeatPulse = Mathf.Max(0f, BeatPulse - dt * 5f);
    }

    // Cat din volum ajunge la jucator, dupa distanta (0..1).
    float DistanceGain()
    {
        if (listener == null) listener = FindAnyObjectByType<AudioListener>();
        if (rolloff == null || rolloff.length == 0)
            rolloff = source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
        float gain = source.volume;
        if (listener != null && source.rolloffMode == AudioRolloffMode.Custom && rolloff.length > 0)
        {
            float d = Vector3.Distance(listener.transform.position, source.transform.position);
            gain *= rolloff.Evaluate(Mathf.Clamp01(d / Mathf.Max(0.01f, source.maxDistance)));
        }
        return Mathf.Max(gain, 1e-4f);
    }

    void OnBeat()
    {
        Beat = true;
        BeatCount++;
        lastBeat = Time.time;
        BeatPulse = 1f;
    }

    void FakeTempo(float dt)
    {
        HasMusic = true;
        Level = Bass = Energy = 0.5f;
        if (Time.time - lastBeat >= 0.5f) OnBeat();
        else BeatPulse = Mathf.Max(0f, BeatPulse - dt * 5f);
    }
}
