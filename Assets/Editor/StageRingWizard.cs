// Pune acest fisier in Assets/Editor/ (numele fisierului trebuie sa ramana StageRingWizard.cs).
// Meniul de sus: "Beach Please" -> "Scena cu inel (din poza)".
// Se deschide o fereastra cu dimensiunile; apesi "Creeaza".
// Rezultatul: prefab-ul Assets/Prefabs/Generated/Stage_Ring.prefab,
// plus o copie pusa in scena la pozitia aleasa.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

public class StageRingWizard : ScriptableWizard
{
    public enum Pozitie { Nibiru_C, BeachPlease_A, Essence_B, DoarPrefab }

    [Tooltip("Unde se pune scena. La scena aleasa, scena veche (truss) si greybox-ul ei se dezactiveaza.")]
    public Pozitie pozitie = Pozitie.Nibiru_C;

    [Tooltip("Diametrul exterior al inelului, in metri.")]
    public float diametruInel = 11f;

    [Tooltip("Jumatate din latimea totala (de la centru pana la capatul aripii), in metri.")]
    public float jumatateLatime = 14f;

    [Tooltip("Inaltimea platformei scenei.")]
    public float inaltimePlatforma = 1.2f;

    [Tooltip("Inaltimea fiecarei trepte de ecrane din aripi.")]
    public float inaltimeTreapta = 1.8f;

    [MenuItem("Beach Please/Scena cu inel (din poza)")]
    static void Open()
    {
        DisplayWizard<StageRingWizard>("Scena cu inel", "Creeaza");
    }

    void OnWizardCreate()
    {
        StageRingBuilder.Build(this);
    }
}

public static class StageRingBuilder
{
    const string GenDir = "Assets/Generated";
    const string PrefabDir = "Assets/Prefabs/Generated";
    const string PrefabPath = PrefabDir + "/Stage_Ring.prefab";

    public static void Build(StageRingWizard p)
    {
        EnsureFolders();

        float D = Mathf.Max(3f, p.diametruInel);
        float R = D * 0.5f;
        float W = Mathf.Max(R + 2f, p.jumatateLatime);
        float h0 = p.inaltimePlatforma;
        float tierH = p.inaltimeTreapta;
        float gap = tierH * 0.4f;

        // Materiale
        var dark = LitMat("M_Ring_StageDark", new Color(0.05f, 0.05f, 0.06f), 0.3f, 0.2f, false);
        var ringMetal = LitMat("M_Ring_Metal", new Color(0.22f, 0.22f, 0.25f), 0.6f, 0.9f, true);
        var roseGold = LitMat("M_Ring_RoseGold", new Color(0.72f, 0.52f, 0.48f), 0.55f, 0.8f, true);
        var barrierMat = LitMat("M_Ring_Barrier", new Color(0.75f, 0.75f, 0.78f), 0.4f, 0.8f, false);
        var pinkNeon = EmissiveMat("M_Ring_PinkNeon", new Color(1f, 0.1f, 0.75f), 5f);
        var fohScreen = EmissiveMat("M_Ring_FOHScreen", new Color(0.2f, 0.8f, 1f), 1.5f);
        var bulb = EmissiveMat("M_Ring_Bulb", new Color(1f, 0.85f, 0.6f), 3f);
        var dot = EmissiveMat("M_Ring_Dot", new Color(0f, 0.85f, 1f), 3f);
        var djWhite = EmissiveMat("M_Ring_DJDesk", new Color(1f, 0.95f, 0.98f), 1.5f);
        // Ecrane video: fiecare grup de ecrane primeste imaginea dintr-un RenderTexture,
        // in care scrie un VideoPlayer. Pana pui un video, apare un gradient.
        var ringRT = GetRT("RT_RingVideo", 1024, 1024);
        var wingRT = GetRT("RT_WingsVideo", 1920, 1080);
        wingRT.wrapMode = TextureWrapMode.Repeat;
        var ringScreen = UnlitMat("M_LED_RingScreen", RadialTexture());
        ringScreen.SetTexture("_BaseMap", ringRT);
        EditorUtility.SetDirty(ringScreen);

        // Materiale pentru boxe
        var cabMat = LitMat("M_Ring_SpeakerCab", new Color(0.06f, 0.06f, 0.07f), 0.3f, 0f, false);
        var grilleMat = LitMat("M_Ring_SpeakerGrille", new Color(0.16f, 0.16f, 0.17f), 0.1f, 0.2f, false);
        var driverMat = LitMat("M_Ring_SpeakerDriver", new Color(0.02f, 0.02f, 0.02f), 0.8f, 0f, false);

        // Mesh-uri
        float innerR = R * 0.68f;
        const float ringDepth = 2f;
        var ringMesh = SaveMesh(RingMesh(R, innerR, ringDepth, 72), GenDir + "/Mesh_StageRing.asset");
        var discMesh = SaveMesh(DiscMesh(innerR, 64), GenDir + "/Mesh_StageRingDisc.asset");
        // Turnurile pornesc de la sol si trec cu 2 m peste aripi, ca sa se vada de unde atarna boxele
        float towerH = h0 + 3f * tierH + 2f * (tierH * 0.4f) + 2f;
        var towerMesh = SaveMesh(TowerMesh(towerH, 0.6f), GenDir + "/Mesh_StageRingTower.asset");
        var neonTowerMesh = SaveMesh(TowerMesh(6f, 0.6f), GenDir + "/Mesh_NeonTower.asset");

        var root = new GameObject("Stage_Ring");

        // Platforma
        var deckW = 2f * MapX(-0.72f, R, W);
        Box(root.transform, "Deck", new Vector3(0, h0 * 0.5f, 0), new Vector3(Mathf.Abs(deckW), h0, 6f), dark, true);

        // Inelul + ecranul rotund
        float ringY = h0 + 0.4f * D;
        var ring = new GameObject("Ring");
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0, ringY, -2.8f);
        var ringFrame = MeshObj(ring.transform, "Ring_Frame", ringMesh, roseGold, Vector3.zero);
        ringFrame.AddComponent<MeshCollider>().sharedMesh = ringMesh;
        MeshObj(ring.transform, "LED_RingScreen", discMesh, ringScreen, new Vector3(0, 0, 0.1f));

        // Becuri pe inel (doar cele de deasupra platformei)
        var bulbs = new GameObject("Bulbs");
        bulbs.transform.SetParent(ring.transform, false);
        // Becuri pe marginea exterioara, ca o coroana
        float bulbR = R - 0.25f;
        const int bulbCount = 36;
        for (int i = 0; i < bulbCount; i++)
        {
            float a = i / (float)bulbCount * Mathf.PI * 2f;
            var pos = new Vector3(Mathf.Cos(a) * bulbR, Mathf.Sin(a) * bulbR, ringDepth * 0.5f + 0.05f);
            if (ringY + pos.y < h0 + 0.3f) continue;
            Sphere(bulbs.transform, "Bulb_" + i, pos, 0.38f, bulb);
        }

        // Panouri pe fata inelului (linii radiale inchise la culoare)
        var panels = new GameObject("Panels");
        panels.transform.SetParent(ring.transform, false);
        const int panelCount = 24;
        float panelR = (R - 0.5f + innerR) * 0.5f;
        for (int i = 0; i < panelCount; i++)
        {
            float a = i / (float)panelCount * Mathf.PI * 2f;
            var line = Box(panels.transform, "PanelLine_" + i,
                new Vector3(Mathf.Cos(a) * panelR, Mathf.Sin(a) * panelR, ringDepth * 0.5f + 0.02f),
                new Vector3(0.08f, R - 0.5f - innerR, 0.04f), dark, false);
            line.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f);
        }

        // Punct de prindere pentru mascota oficiala (modelul il primiti de la organizatori)
        var mascot = new GameObject("MascotAnchor");
        mascot.transform.SetParent(ring.transform, false);
        mascot.transform.localPosition = new Vector3(0, R, 0);

        // Puncte pentru palmierii de la baza inelului
        var palms = new GameObject("PalmAnchors");
        palms.transform.SetParent(root.transform, false);
        foreach (float px in new[] { -R * 0.75f, -R * 0.45f, R * 0.45f, R * 0.75f })
        {
            var pa = new GameObject("PalmAnchor");
            pa.transform.SetParent(palms.transform, false);
            pa.transform.localPosition = new Vector3(px, h0, -1.2f);
        }

        // Aripi in trepte (stanga si dreapta, simetric)
        // Pozitiile sunt luate din poza, in unitati de diametru al inelului (u).
        float[,] rows =
        {
            // uStart, uEnd, treapta (0 jos, 1 mijloc, 2 sus)
            { -2.09f, -0.72f, 0 },
            { -1.73f, -0.52f, 1 },
            { -1.30f, -0.99f, 2 },
            { -0.89f, -0.52f, 2 },
        };
        var wings = new GameObject("Wings");
        wings.transform.SetParent(root.transform, false);
        var pyro = new GameObject("PyroPoints");
        pyro.transform.SetParent(root.transform, false);
        int pyroIndex = 0;

        foreach (float side in new[] { -1f, 1f })
        {
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                float x1 = MapX(rows[r, 0], R, W) * side;
                float x2 = MapX(rows[r, 1], R, W) * side;
                int tier = (int)rows[r, 2];
                float baseY = h0 + tier * (tierH + gap);
                float topY = baseY + tierH;
                float z = -1f - tier * 0.6f;
                float cx = (x1 + x2) * 0.5f;
                float w = Mathf.Abs(x2 - x1);
                string n = (side < 0 ? "L" : "R") + "_Treapta" + tier + "_" + r;

                // Structura neagra de la sol pana sus
                Box(wings.transform, n + "_Frame", new Vector3(cx, topY * 0.5f, z), new Vector3(w, topY, 1f), dark, true);

                // Ecranul de pe fata treptei
                var led = GameObject.CreatePrimitive(PrimitiveType.Quad);
                led.name = n + "_LED";
                Object.DestroyImmediate(led.GetComponent<Collider>());
                led.transform.SetParent(wings.transform, false);
                led.transform.localPosition = new Vector3(cx, baseY + tierH * 0.5f, z + 0.51f);
                led.transform.localRotation = Quaternion.Euler(0, 180, 0);
                led.transform.localScale = new Vector3(w - 0.2f, tierH - 0.15f, 1f);
                // Fiecare ecran arata clipul intreg (16:9): repetat pe ecranele late,
                // decupat pe centru pe cele inguste.
                WingPanelUV(led.transform.localScale.x, led.transform.localScale.y, out var tiling, out var offset);
                led.GetComponent<Renderer>().sharedMaterial = PanelMat("M_LED_Wing_" + n, wingRT, tiling, offset);
                led.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                // Lumini rotunde pe muchia de sus
                int dots = Mathf.Max(2, Mathf.FloorToInt(w / 1.2f));
                for (int d = 0; d <= dots; d++)
                {
                    float dx = Mathf.Lerp(Mathf.Min(x1, x2) + 0.2f, Mathf.Max(x1, x2) - 0.2f, d / (float)dots);
                    Sphere(wings.transform, n + "_Dot" + d, new Vector3(dx, topY + 0.15f, z + 0.45f), 0.2f, dot);
                }

                // Puncte pentru pirotehnie/CO2 pe treptele de jos
                if (tier == 0)
                {
                    foreach (float t in new[] { 0.25f, 0.75f })
                    {
                        var pp = new GameObject("PyroPoint_" + pyroIndex++);
                        pp.transform.SetParent(pyro.transform, false);
                        pp.transform.localPosition = new Vector3(Mathf.Lerp(x1, x2, t), topY + 0.3f, z);
                    }
                }
            }

            // Turn de truss in spatele aripii
            string sn = side < 0 ? "L" : "R";
            float tx = MapX(-0.75f, R, W) * side;
            // Turnul sta pe sol, IN FATA aripilor (nu ascuns in spatele lor)
            var tower = MeshObj(root.transform, sn + "_Tower", towerMesh, ringMetal,
                new Vector3(tx, 0f, 0f));
            var tcol = tower.AddComponent<BoxCollider>();
            tcol.center = new Vector3(0, towerH * 0.5f, 0);
            tcol.size = new Vector3(0.7f, towerH, 0.7f);
            // Grila de lumini in varful turnului
            for (int gx = -1; gx <= 1; gx++)
            for (int gy = 0; gy < 3; gy++)
                Box(tower.transform, "GridLight_" + gx + "_" + gy,
                    new Vector3(gx * 0.45f, towerH - gy * 0.45f, 0.45f), new Vector3(0.28f, 0.28f, 0.2f), bulb, false);

            // Boxe line-array agatate de o grinda care iese din varful turnului
            float beamY = towerH + 0.2f;
            const float speakerZ = 1.2f;
            Box(root.transform, sn + "_FlyBeam", new Vector3(tx, beamY, (speakerZ + 0.4f) * 0.5f),
                new Vector3(0.3f, 0.3f, speakerZ + 0.7f), ringMetal, false);
            float arrayTop = beamY - 0.7f;
            foreach (float cxo in new[] { -0.4f, 0.4f })
                Box(root.transform, sn + "_Cable", new Vector3(tx + cxo, (beamY + arrayTop) * 0.5f, speakerZ),
                    new Vector3(0.03f, beamY - arrayTop, 0.03f), ringMetal, false);
            LineArray(root.transform, sn + "_LineArray", new Vector3(tx, arrayTop, speakerZ), 8,
                cabMat, grilleMat, driverMat, ringMetal);

            // Turn cu tuburi neon roz pe latura zonei de public
            var nt = MeshObj(root.transform, sn + "_NeonTower", neonTowerMesh, ringMetal,
                new Vector3(side * (W - 1f), 0, 11f));
            var ncol = nt.AddComponent<BoxCollider>();
            ncol.center = new Vector3(0, 3f, 0);
            ncol.size = new Vector3(0.7f, 6f, 0.7f);
            foreach (float off in new[] { -0.32f, 0.32f })
                Box(nt.transform, "NeonTube", new Vector3(off, 3.2f, 0.32f), new Vector3(0.08f, 5f, 0.08f), pinkNeon, false);
        }

        // Puncte de pirotehnie si pe fata platformei
        for (int i = 0; i < 4; i++)
        {
            var pp = new GameObject("PyroPoint_" + pyroIndex++);
            pp.transform.SetParent(pyro.transform, false);
            float x = Mathf.Lerp(-Mathf.Abs(deckW) * 0.4f, Mathf.Abs(deckW) * 0.4f, i / 3f);
            pp.transform.localPosition = new Vector3(x, h0 + 0.1f, 2.6f);
        }

        // Zona publicului: bariera in fata scenei
        var crowd = new GameObject("CrowdArea");
        crowd.transform.SetParent(root.transform, false);
        float barrierHalf = Mathf.Abs(deckW) * 0.5f + 2f;
        for (float bx = -barrierHalf; bx < barrierHalf - 0.01f; bx += 2f)
        {
            float cxb = bx + 1f;
            Box(crowd.transform, "Barrier", new Vector3(cxb, 0.55f, 4.8f), new Vector3(1.95f, 1.1f, 0.06f), barrierMat, true);
            Box(crowd.transform, "BarrierFoot", new Vector3(cxb, 0.04f, 5.1f), new Vector3(1.95f, 0.08f, 0.6f), barrierMat, false);
        }

        // Cortul de sunet (FOH) in mijlocul publicului
        var foh = new GameObject("FOH");
        foh.transform.SetParent(crowd.transform, false);
        foh.transform.localPosition = new Vector3(0, 0, 14f);
        Box(foh.transform, "Platform", new Vector3(0, 0.2f, 0), new Vector3(4f, 0.4f, 4f), dark, true);
        Box(foh.transform, "Roof", new Vector3(0, 3.1f, 0), new Vector3(4.6f, 0.2f, 4.6f), dark, false);
        foreach (var c in new[] { new Vector2(-1.9f, -1.9f), new Vector2(1.9f, -1.9f), new Vector2(1.9f, 1.9f), new Vector2(-1.9f, 1.9f) })
            Box(foh.transform, "Post", new Vector3(c.x, 1.7f, c.y), new Vector3(0.12f, 2.8f, 0.12f), ringMetal, true);
        Box(foh.transform, "Desk", new Vector3(0, 0.85f, -0.8f), new Vector3(2.6f, 0.9f, 0.9f), dark, false);
        Box(foh.transform, "DeskScreens", new Vector3(0, 1.45f, -1.0f), new Vector3(2.2f, 0.4f, 0.05f), fohScreen, false);

        // Masa DJ alba in centru
        Box(root.transform, "DJ_Desk", new Vector3(0, h0 + 0.55f, 1.2f), new Vector3(2f, 1.1f, 0.8f), djWhite, true);

        // Video playere pentru ecrane: tragi un clip video in campul "Video Clip"
        var video = new GameObject("Video");
        video.transform.SetParent(root.transform, false);
        AddVideo(video.transform, "Video_Wings", wingRT, WingTexture());
        AddVideo(video.transform, "Video_Ring", ringRT, RadialTexture());

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();

        if (p.pozitie != StageRingWizard.Pozitie.DoarPrefab)
            PlaceInScene(p.pozitie);

        Debug.Log("Scena cu inel creata: " + PrefabPath + ". Ctrl+S ca sa salvezi scena.");
    }

    static void PlaceInScene(StageRingWizard.Pozitie poz)
    {
        Vector3 pos; float rotY; string oldStage, greyPrefix;
        switch (poz)
        {
            case StageRingWizard.Pozitie.BeachPlease_A:
                pos = new Vector3(-16, 0, -19); rotY = 0; oldStage = "StageA_BeachPlease"; greyPrefix = "StageA"; break;
            case StageRingWizard.Pozitie.Essence_B:
                pos = new Vector3(26, 0, 8); rotY = 240; oldStage = "StageB_Essence"; greyPrefix = "StageB"; break;
            default:
                pos = new Vector3(3, 0, -22); rotY = 0; oldStage = "StageC_Nibiru"; greyPrefix = "StageC"; break;
        }

        var stages = GameObject.Find("_Stages");
        if (stages == null)
        {
            stages = new GameObject("_Stages");
            Undo.RegisterCreatedObjectUndo(stages, "Scena cu inel");
        }

        string instName = "Stage_Ring_" + greyPrefix;
        var old = stages.transform.Find(instName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(go, "Scena cu inel");
        go.name = instName;
        go.transform.SetParent(stages.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0, rotY, 0);

        Deactivate(stages.transform.Find(oldStage));
        var grey = GameObject.Find("_Greybox");
        if (grey != null)
        {
            Deactivate(grey.transform.Find(greyPrefix + "_Platforma"));
            Deactivate(grey.transform.Find(greyPrefix + "_LED"));
        }

        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;
    }

    static void Deactivate(Transform t)
    {
        if (t == null) return;
        Undo.RecordObject(t.gameObject, "Scena cu inel");
        t.gameObject.SetActive(false);
    }

    // Transforma pozitia din poza (u, in diametre de inel; marginea inelului = -0.5)
    // in metri, astfel incat aripa se termina la "jumatateLatime".
    static float MapX(float u, float R, float W)
    {
        float t = (Mathf.Abs(u) - 0.5f) / (2.09f - 0.5f);
        float x = R + t * (W - R);
        return u < 0 ? -x : x;
    }

    // ---------------------------------------------------------------- obiecte

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static void Sphere(Transform parent, string name, Vector3 pos, float size, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * size;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static GameObject MeshObj(Transform parent, string name, Mesh mesh, Material m, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    // Boxa line-array: 8 cutii agatate una sub alta, curbate in J, cu grila si difuzoare,
    // plus un AudioSource 3D (sunetul iese din ea).
    static void LineArray(Transform parent, string name, Vector3 topPos, int cabinets,
        Material cab, Material grille, Material driver, Material rig)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = topPos;

        const float cabH = 0.42f, cabW = 1.1f, cabD = 0.7f;
        Box(go.transform, "FlyBar", new Vector3(0, 0.07f, 0), new Vector3(cabW + 0.2f, 0.12f, cabD), rig, false);

        float y = 0f, z = 0f;
        for (int i = 0; i < cabinets; i++)
        {
            float tilt = i < 3 ? 0f : (i - 2) * 3f; // cele de jos se inclina spre public
            var c = new GameObject("Cabinet_" + i);
            c.transform.SetParent(go.transform, false);
            c.transform.localPosition = new Vector3(0, y - cabH * 0.5f, z);
            c.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
            Box(c.transform, "Body", Vector3.zero, new Vector3(cabW, cabH - 0.02f, cabD), cab, true);
            Box(c.transform, "Grille", new Vector3(0, 0, cabD * 0.5f + 0.006f),
                new Vector3(cabW - 0.08f, cabH - 0.1f, 0.01f), grille, false);
            foreach (float dx in new[] { -0.28f, 0.28f })
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                d.name = "Driver";
                Object.DestroyImmediate(d.GetComponent<Collider>());
                d.transform.SetParent(c.transform, false);
                d.transform.localPosition = new Vector3(dx, 0, cabD * 0.5f + 0.014f);
                d.transform.localRotation = Quaternion.Euler(90, 0, 0);
                d.transform.localScale = new Vector3(0.24f, 0.005f, 0.24f);
                d.GetComponent<Renderer>().sharedMaterial = driver;
            }
            y -= cabH * Mathf.Cos(tilt * Mathf.Deg2Rad);
            z -= cabH * Mathf.Sin(tilt * Mathf.Deg2Rad) * 0.5f;
        }

        var audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = true;
        audio.loop = true;
        audio.spatialBlend = 1f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = 6f;
        audio.maxDistance = 60f;
        audio.dopplerLevel = 0f;
        audio.spread = 60f;
    }

    static void AddVideo(Transform parent, string name, RenderTexture rt, Texture placeholder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var vp = go.AddComponent<VideoPlayer>();
        vp.playOnAwake = true;
        vp.isLooping = true;
        vp.source = VideoSource.VideoClip;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.audioOutputMode = VideoAudioOutputMode.None;
        var sv = go.AddComponent<ScreenVideo>();
        sv.placeholder = placeholder;
    }

    // Clipul 16:9 intreg pe un panou de w x h: de cate ori incape pe latime
    // (acceptand o mica deformare), altfel decupat pe centru.
    internal static void WingPanelUV(float w, float h, out Vector2 tiling, out Vector2 offset)
    {
        const float video = 16f / 9f;
        float a = w / h;
        int copies = Mathf.Max(1, Mathf.RoundToInt(a / video));
        if (copies > 1) { tiling = new Vector2(copies, 1f); offset = Vector2.zero; return; }
        if (a < video) { float t = a / video; tiling = new Vector2(t, 1f); offset = new Vector2((1f - t) * 0.5f, 0f); }
        else { float t = video / a; tiling = new Vector2(1f, t); offset = new Vector2(0f, (1f - t) * 0.5f); }
    }

    static RenderTexture GetRT(string name, int w, int h)
    {
        var path = GenDir + "/" + name + ".renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
        if (rt != null) return rt;
        rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = name };
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }

    static Material PanelMat(string name, Texture tex, Vector2 tiling, Vector2 offset)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(name.StartsWith("M_LED_") && Shader.Find("BeachPlease/LEDScreen") != null ? "BeachPlease/LEDScreen" : "Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", offset);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- materiale si texturi

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Generated");
    }

    static Material LitMat(string name, Color c, float smoothness, float metallic, bool doubleSided)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (doubleSided) m.SetFloat("_Cull", 0f);
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material EmissiveMat(string name, Color c, float intensity)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c * 0.3f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // Material de ecran: ii pui alta imagine in Base Map cand ai bannerele.
    static Material UnlitMat(string name, Texture2D tex)
    {
        var path = GenDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find(name.StartsWith("M_LED_") && Shader.Find("BeachPlease/LEDScreen") != null ? "BeachPlease/LEDScreen" : "Universal Render Pipeline/Unlit"));
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Texture2D RadialTexture()
    {
        var path = GenDir + "/T_RingScreen.asset";
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        const int s = 256;
        t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var center = new Color(1f, 0.92f, 1f);
        var mid = new Color(1f, 0.15f, 0.65f);
        var edge = new Color(0.35f, 0.05f, 0.6f);
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
            var c = d < 0.6f ? Color.Lerp(center, mid, d / 0.6f) : Color.Lerp(mid, edge, (d - 0.6f) / 0.4f);
            t.SetPixel(x, y, c);
        }
        t.Apply();
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static Texture2D WingTexture()
    {
        var path = GenDir + "/T_WingScreen.asset";
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        const int w = 256, h = 64;
        t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var blue = new Color(0.1f, 0.35f, 1f);
        var orange = new Color(1f, 0.45f, 0.05f);
        var red = new Color(0.9f, 0.05f, 0.3f);
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            var c = u < 0.5f ? Color.Lerp(blue, orange, u * 2f) : Color.Lerp(orange, red, (u - 0.5f) * 2f);
            for (int y = 0; y < h; y++)
            {
                float streak = Mathf.Abs(Mathf.Sin((x * 0.11f + y * 0.35f))) > 0.97f ? 0.5f : 0f;
                t.SetPixel(x, y, c + new Color(streak, streak, streak));
            }
        }
        t.Apply();
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    // ---------------------------------------------------------------- mesh-uri

    static Mesh SaveMesh(Mesh m, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
        EditorUtility.CopySerialized(m, existing);
        Object.DestroyImmediate(m);
        return existing;
    }

    // Inel gros (coroana circulara extrudata), cu fata spre +Z.
    static Mesh RingMesh(float outerR, float innerR, float depth, int seg)
    {
        var v = new List<Vector3>();
        var tri = new List<int>();
        float zf = depth * 0.5f, zb = -depth * 0.5f;
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            v.Add(dir * outerR + Vector3.forward * zf); // 0 fata, exterior
            v.Add(dir * innerR + Vector3.forward * zf); // 1 fata, interior
            v.Add(dir * outerR + Vector3.forward * zb); // 2 spate, exterior
            v.Add(dir * innerR + Vector3.forward * zb); // 3 spate, interior
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 4, b = (i + 1) * 4;
            Quad(tri, a + 0, a + 1, b + 1, b + 0); // fata
            Quad(tri, a + 3, a + 2, b + 2, b + 3); // spate
            Quad(tri, a + 2, a + 0, b + 0, b + 2); // exterior
            Quad(tri, a + 1, a + 3, b + 3, b + 1); // interior
        }
        var m = new Mesh { name = "StageRing" };
        m.SetVertices(v); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // Disc pentru ecranul rotund; UV-urile se citesc corect privind dinspre +Z (public).
    static Mesh DiscMesh(float r, int seg)
    {
        var v = new List<Vector3> { Vector3.zero };
        var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float x = Mathf.Cos(a), y = Mathf.Sin(a);
            v.Add(new Vector3(x * r, y * r, 0));
            uv.Add(new Vector2(0.5f - x * 0.5f, 0.5f + y * 0.5f));
        }
        for (int i = 1; i <= seg; i++) { tri.Add(0); tri.Add(i); tri.Add(i + 1); }
        var m = new Mesh { name = "StageRingDisc" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static void Quad(List<int> t, int a, int b, int c, int d)
    {
        t.Add(a); t.Add(b); t.Add(c);
        t.Add(a); t.Add(c); t.Add(d);
    }

    // Turn de truss vertical, cu baza in origine.
    static Mesh TowerMesh(float height, float w)
    {
        var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var parts = new List<CombineInstance>();
        float h = w * 0.5f;
        var corners = new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) };
        foreach (var c in corners)
            Bar(parts, cube, new Vector3(c.x, 0, c.y), new Vector3(c.x, height, c.y), 0.06f);
        int n = Mathf.Max(1, Mathf.CeilToInt(height / w));
        float step = height / n;
        for (int f = 0; f < 4; f++)
        {
            var c1 = corners[f];
            var c2 = corners[(f + 1) % 4];
            for (int i = 0; i < n; i++)
            {
                var p1 = i % 2 == 0 ? c1 : c2;
                var p2 = i % 2 == 0 ? c2 : c1;
                Bar(parts, cube, new Vector3(p1.x, i * step, p1.y), new Vector3(p2.x, (i + 1) * step, p2.y), 0.03f);
            }
        }
        var m = new Mesh { name = "StageRingTower", indexFormat = IndexFormat.UInt32 };
        m.CombineMeshes(parts.ToArray(), true, true);
        m.RecalculateBounds();
        return m;
    }

    static void Bar(List<CombineInstance> parts, Mesh cube, Vector3 p1, Vector3 p2, float thickness)
    {
        var d = p2 - p1;
        float len = d.magnitude;
        if (len < 0.0001f) return;
        var fwd = d / len;
        var up = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
        parts.Add(new CombineInstance
        {
            mesh = cube,
            transform = Matrix4x4.TRS((p1 + p2) * 0.5f, Quaternion.LookRotation(fwd, up),
                new Vector3(thickness, thickness, len))
        });
    }
}
#endif
