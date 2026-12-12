using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Roata mare: invarte roata incet in jurul axului; cabinele raman drepte.
/// Intri in cabina mergand (cand e jos, la platforma) sau prin teleport pe podeaua ei;
/// cat stai in ea, cabina te poarta. Cat timp cabina e sus, nu poti iesi mergand:
/// esti tinut pe podeaua ei. Cobori cand ajunge jos sau prin teleport.
/// Podeaua invizibila si punctul de teleport sunt puse de meniul "Beach Please/Setup Ferris Wheel".
/// </summary>
public class FerrisWheel : MonoBehaviour
{
    [Tooltip("Partea care se roteste (spitele).")]
    public Transform wheel;

    [Tooltip("Cabinele, copii ai radacinii roatii.")]
    public List<Transform> cabins = new List<Transform>();

    [Tooltip("Grade pe secunda. 2 = o tura la 3 minute.")]
    public float degreesPerSecond = 2f;

    [Tooltip("Inaltimea volumului din cabina in care jucatorul e considerat pasager (m).")]
    public float riderHeight = 2.5f;

    [Tooltip("Sub atatia metri deasupra punctului ei cel mai de jos, cabina e 'la platforma': poti iesi mergand.")]
    public float exitHeight = 0.35f;

    [Tooltip("Cate secunde sta roata cand o cabina ajunge jos, ca sa poti urca sau cobori.")]
    public float dwellSeconds = 10f;

    Vector3 axleLocal;
    Quaternion wheelBaseRot;
    readonly List<Vector3> offsets = new List<Vector3>();
    float angle;
    float dwell;
    int lastDwell = -1;

    XROrigin origin;
    CharacterController controller;
    int rider = -1; // cabina in care e jucatorul

    void Start()
    {
        axleLocal = transform.InverseTransformPoint(wheel.position);
        wheelBaseRot = wheel.localRotation;
        foreach (var c in cabins) offsets.Add(c.localPosition - axleLocal);
        // La pornire, cabina de jos asteapta si ea
        for (int i = 0; i < offsets.Count; i++)
            if (lastDwell < 0 || offsets[i].y < offsets[lastDwell].y) lastDwell = i;
        dwell = dwellSeconds;
        origin = FindAnyObjectByType<XROrigin>();
        if (origin != null) controller = origin.GetComponent<CharacterController>();
    }

    void Update()
    {
        if (origin == null || origin.Camera == null) return;

        // Cine e in ce cabina: intra cand e pe podea; ramane pasager cat cabina e sus,
        // chiar daca a facut un pas spre margine. Un teleport departe il scoate.
        int inside = CabinUnderCamera();
        if (inside >= 0) rider = inside;
        else if (rider >= 0 && (AtPlatform(rider) || DistanceToFloor(rider) > 3f)) rider = -1;

        Vector3 before = rider >= 0 ? cabins[rider].position : Vector3.zero;

        if (dwell > 0f) dwell -= Time.deltaTime;
        else angle = Mathf.Repeat(angle + degreesPerSecond * Time.deltaTime, 360f);
        var rot = Quaternion.AngleAxis(angle, Vector3.forward); // axul roatii = Z local
        wheel.localRotation = rot * wheelBaseRot;
        for (int i = 0; i < cabins.Count; i++)
        {
            var prev = cabins[i].localPosition - axleLocal;
            var now = rot * offsets[i];
            cabins[i].localPosition = axleLocal + now;
            // Cabina tocmai a trecut prin punctul de jos: roata sta putin, ca sa urci sau sa cobori
            if (now.y < 0f && i != lastDwell && prev.x * now.x <= 0f && prev != now)
            {
                lastDwell = i;
                dwell = dwellSeconds;
            }
        }

        if (rider < 0) return;

        var move = cabins[rider].position - before;
        // Cabina sus: te tine pe podea (te readuce daca ai iesit peste margine)
        if (!AtPlatform(rider)) move += PullInside(rider);
        origin.transform.position += move;
        if (controller != null) Physics.SyncTransforms();
    }

    bool AtPlatform(int i)
    {
        float lowest = -new Vector2(offsets[i].x, offsets[i].y).magnitude; // relativ la ax, local
        float above = (cabins[i].localPosition.y - axleLocal.y - lowest) * transform.lossyScale.y;
        return above < exitHeight;
    }

    Transform Floor(int i) => cabins[i].Find("_Ride/Floor");

    float DistanceToFloor(int i)
    {
        var f = Floor(i);
        return f == null ? float.MaxValue : Vector3.Distance(f.position, origin.Camera.transform.position);
    }

    // Vectorul care readuce camera in interiorul podelei (cu o margine de 10%)
    Vector3 PullInside(int i)
    {
        var f = Floor(i);
        if (f == null) return Vector3.zero;
        var cam = origin.Camera.transform.position;
        var p = f.InverseTransformPoint(cam);
        var clamped = new Vector3(Mathf.Clamp(p.x, -0.4f, 0.4f), p.y, Mathf.Clamp(p.z, -0.4f, 0.4f));
        var d = f.TransformPoint(clamped) - cam;
        d.y = 0;
        return d;
    }

    // Cabina deasupra careia e camera (in volumul de deasupra podelei)
    int CabinUnderCamera()
    {
        var cam = origin.Camera.transform.position;
        for (int i = 0; i < cabins.Count; i++)
        {
            var floor = Floor(i);
            if (floor == null) continue;
            var p = floor.InverseTransformPoint(cam);
            float up = Vector3.Dot(cam - floor.position, Vector3.up);
            if (Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.z) <= 0.5f && up > -0.6f && up < riderHeight)
                return i;
        }
        return -1;
    }
}
