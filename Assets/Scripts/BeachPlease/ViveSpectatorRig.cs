// Assets/Scripts/BeachPlease/ViveSpectatorRig.cs
// Drop-in player rig for the supermarket walkthrough on HTC Vive.
// Does four small things and nothing else:
//   1. places the player at the entrance
//   2. fades in from black
//   3. pulses the wristband onto the left hand (uses WristbandOnSpawn)
//   4. leaves walking/grabbing entirely to the XRI components on the prefab
//
// Every field is optional; unassigned behaviour falls back to doing nothing.

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BeachPlease
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Beach Please/Vive Spectator Rig")]
    public sealed class ViveSpectatorRig : MonoBehaviour
    {
        [Header("Spawn")]
        [Tooltip("World position the player wakes up at. Keep it on open floor, not inside a shelf.")]
        [SerializeField] private Vector3 spawnPosition = new Vector3(0f, 0.05f, -13f);

        [Tooltip("Yaw in degrees. 0 faces -Z (out the door); 180 faces into the store.")]
        [SerializeField] private float spawnYaw = 180f;

        [Tooltip("If false the rig keeps its scene position.")]
        [SerializeField] private bool applySpawn = true;

        [Header("Comfort")]
        [Tooltip("Apply a short fade from black on start. Disable while iterating.")]
        [SerializeField] private bool fadeInOnStart = true;

        [Tooltip("Fade duration in seconds.")]
        [SerializeField] private float fadeDuration = 1.2f;

        [Header("Wristband")]
        [Tooltip("Trigger the band animation after the first frame, once tracking poses are live.")]
        [SerializeField] private bool attachWristband = true;

        [Tooltip("Leave empty: the component is found on this object's children.")]
        [SerializeField] private Wristband.WristbandOnSpawn wristband;

        private void Awake()
        {
            if (applySpawn)
            {
                transform.position = spawnPosition;
                transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
            }

            if (fadeInOnStart)
                StartCoroutine(FadeIn());
        }

        private void Start()
        {
            if (!attachWristband)
                return;

            if (wristband == null)
                wristband = GetComponentInChildren<Wristband.WristbandOnSpawn>(true);

            if (wristband == null)
            {
                Debug.LogWarning($"{name}: no WristbandOnSpawn found; skipping band.", this);
                return;
            }

            // Wait one frame so the XR hands/controller transforms have their
            // first tracked pose before the band animates onto the wrist.
            StartCoroutine(AttachNextFrame());
        }

        private IEnumerator AttachNextFrame()
        {
            yield return null;
            wristband.PutOnWristband();
        }

        private IEnumerator FadeIn()
        {
            var overlay = FadeOverlay.Create();
            yield return overlay.Run(fadeDuration, 1f, 0f);
            Destroy(overlay.gameObject);
        }

        /// <summary>Full-screen black quad that needs no prefab or scene reference.</summary>
        private sealed class FadeOverlay : MonoBehaviour
        {
            private CanvasGroup group;

            public static FadeOverlay Create()
            {
                var go = new GameObject("BeachPlease Fade");
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = short.MaxValue;

                var image = new GameObject("Black").AddComponent<UnityEngine.UI.Image>();
                image.transform.SetParent(go.transform, false);
                image.color = Color.black;
                image.raycastTarget = false;
                var rect = image.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var overlay = go.AddComponent<FadeOverlay>();
                overlay.group = go.AddComponent<CanvasGroup>();
                overlay.group.alpha = 1f;
                DontDestroyOnLoad(go);
                return overlay;
            }

            public IEnumerator Run(float duration, float from, float to)
            {
                group.alpha = from;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
                    yield return null;
                }
                group.alpha = to;
            }
        }
    }
}
