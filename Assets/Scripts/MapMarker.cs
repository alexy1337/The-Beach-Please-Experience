using UnityEngine;

public class MapMarker : MonoBehaviour
{
    public string zoneName;
    public float mapX;
    public float mapZ;
    public string note = "";

    public void Init(string name, float x, float z, string note = "")
    {
        zoneName = name;
        mapX = x;
        mapZ = z;
        this.note = note;
    }
}