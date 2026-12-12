using UnityEngine;

// Roteste obiectul incet (planeta de la intrare). Se pune in Assets/Scripts/.
public class SlowSpin : MonoBehaviour
{
    public Vector3 axa = Vector3.up;
    public float gradePeSecunda = 6f;

    void Update()
    {
        transform.Rotate(axa, gradePeSecunda * Time.deltaTime, Space.Self);
    }
}
