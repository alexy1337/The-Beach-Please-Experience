using System.Collections.Generic;
using UnityEngine;

// Un drum de festival: pavaj, stalpi cu lumini roz/albe si ghirlande intre ei.
// Punctele drumului sunt copiii numiti P0, P1, P2... (in ordine).
// Butonul "Construieste drumul" din Inspector genereaza totul.
// Se pune in Assets/Scripts/.
public class FestivalRoad : MonoBehaviour
{
    [Header("Drum")]
    [Tooltip("Latimea pavajului, in metri.")]
    public float latime = 6f;
    [Tooltip("Rotunjeste colturile intre puncte.")]
    public bool netezire = true;
    [Tooltip("Debifat = doar stalpi, fara pavaj.")]
    public bool pavaj = true;

    [Header("Stalpi")]
    public float distantaStalpi = 8f;
    public float inaltimeStalp = 2.5f;
    [Tooltip("Cat de departe de marginea pavajului stau stalpii.")]
    public float departareDeMargine = 0.4f;

    [Header("Ghirlande")]
    public bool ghirlande = true;
    [Tooltip("Cat de mult se lasa ghirlanda la mijloc, in metri.")]
    public float lasareGhirlanda = 0.45f;
    public int becuriPeDeschidere = 7;

    [HideInInspector] public string id;

    // Stalpii scosi cu Ctrl + click (cheie = "index_parte").
    [HideInInspector] public List<string> stalpiScosi = new List<string>();

    public List<Vector3> GetPoints()
    {
        var pts = new List<Vector3>();
        foreach (Transform c in transform)
            if (c.name.Length > 1 && c.name[0] == 'P' && char.IsDigit(c.name[1]))
                pts.Add(c.position);
        return pts;
    }

    // Puncte dese de-a lungul drumului (la sol, y = 0).
    public static List<Vector3> Sample(List<Vector3> pts, bool smooth, float step)
    {
        var result = new List<Vector3>();
        if (pts.Count < 2) return result;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Count - 1)];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / step));
            for (int s = 0; s < steps; s++)
            {
                float t = s / (float)steps;
                var p = smooth ? CatmullRom(p0, p1, p2, p3, t) : Vector3.Lerp(p1, p2, t);
                p.y = 0f;
                result.Add(p);
            }
        }
        var last = pts[pts.Count - 1];
        last.y = 0f;
        result.Add(last);
        return result;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    void OnDrawGizmos()
    {
        var pts = GetPoints();
        Gizmos.color = Color.yellow;
        foreach (var p in pts) Gizmos.DrawSphere(p + Vector3.up * 0.3f, 0.6f);
        var s = Sample(pts, netezire, 1f);
        for (int i = 0; i < s.Count - 1; i++)
            Gizmos.DrawLine(s[i] + Vector3.up * 0.3f, s[i + 1] + Vector3.up * 0.3f);
    }
}
