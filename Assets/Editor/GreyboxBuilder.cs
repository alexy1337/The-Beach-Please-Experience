// Pune acest fisier in Assets/Editor/ (creeaza folderul daca nu exista).
// Apoi in Unity: meniul de sus "Beach Please" -> "Creeaza Greybox".
// Ctrl+Z anuleaza tot dintr-o data.
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GreyboxBuilder
{
    struct Piece
    {
        public string name; public PrimitiveType type;
        public Vector3 pos; public float rotY; public Vector3 scale;
        public Color color; public bool collider;
        public Piece(string n, PrimitiveType t, Vector3 p, float r, Vector3 s, Color c, bool col = true)
        { name = n; type = t; pos = p; rotY = r; scale = s; color = c; collider = col; }
    }

    static readonly Color Gri = new Color(0.6f, 0.6f, 0.6f);
    static readonly Color Scena = new Color(0.55f, 0.35f, 0.75f);
    static readonly Color Led = new Color(0.15f, 0.15f, 0.2f);
    static readonly Color Interactiv = new Color(0.2f, 0.75f, 0.8f);
    static readonly Color Referinta = new Color(1f, 0.85f, 0.2f);

    [MenuItem("Beach Please/Creeaza Greybox")]
    public static void Build()
    {
        var existing = GameObject.Find("_Greybox");
        if (existing != null &&
            !EditorUtility.DisplayDialog("Greybox exista deja",
                "Exista deja un obiect _Greybox in scena. Il inlocuiesc?", "Da, inlocuieste", "Nu"))
            return;
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        var root = new GameObject("_Greybox");
        Undo.RegisterCreatedObjectUndo(root, "Creeaza Greybox");

        var pieces = new[]
        {
            // Hub (giratoriul de langa E)
            new Piece("Hub_Disc", PrimitiveType.Cylinder, new Vector3(0, 0.025f, 0), 0, new Vector3(8, 0.025f, 8), Gri, false),
            new Piece("Hub_Totem", PrimitiveType.Cube, new Vector3(0, 1.1f, 0), 0, new Vector3(0.6f, 2.2f, 0.2f), Gri),

            // Scena A - Beach, Please! Stage
            new Piece("StageA_Platforma", PrimitiveType.Cube, new Vector3(-16, 0.6f, -19), 0, new Vector3(12, 1.2f, 6), Scena),
            new Piece("StageA_LED", PrimitiveType.Cube, new Vector3(-16, 3.7f, -21.8f), 0, new Vector3(10, 5, 0.2f), Led),

            // Scena C - Nibiru Arena
            new Piece("StageC_Platforma", PrimitiveType.Cube, new Vector3(3, 0.6f, -22), 0, new Vector3(12, 1.2f, 6), Scena),
            new Piece("StageC_LED", PrimitiveType.Cube, new Vector3(3, 3.7f, -24.8f), 0, new Vector3(10, 5, 0.2f), Led),

            // Scena B - Essence Stage
            new Piece("StageB_Platforma", PrimitiveType.Cube, new Vector3(26, 0.6f, 8), 240, new Vector3(12, 1.2f, 6), Scena),
            new Piece("StageB_LED", PrimitiveType.Cube, new Vector3(28.4f, 3.7f, 9.4f), 240, new Vector3(10, 5, 0.2f), Led),

            // DJ booth (piata din fata Essence) si bar (piata cu palmieri de la Nibiru)
            new Piece("DJ_Masa", PrimitiveType.Cube, new Vector3(20, 0.475f, 2), 45, new Vector3(1.8f, 0.95f, 0.8f), Interactiv),
            new Piece("Bar_Tejghea", PrimitiveType.Cube, new Vector3(8, 0.525f, -16), 90, new Vector3(4, 1.05f, 0.6f), Interactiv),

            // Intrarea de langa mare
            new Piece("Arc_Stalp_St", PrimitiveType.Cube, new Vector3(21, 2.25f, -23), 0, new Vector3(0.5f, 4.5f, 0.5f), Gri),
            new Piece("Arc_Stalp_Dr", PrimitiveType.Cube, new Vector3(27, 2.25f, -23), 0, new Vector3(0.5f, 4.5f, 0.5f), Gri),
            new Piece("Arc_Grinda", PrimitiveType.Cube, new Vector3(24, 4.25f, -23), 0, new Vector3(6.5f, 0.5f, 0.5f), Gri),
            new Piece("Scanner", PrimitiveType.Cylinder, new Vector3(22.5f, 0.575f, -24), 0, new Vector3(0.3f, 0.575f, 0.3f), Interactiv),

            // Om de referinta, 1.8 m
            new Piece("Om_Referinta", PrimitiveType.Capsule, new Vector3(24, 0.9f, -24), 0, new Vector3(0.5f, 0.9f, 0.5f), Referinta),
        };

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var p in pieces)
        {
            var go = GameObject.CreatePrimitive(p.type);
            Undo.RegisterCreatedObjectUndo(go, "Creeaza Greybox");
            go.name = p.name;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = p.pos;
            go.transform.localRotation = Quaternion.Euler(0, p.rotY, 0);
            go.transform.localScale = p.scale;

            if (!p.collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            if (shader != null)
            {
                var mat = new Material(shader);
                mat.SetColor("_BaseColor", p.color);
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Greybox creat: " + pieces.Length + " obiecte in _Greybox. Ctrl+S ca sa salvezi scena.");
    }
}
#endif
