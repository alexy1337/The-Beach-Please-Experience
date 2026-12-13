using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Un grup de oameni din public (la o scena) sau oamenii care se plimba pe drumuri.
/// Nu sunt GameObject-uri: se deseneaza instantiat (GPU instancing), iar dansul, mersul,
/// mainile sus si telefoanele sunt animate in shaderul BeachPlease/Crowd.
/// Dansul urmeaza StageMusic-ul scenei: sar pe beat, ridica mainile la bas.
/// Se genereaza din meniul "Beach Please/Build Crowd".
/// </summary>
[ExecuteAlways]
public class CrowdGroup : MonoBehaviour
{
    [Serializable]
    public struct Person
    {
        public Vector3 position;
        public float yaw;
        public float scale;
        public int mesh;        // index in meshes (0 = silueta, 1.. = oameni detaliati)
        public Vector4 shirt;   // rgb, faza
        public Vector4 pants;   // rgb, energie
        public Vector4 style;   // piele, par, maini sus, telefon
        public Vector4 extra;   // pantaloni scurti, merge, frecventa pasilor, -
        public int path;        // -1 = sta pe loc; altfel indexul drumului pe care merge
        public float along;     // unde e pe drum (m)
        public float speed;     // m/s, cu semn = sensul
        public float side;      // cat de departe de mijlocul drumului (m)
    }

    [Serializable]
    public class Path
    {
        public Vector3[] points;
        [NonSerialized] public float[] cumulative;
    }

    public StageMusic music;
    [Tooltip("Lumina scenei: de unde vine si ce culoare are.")]
    public Transform stageLight;
    public Color stageColor = Color.white;
    public ConcertLights lights;
    public Material material;
    public Mesh[] meshes;
    public List<Person> people = new List<Person>();
    public List<Path> paths = new List<Path>();
    [Tooltip("Raza (m) in care oamenii se dau la o parte din calea jucatorului.")]
    public float playerRadius = 0.9f;

    const int Chunk = 120; // sub limita de instante pe draw call, si in VR (stereo dubleaza instantele)

    class Batch
    {
        public Mesh mesh;
        public List<int> ids = new List<int>();
        public Matrix4x4[] matrices;
        public MaterialPropertyBlock mpb;
    }

    readonly List<Batch> batches = new List<Batch>();
    Bounds bounds;
    bool hasWalkers;
    float groovePhase, beatInterval = 0.5f, lastBeat = -1f, bassSmooth, levelSmooth, beatAmp, phaseCorrection;
    static int lastPlayerFrame = -1;

    static readonly int ShirtId = Shader.PropertyToID("_Shirt"), PantsId = Shader.PropertyToID("_Pants"),
        StyleId = Shader.PropertyToID("_Style"), ExtraId = Shader.PropertyToID("_Extra"),
        MusicId = Shader.PropertyToID("_Music"), StagePosId = Shader.PropertyToID("_StagePos"),
        StageColorId = Shader.PropertyToID("_StageColor"), PlayerId = Shader.PropertyToID("_CrowdPlayer"),
        FlashId = Shader.PropertyToID("_Flash");

    void OnEnable()
    {
        Rebuild();
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Draw;
    }

    void OnValidate() { if (isActiveAndEnabled) Rebuild(); }

    /// <summary>Reface loturile de desenare dupa ce s-a schimbat lista de oameni.</summary>
    public void Rebuild()
    {
        batches.Clear();
        hasWalkers = false;
        if (meshes == null || people == null || people.Count == 0) return;
        foreach (var p in paths) BuildCumulative(p);

        bounds = new Bounds(people[0].position, Vector3.zero);
        for (int m = 0; m < meshes.Length; m++)
        {
            if (meshes[m] == null) continue;
            Batch cur = null;
            for (int i = 0; i < people.Count; i++)
            {
                if (people[i].mesh != m) continue;
                if (cur == null || cur.ids.Count == Chunk) { cur = new Batch { mesh = meshes[m] }; batches.Add(cur); }
                cur.ids.Add(i);
            }
        }
        for (int i = 0; i < people.Count; i++)
        {
            bounds.Encapsulate(people[i].position);
            if (people[i].path >= 0) hasWalkers = true;
        }
        foreach (var p in paths) foreach (var pt in p.points) bounds.Encapsulate(pt);
        bounds.Expand(new Vector3(4f, 6f, 4f));

        foreach (var b in batches)
        {
            int n = b.ids.Count;
            b.matrices = new Matrix4x4[n];
            var shirt = new Vector4[n]; var pants = new Vector4[n]; var style = new Vector4[n]; var extra = new Vector4[n];
            for (int k = 0; k < n; k++)
            {
                var p = people[b.ids[k]];
                shirt[k] = p.shirt; pants[k] = p.pants; style[k] = p.style; extra[k] = p.extra;
            }
            b.mpb = new MaterialPropertyBlock();
            b.mpb.SetVectorArray(ShirtId, shirt);
            b.mpb.SetVectorArray(PantsId, pants);
            b.mpb.SetVectorArray(StyleId, style);
            b.mpb.SetVectorArray(ExtraId, extra);
            UpdateMatrices(b);
        }
    }

    static void BuildCumulative(Path p)
    {
        if (p.points == null || p.points.Length < 2) { p.cumulative = new float[] { 0f }; return; }
        p.cumulative = new float[p.points.Length];
        for (int i = 1; i < p.points.Length; i++)
            p.cumulative[i] = p.cumulative[i - 1] + Vector3.Distance(p.points[i - 1], p.points[i]);
    }

    void UpdateMatrices(Batch b)
    {
        for (int k = 0; k < b.ids.Count; k++)
        {
            var p = people[b.ids[k]];
            b.matrices[k] = Matrix4x4.TRS(p.position, Quaternion.Euler(0f, p.yaw, 0f), Vector3.one * p.scale);
        }
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        UpdateMusic();
        if (hasWalkers) Walk();
    }

    // Ritmul: masoara distanta dintre beat-uri si tine o faza care se invarte lin in ritmul muzicii.
    // Beat-urile detectate sunt neregulate, deci nu le folosim direct pe corp (ar smuci oamenii):
    // doar corecteaza treptat tempo-ul si faza.
    void UpdateMusic()
    {
        if (music == null) return;
        float dt = Time.deltaTime;
        if (music.Beat)
        {
            float now = Time.time;
            if (lastBeat > 0f)
            {
                float gap = now - lastBeat;
                if (gap > 0.3f && gap < 1.2f) beatInterval = Mathf.Lerp(beatInterval, gap, 0.15f);
            }
            lastBeat = now;
            // beat-ul ar trebui sa cada pe varful saltului (pi/2 + k*pi): cat de departe suntem?
            float k = Mathf.Round((groovePhase - Mathf.PI * 0.5f) / Mathf.PI);
            float err = Mathf.PI * 0.5f + k * Mathf.PI - groovePhase; // intre -pi/2 si pi/2
            phaseCorrection = Mathf.Clamp(err * 0.4f, -0.5f, 0.5f);
        }
        // corectura se aplica in ~0,3 s, nu dintr-odata
        float c = phaseCorrection * (1f - Mathf.Exp(-dt * 6f));
        phaseCorrection -= c;
        groovePhase += c + dt * Mathf.PI / beatInterval;
        if (groovePhase > 1000f) groovePhase -= 318f * Mathf.PI;

        // cat de "pe beat" e muzica acum: urca lin cand vin beat-uri, scade lin cand nu mai vin
        float hasBeat = Time.time - lastBeat < 1.5f ? 1f : 0f;
        beatAmp = Mathf.MoveTowards(beatAmp, hasBeat, dt * (hasBeat > beatAmp ? 2f : 0.7f));
        levelSmooth = Mathf.Lerp(levelSmooth, music.Level, 1f - Mathf.Exp(-dt * 2f));
        bassSmooth = Mathf.Lerp(bassSmooth, music.Bass, 1f - Mathf.Exp(-dt * 1.5f));
    }

    void Walk()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < people.Count; i++)
        {
            var p = people[i];
            if (p.path < 0 || p.path >= paths.Count) continue;
            var path = paths[p.path];
            float len = path.cumulative[path.cumulative.Length - 1];
            p.along += p.speed * dt;
            if (p.along > len) { p.along = len; p.speed = -p.speed; }
            if (p.along < 0f) { p.along = 0f; p.speed = -p.speed; }
            Sample(path, p.along, out var pos, out var dir);
            if (p.speed < 0f) dir = -dir;
            var right = new Vector3(dir.z, 0f, -dir.x);
            p.position = pos + right * p.side;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            p.yaw = Mathf.LerpAngle(p.yaw, yaw, 1f - Mathf.Exp(-dt * 4f));
            people[i] = p;
        }
        foreach (var b in batches) UpdateMatrices(b);
    }

    static void Sample(Path path, float along, out Vector3 pos, out Vector3 dir)
    {
        var pts = path.points; var c = path.cumulative;
        int i = 1;
        while (i < pts.Length - 1 && c[i] < along) i++;
        float seg = Mathf.Max(c[i] - c[i - 1], 0.001f);
        float t = Mathf.Clamp01((along - c[i - 1]) / seg);
        pos = Vector3.Lerp(pts[i - 1], pts[i], t);
        dir = pts[i] - pts[i - 1]; dir.y = 0f; dir.Normalize();
    }

    void Draw(ScriptableRenderContext ctx, Camera cam)
    {
        if (material == null || batches.Count == 0) return;
        if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView && cam.cameraType != CameraType.VR) return;

        // jucatorul (o singura data pe cadru, pentru toate grupurile)
        if (lastPlayerFrame != Time.frameCount)
        {
            lastPlayerFrame = Time.frameCount;
            var main = Application.isPlaying ? Camera.main : null;
            Shader.SetGlobalVector(PlayerId, main != null
                ? new Vector4(main.transform.position.x, main.transform.position.y, main.transform.position.z, playerRadius)
                : new Vector4(1e6f, 0f, 1e6f, 0f));
        }

        Vector4 musicV = Vector4.zero;
        if (music != null && Application.isPlaying)
            musicV = new Vector4(beatAmp, bassSmooth, levelSmooth, groovePhase);
        else if (music != null)
            musicV = new Vector4(0f, 0f, 0.15f, (float)(Time.realtimeSinceStartupAsDouble * 4.0 % 628.0)); // in editor: dans usor
        float flash = music != null && Application.isPlaying ? music.BeatPulse : 0f; // doar pentru lumina

        Color col = stageColor;
        if (lights != null && lights.palette != null && lights.palette.Length > 0)
        {
            // culoarea luminilor se schimba la cateva beat-uri, ca la ConcertLights
            int n = lights.palette.Length;
            int idx = music != null ? (music.BeatCount / 8) % n : 0;
            col = lights.palette[idx];
        }
        var stagePos = stageLight != null ? stageLight.position : transform.position + Vector3.up * 8f;

        var rp = new RenderParams(material)
        {
            camera = cam,
            worldBounds = bounds,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            layer = gameObject.layer,
            lightProbeUsage = LightProbeUsage.Off,
        };
        foreach (var b in batches)
        {
            b.mpb.SetVector(MusicId, musicV);
            b.mpb.SetFloat(FlashId, flash);
            b.mpb.SetVector(StagePosId, stagePos);
            b.mpb.SetColor(StageColorId, col);
            rp.matProps = b.mpb;
            Graphics.RenderMeshInstanced(rp, b.mesh, 0, b.matrices, b.ids.Count);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.4f);
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
}
