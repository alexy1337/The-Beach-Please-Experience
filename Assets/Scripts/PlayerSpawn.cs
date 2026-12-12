using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

// Pune jucatorul la punctul de spawn imediat dupa pornire,
// atat in XR Interaction Simulator cat si cu headsetul real.
// Se adauga pe "XR Origin Hands (XR Rig)".
[RequireComponent(typeof(XROrigin))]
public class PlayerSpawn : MonoBehaviour
{
    [Tooltip("Obiectul gol care marcheaza locul si directia de spawn.")]
    public Transform spawnPoint;

    [Tooltip("Cate cadre asteapta inainte de mutare, ca simulatorul/tracking-ul sa porneasca.")]
    public int framesToWait = 3;

    IEnumerator Start()
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("PlayerSpawn: nu ai setat Spawn Point.");
            yield break;
        }

        for (int i = 0; i < framesToWait; i++)
            yield return null;

        var origin = GetComponent<XROrigin>();
        var controller = GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;

        // Intoarce jucatorul sa priveasca in directia spawn-ului.
        origin.MatchOriginUpCameraForward(Vector3.up, spawnPoint.forward);

        // Muta jucatorul astfel incat capul sa fie deasupra spawn-ului,
        // pastrand inaltimea ochilor.
        float eyeHeight = origin.Camera.transform.position.y - origin.transform.position.y;
        origin.MoveCameraToWorldLocation(spawnPoint.position + Vector3.up * eyeHeight);

        if (controller != null) controller.enabled = true;
    }
}
