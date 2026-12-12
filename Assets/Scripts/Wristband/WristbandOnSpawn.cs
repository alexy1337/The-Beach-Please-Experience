using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace BeachPlease.Wristband
{
    /// <summary>
    /// Puts a wristband/bracelet on a wrist when the player spawns.
    /// Attach this to the player (or the spawned object). Assign a wrist transform,
    /// optionally a wristband prefab, and press Play. If no prefab is assigned, a
    /// simple procedural cylinder band is created so the script is runnable out of the box.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Beach Please/Wristband On Spawn")]
    public class WristbandOnSpawn : MonoBehaviour
    {
        public enum WristSide
        {
            Left,
            Right
        }

        [Header("Wrist target")]
        [Tooltip("Transform at the wrist. If null, the script looks for a child/object named LeftWrist, RightWrist, LeftHand, RightHand, wrist, or hand.")]
        [SerializeField] private Transform wristTarget;

        [Tooltip("Used only when auto-detecting: prefer this side.")]
        [SerializeField] private WristSide wristSide = WristSide.Left;

        [Header("Wristband")]
        [Tooltip("Optional wristband/bracelet prefab. If null, a simple procedural cylinder band is created.")]
        [SerializeField] private GameObject wristbandPrefab;

        [Tooltip("Optional existing wristband object. Used when wristbandPrefab is null.")]
        [SerializeField] private GameObject wristbandInstance;

        [Header("Animation")]
        [Tooltip("Run the animation when this object starts (for example, when the player prefab spawns).")]
        [SerializeField] private bool animateOnStart = true;

        [Tooltip("Seconds for the band to travel from its start pose to the wrist.")]
        [SerializeField] private float animationDuration = 0.6f;

        [Tooltip("Start offset above the wrist, in wrist-local units.")]
        [SerializeField] private float startHeight = 0.10f;

        [Tooltip("Start offset along the wrist's local forward axis.")]
        [SerializeField] private float startForward = 0.12f;

        [Tooltip("Extra tilt around the wrist's local Z axis at the start.")]
        [SerializeField] private float startTiltDegrees = 25f;

        [Tooltip("End offset from the wrist pivot. Usually zero if the band pivot is centered on the wrist.")]
        [SerializeField] private Vector3 wristbandLocalOffset = Vector3.zero;

        [Tooltip("End rotation relative to the wrist. Usually identity if the band axis aligns with the wrist bone.")]
        [SerializeField] private Quaternion wristbandLocalRotation = Quaternion.identity;

        [Tooltip("Ease curve for the animation. Default is ease-in-out.")]
        [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Snap")]
        [SerializeField] private bool snapScalePulse = true;
        [SerializeField] private float snapScale = 1.15f;
        [SerializeField] private float snapPulseStart = 0.82f;
        [SerializeField] private float snapPulseEnd = 1f;

        [Header("Events")]
        [Tooltip("Invoked when the band reaches the wrist.")]
        [SerializeField] private UnityEvent onWristbandPutOn;

        public bool IsPlaced { get; private set; }
        public Transform WristbandTransform { get; private set; }

        private Coroutine animationCoroutine;
        private Vector3 baseScale = Vector3.one;

        private void Start()
        {
            if (animateOnStart)
                PutOnWristband();
        }

        /// <summary>
        /// Puts the band on the wrist and animates it there. Call this from spawn
        /// code if the player is instantiated after this object starts.
        /// </summary>
        public void PutOnWristband()
        {
            if (IsPlaced)
                return;

            Transform wrist = ResolveWristTarget();
            if (wrist == null)
            {
                Debug.LogWarning(
                    $"{name}: no wrist target found. Assign Wrist Target or name the target *Wrist/*Hand.",
                    this);
                return;
            }

            GameObject band = GetOrCreateWristband();
            if (band == null)
                return;

            band.transform.SetParent(wrist, true);
            WristbandTransform = band.transform;
            baseScale = band.transform.localScale;

            Vector3 endLocal = wristbandLocalOffset;
            Quaternion endRot = wristbandLocalRotation;

            Vector3 startLocal = endLocal + new Vector3(0f, startHeight, startForward);
            Quaternion startRot = endRot * Quaternion.Euler(0f, 0f, startTiltDegrees);

            band.transform.localPosition = startLocal;
            band.transform.localRotation = startRot;

            IsPlaced = true;
            animationCoroutine = StartCoroutine(
                AnimateWristband(band.transform, startLocal, startRot, endLocal, endRot));
        }

        /// <summary>
        /// Snaps the band to the wrist without animation. Useful after a spawn cut
        /// or if the animated placement would be visible.
        /// </summary>
        public void InstantPutOnWristband()
        {
            if (animationCoroutine != null)
                StopCoroutine(animationCoroutine);
            animationCoroutine = null;

            Transform wrist = ResolveWristTarget();
            if (wrist == null)
                return;

            GameObject band = WristbandTransform != null
                ? WristbandTransform.gameObject
                : GetOrCreateWristband();
            if (band == null)
                return;

            band.transform.SetParent(wrist, true);
            WristbandTransform = band.transform;
            band.transform.localPosition = wristbandLocalOffset;
            band.transform.localRotation = wristbandLocalRotation;

            IsPlaced = true;
            onWristbandPutOn?.Invoke();
        }

        private IEnumerator AnimateWristband(
            Transform band,
            Vector3 startLocal,
            Quaternion startRot,
            Vector3 endLocal,
            Quaternion endRot)
        {
            float duration = Mathf.Max(0.02f, animationDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (band.parent == null)
                    yield break;

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float e = ease.Evaluate(t);

                band.localPosition = Vector3.Lerp(startLocal, endLocal, e);
                band.localRotation = Quaternion.Slerp(startRot, endRot, e);

                float pulse = 1f;
                if (snapScalePulse)
                {
                    float range = Mathf.Max(0.001f, snapPulseEnd - snapPulseStart);
                    float p = 1f - Mathf.Clamp01((t - snapPulseStart) / range);
                    pulse = Mathf.Lerp(1f, snapScale, p * p);
                }

                band.localScale = baseScale * pulse;
                yield return null;
            }

            band.localPosition = endLocal;
            band.localRotation = endRot;
            band.localScale = baseScale;
            animationCoroutine = null;
            onWristbandPutOn?.Invoke();
        }

        private Transform ResolveWristTarget()
        {
            if (wristTarget != null)
                return wristTarget;

            string[] preferred = wristSide == WristSide.Left
                ? new[] { "LeftWrist", "LeftHand", "LeftArm", "wrist", "hand" }
                : new[] { "RightWrist", "RightHand", "RightArm", "wrist", "hand" };

            foreach (string name in preferred)
            {
                Transform found = transform.Find(name);
                if (found != null)
                    return found;
            }

            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform)
                    continue;

                string lower = child.name.ToLowerInvariant();
                if (lower.Contains("wrist") || lower.Contains("hand") || lower.Contains("forearm"))
                    return child;
            }

            return null;
        }

        private GameObject GetOrCreateWristband()
        {
            if (wristbandPrefab != null)
            {
                GameObject prefabBand = Instantiate(wristbandPrefab);
                prefabBand.name = "Wristband";
                return prefabBand;
            }

            if (wristbandInstance != null)
                return wristbandInstance;

            // Fallback: a simple cylinder band. Unity's cylinder primitive has a
            // radius of 0.5 and height of 1, so these scales make a ~8 cm wide,
            // ~6 cm tall band.
            GameObject fallbackBand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fallbackBand.name = "ProceduralWristband";
            fallbackBand.transform.localScale = new Vector3(0.08f, 0.06f, 0.08f);
            return fallbackBand;
        }
    }
}