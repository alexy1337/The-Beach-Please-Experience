using UnityEngine;

// Misca o raza de lumina usor stanga-dreapta si sus-jos, ca la concert.
// Se pune automat pe razele create de FestivalBuilder.
public class BeamSway : MonoBehaviour
{
    public float yawAmplitude = 25f;   // grade stanga-dreapta
    public float pitchAmplitude = 10f; // grade sus-jos
    public float speed = 0.5f;
    public float phase;

    Quaternion baseRotation;

    void Start()
    {
        baseRotation = transform.localRotation;
        if (phase == 0f) phase = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time * speed + phase;
        transform.localRotation = baseRotation *
            Quaternion.Euler(Mathf.Sin(t * 1.3f) * pitchAmplitude, Mathf.Sin(t) * yawAmplitude, 0f);
    }
}
