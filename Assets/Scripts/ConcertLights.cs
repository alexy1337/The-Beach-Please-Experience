using System;
using System.Collections.Generic;
using UnityEngine;

// Show-ul de lumini al unei scene: moving heads, lasere, stroboscoape, blindere
// si lumina de pe public. Totul reactioneaza la StageMusic (volum, bas, beat).
// Obiectele sunt create de meniul Beach Please > Build Concert Lights.
//
// Pe Quest nu folosim lumini reale: fasciculele sunt conuri aditive (ConcertBeam),
// iar petele de lumina sunt quad-uri aditive (ConcertGlow).
public class ConcertLights : MonoBehaviour
{
    [Serializable]
    public class MovingHead
    {
        public Transform pan, tilt, beam;
        public Renderer beamRenderer, lens, pool;
        [Tooltip("Pozitia pe scena, de la -1 (stanga) la 1 (dreapta).")]
        public float slot;
        [Tooltip("Proiector pus jos, pe podea: bate in sus, peste public.")]
        public bool floor;
        [NonSerialized] public float panNow, tiltNow;
        [NonSerialized] public Color colorNow;
    }

    [Serializable]
    public class LaserEmitter
    {
        public Transform pivot;
        public List<Transform> beams = new List<Transform>();
        public Renderer flare;
        public float slot;
    }

    [Serializable]
    public class Strobe
    {
        public Renderer panel, flare;
    }

    public StageMusic music;

    [Header("Culori")]
    public Color[] palette = { Color.white };
    public Color strobeColor = Color.white;
    public Color blinderColor = new Color(1f, 0.75f, 0.45f);

    [Header("Luminozitate")]
    [Range(0f, 3f)] public float beamBrightness = 1f;
    [Range(0f, 3f)] public float poolBrightness = 1f;
    [Range(0f, 3f)] public float laserBrightness = 1f;
    [Range(0f, 3f)] public float washBrightness = 1f;
    [Tooltip("Opreste flash-urile (stroboscoape si blindere), pentru cine e sensibil la lumini care palpaie.")]
    public bool flashes = true;

    [Header("Fascicule")]
    [Tooltip("Jumatate din deschiderea fasciculului, in grade.")]
    public float beamAngle = 3.5f;
    public float beamLength = 50f;
    public float laserLength = 60f;
    [Tooltip("Inaltimea pamantului unde cad petele de lumina.")]
    public float groundY = 0f;

    [Header("Corpuri de iluminat")]
    public List<MovingHead> heads = new List<MovingHead>();
    public List<LaserEmitter> lasers = new List<LaserEmitter>();
    public List<Strobe> strobes = new List<Strobe>();
    public List<Renderer> blinders = new List<Renderer>();
    public List<Renderer> washes = new List<Renderer>();

    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    static readonly int CutId = Shader.PropertyToID("_Cut");
    const int PatternCount = 6;

    MaterialPropertyBlock block;
    float phase, blend = 1f, patternTimer, strobeFlash, blinderFlash, burstUntil, burstCooldown, laserFade;
    int pattern, previousPattern, scheme, laserMode, beatsInPattern;

    void Awake() => block = new MaterialPropertyBlock();

    void Start()
    {
        foreach (var h in heads) h.colorNow = palette[0];
        float laserR = Mathf.Tan(0.2f * Mathf.Deg2Rad) * laserLength;
        foreach (var e in lasers)
            foreach (var b in e.beams)
                b.localScale = new Vector3(laserR, laserR, laserLength);
        pattern = UnityEngine.Random.Range(0, PatternCount);
        previousPattern = pattern;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float level = music != null ? music.Level : 0.4f;
        float bass = music != null ? music.Bass : 0.4f;
        float energy = music != null ? music.Energy : 0.4f;
        float pulse = music != null ? music.BeatPulse : 0f;
        bool beat = music != null && music.Beat;
        int beatCount = music != null ? music.BeatCount : 0;
        bool hasMusic = music == null || music.HasMusic;

        // Miscarea e mai rapida cand muzica e mai tare.
        phase += dt * (0.25f + 1.1f * level + 0.4f * energy);

        patternTimer += dt;
        if (beat)
        {
            beatsInPattern++;
            if (beatsInPattern >= 16) NextPattern();
            if (beatCount % 8 == 0) scheme = (scheme + 1) % 4;
            if (beatCount % 8 == 0) laserMode = (laserMode + 1) % 4;
        }
        if (patternTimer > 14f) NextPattern();
        blend = Mathf.Clamp01(blend + dt / 1.5f);

        UpdateFlashes(dt, level, energy, beat, beatCount, hasMusic);
        UpdateHeads(dt, level, energy, pulse, beatCount);
        UpdateLasers(dt, energy, pulse, hasMusic);
        UpdateWashes(bass);
    }

    void NextPattern()
    {
        previousPattern = pattern;
        pattern = (pattern + 1 + UnityEngine.Random.Range(0, PatternCount - 1)) % PatternCount;
        blend = 0f;
        beatsInPattern = 0;
        patternTimer = 0f;
    }

    // Unghiurile (pan, tilt) pentru un proiector, dupa model. Tilt pozitiv = in jos.
    static Vector2 Pattern(int p, float slot, float t)
    {
        switch (p)
        {
            case 0: // evantai
                return new Vector2(slot * 38f + Mathf.Sin(t * 0.7f) * 6f, 32f + Mathf.Sin(t * 0.9f + slot * 2f) * 6f);
            case 1: // toate maturand stanga-dreapta
                return new Vector2(Mathf.Sin(t * 0.8f) * 40f, 30f + Mathf.Sin(t * 1.6f) * 8f);
            case 2: // se incruciseaza in centru
                return new Vector2(slot * 40f * Mathf.Cos(t * 0.9f), 34f);
            case 3: // cercuri
                float a = t * 1.3f + slot * Mathf.PI;
                return new Vector2(slot * 18f + Mathf.Sin(a) * 18f, 30f + Mathf.Cos(a) * 12f);
            case 4: // spre cer
                return new Vector2(slot * 30f + Mathf.Sin(t * 0.6f) * 12f, -28f + Mathf.Sin(t * 0.8f + slot * 3f) * 12f);
            default: // val peste public
                return new Vector2(slot * 26f, 28f + Mathf.Sin(t * 2.2f - slot * 4f) * 14f);
        }
    }

    Color SchemeColor(int index, float slot)
    {
        int n = palette.Length;
        switch (scheme)
        {
            case 0: return palette[0];
            case 1: return palette[1 % n];
            case 2: return palette[(index % 2 == 0 ? 0 : 1) % n];
            default: return Color.Lerp(palette[0], palette[(n > 2 ? 2 : 1) % n], slot * 0.5f + 0.5f);
        }
    }

    void UpdateHeads(float dt, float level, float energy, float pulse, int beatCount)
    {
        float smooth = 1f - Mathf.Exp(-dt * 6f);
        float k = blend * blend * (3f - 2f * blend);
        float r = Mathf.Tan(beamAngle * Mathf.Deg2Rad);

        for (int i = 0; i < heads.Count; i++)
        {
            var h = heads[i];
            Vector2 target = Vector2.Lerp(Pattern(previousPattern, h.slot, phase), Pattern(pattern, h.slot, phase), k);
            if (h.floor)
                target = new Vector2(target.x * 0.7f, -Mathf.Abs(target.y) - 15f);

            h.panNow = Mathf.LerpAngle(h.panNow, target.x, smooth);
            h.tiltNow = Mathf.LerpAngle(h.tiltNow, target.y, smooth);
            h.pan.localRotation = Quaternion.Euler(0f, h.panNow, 0f);
            h.tilt.localRotation = Quaternion.Euler(h.tiltNow, 0f, 0f);

            h.colorNow = Color.Lerp(h.colorNow, SchemeColor(i, h.slot), 1f - Mathf.Exp(-dt * 5f));

            float intensity = 0.1f + 0.35f * level + 0.3f * pulse;
            // pe bucatile cu energie, proiectoarele se aprind pe rand, pe beat
            if (scheme == 2 && energy > 0.5f && ((beatCount + i) % 2 == 1)) intensity *= 0.3f;
            intensity *= beamBrightness;

            // Unde loveste pamantul: acolo se opreste fasciculul si apare pata de lumina.
            Vector3 origin = h.beam.position;
            Vector3 dir = h.beam.forward;
            float length = beamLength;
            bool hit = false;
            if (dir.y < -0.03f)
            {
                float d = (origin.y - groundY) / -dir.y;
                if (d < beamLength) { length = d; hit = true; }
            }
            h.beam.localScale = new Vector3(r * length, r * length, length);

            Set(h.beamRenderer, h.colorNow, intensity, length / beamLength);
            Set(h.lens, h.colorNow, intensity * 2.5f);

            if (h.pool != null)
            {
                h.pool.enabled = hit && intensity > 0.01f;
                if (h.pool.enabled)
                {
                    Vector3 flat = new Vector3(dir.x, 0f, dir.z);
                    if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward;
                    float radius = Mathf.Max(0.3f, length * r);
                    float stretch = 1f / Mathf.Max(0.3f, -dir.y);
                    var t = h.pool.transform;
                    t.SetPositionAndRotation(origin + dir * length + Vector3.up * 0.04f,
                        Quaternion.LookRotation(flat.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f));
                    t.localScale = new Vector3(radius * 2.6f, radius * 2.6f * stretch, 1f);
                    Set(h.pool, h.colorNow, intensity * poolBrightness * 1.6f / (1f + length * 0.02f));
                }
            }
        }
    }

    void UpdateLasers(float dt, float energy, float pulse, bool hasMusic)
    {
        if (lasers.Count == 0) return;
        bool on = hasMusic && energy > 0.2f && laserMode != 3;
        laserFade = Mathf.MoveTowards(laserFade, on ? 1f : 0f, dt * 2f);

        for (int e = 0; e < lasers.Count; e++)
        {
            var em = lasers[e];
            float t = phase + em.slot * 0.8f;
            float yaw, pitch, fan;
            switch (laserMode)
            {
                case 0: yaw = Mathf.Sin(t * 0.9f) * 25f; pitch = -4f + Mathf.Sin(t * 0.5f) * 4f; fan = 50f; break;
                case 1: yaw = em.slot * 10f; pitch = -6f + Mathf.Sin(t * 1.7f) * 9f; fan = 16f; break;
                default: yaw = Mathf.Sin(t * 0.4f) * 12f; pitch = -2f; fan = 70f; break;
            }
            em.pivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);

            float intensity = 2f * laserBrightness * laserFade * (laserMode == 2 ? pulse : 0.75f + 0.25f * pulse);
            int n = em.beams.Count;
            for (int b = 0; b < n; b++)
            {
                float f = n > 1 ? (float)b / (n - 1) - 0.5f : 0f;
                em.beams[b].localRotation = Quaternion.Euler(0f, f * fan, 0f);
                var rend = em.beams[b].GetComponent<Renderer>();
                Set(rend, palette[(b + scheme) % palette.Length], intensity, 1f);
            }
            if (em.flare != null) Set(em.flare, palette[scheme % palette.Length], intensity * 0.8f);
        }
    }

    void UpdateFlashes(float dt, float level, float energy, bool beat, int beatCount, bool hasMusic)
    {
        // "Drop": volumul sare brusc peste media ultimelor secunde -> rafala de strobe.
        if (hasMusic && level - energy > 0.3f && Time.time > burstCooldown)
        {
            burstUntil = Time.time + 1.2f;
            burstCooldown = Time.time + 8f;
        }

        if (Time.time < burstUntil)
            strobeFlash = Mathf.Repeat(Time.time * 10f, 1f) < 0.35f ? 1f : 0f;
        else if (beat && energy > 0.6f && beatCount % 4 == 0)
            strobeFlash = 1f;
        else
            strobeFlash = Mathf.Max(0f, strobeFlash - dt * 20f);

        if (beat && level > 0.75f && beatCount % 8 == 0) blinderFlash = 1f;
        else blinderFlash = Mathf.Max(0f, blinderFlash - dt * 3f);

        float s = flashes ? strobeFlash : 0f;
        foreach (var st in strobes)
        {
            Set(st.panel, strobeColor, 0.05f + 1.5f * s);
            Set(st.flare, strobeColor, 1.4f * s);
        }
        float bl = flashes ? blinderFlash : 0f;
        foreach (var b in blinders) Set(b, blinderColor, 0.06f + 1.2f * bl);
    }

    void UpdateWashes(float bass)
    {
        float time = Time.time;
        for (int i = 0; i < washes.Count; i++)
        {
            var c = palette[(i + scheme) % palette.Length];
            float intensity = washBrightness * (0.12f + 0.45f * bass + 0.08f * Mathf.Sin(time * 0.7f + i * 1.3f));
            Set(washes[i], c, intensity);
        }
    }

    void Set(Renderer r, Color c, float intensity, float cut = -1f)
    {
        if (r == null) return;
        r.GetPropertyBlock(block);
        block.SetColor(ColorId, c);
        block.SetFloat(IntensityId, Mathf.Max(0f, intensity));
        if (cut >= 0f) block.SetFloat(CutId, cut);
        r.SetPropertyBlock(block);
    }
}
