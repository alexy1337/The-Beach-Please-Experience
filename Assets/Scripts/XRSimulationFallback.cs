using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Management;

/// <summary>
/// Testare fara casca: cand SteamVR ruleaza dar casca nu e urmarita, runtime-ul
/// raporteaza capul rotit cu 180 de grade si toata imaginea iese cu susul in jos.
/// Daca in scena e XR Interaction Simulator si casca nu devine urmarita in primele
/// secunde, oprim XR: camera randeaza normal, iar simulatorul o controleaza.
/// Cu casca pe cap nu face nimic.
/// </summary>
public class XRSimulationFallback : MonoBehaviour
{
    const float WaitSeconds = 4f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        var go = new GameObject("_XRSimulationFallback") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(go);
        go.AddComponent<XRSimulationFallback>();
    }

    IEnumerator Start()
    {
        float t = 0f;
        while (t < WaitSeconds)
        {
            // XR poate porni dupa scriptul asta: asteptam, iesim doar daca vedem casca urmarita
            if (HeadTracked()) yield break;
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!XRSettings.isDeviceActive || FindAnyObjectByType<XRInteractionSimulator>() == null) yield break;

        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null || !manager.isInitializationComplete) yield break;

        manager.StopSubsystems();
        Debug.Log("Casca VR nu e urmarita: XR oprit, testare cu XR Interaction Simulator (fara VR).");
    }

    static bool HeadTracked()
    {
        var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        return head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
    }
}
