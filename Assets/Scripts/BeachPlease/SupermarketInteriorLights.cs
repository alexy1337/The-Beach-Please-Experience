// Assets/Scripts/BeachPlease/SupermarketInteriorLights.cs
// Runtime helper: the Supermarket prefab is an untextured blockout with
// emissive LED accents but no practical lights inside a walkable scene.
// This warms the interior so a Vive user can actually see shelves, and keeps
// the light count tiny (4 point lights, all realtime). Intended as a
// placeholder for baked lighting.
//
// Attach to any empty GameObject in the playable scene. All fields optional.

using UnityEngine;

namespace BeachPlease
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Beach Please/Supermarket Interior Lights")]
    public sealed class SupermarketInteriorLights : MonoBehaviour
    {
        [Header("Store bounds (world space)")]
        [Tooltip("Centre of the sales floor, X/Z. y is the ceiling height at which lights are placed.")]
        [SerializeField] private Vector3 floorCentre = new Vector3(0f, 3.8f, 3f);

        [Tooltip("Rough sales-floor extents in metres (40 x 28 m per the model README).")]
        [SerializeField] private Vector2 floorExtents = new Vector2(20f, 14f);

        [Header("Lights")]
        [SerializeField] private Color lightColor = new Color(1f, 0.94f, 0.82f);
        [SerializeField] private float intensity = 12f;
        [SerializeField] private float range = 18f;
        [SerializeField] private int lightCount = 4;

        [Header("Ambient")]
        [Tooltip("Raise ambient so corners do not go black. 0 disables.")]
        [SerializeField] private float ambientBoost = 0.35f;

        [Header("Entry glow")]
        [Tooltip("Soft light just inside the entrance so the spawn does not look like a void.")]
        [SerializeField] private bool addEntryLight = true;

        private void Start()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            if (ambientBoost > 0f)
                RenderSettings.ambientIntensity = ambientBoost;

            for (int i = 0; i < Mathf.Max(0, lightCount); i++)
            {
                // Spread lights across the floor in a loose ring, skipping the centre
                // (where the player stands) so nothing is directly overhead.
                float angle = (Mathf.PI * 2f / lightCount) * i + Mathf.PI / 4f;
                var pos = new Vector3(
                    floorCentre.x + Mathf.Cos(angle) * floorExtents.x * 0.55f,
                    floorCentre.y,
                    floorCentre.z + Mathf.Sin(angle) * floorExtents.y * 0.55f);
                CreateLight("Store Light " + (i + 1), pos);
            }

            if (addEntryLight)
                CreateLight("Entry Glow", new Vector3(0f, 2.6f, -10f), intensity * 0.6f, range * 0.7f);
        }

        private void CreateLight(string name, Vector3 position, float? overrideIntensity = null, float? overrideRange = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = lightColor;
            light.intensity = overrideIntensity ?? intensity;
            light.range = overrideRange ?? range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
        }
    }
}
