using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

// Dat cua hang vao map va cho quai di ra tu trong hang.
// Luoi hang trong _Data/Env/Hang la ban got nhe tu cac manh SM_entrance cua goi BillemotdonggulLavaTubePack,
// anh da van lay tu goi do nen dung xoa goi.
// Chi dung trong Editor. Bam lai bao nhieu lan cung duoc, Ctrl+Z duoc.
public static class EnvHangTool
{
    // ===== Chinh o day =====
    static readonly Vector3 POSITION = new Vector3(-6f, 0f, -93f); // giua mieng hang (Y tu lay theo mat dat)
    const float ANGLE = 180f;           // mieng hang quay ve phia nha
    const float DARK = 0.35f;           // do sang phan trong cua hang: 1 = nhu ben ngoai, 0 = den
    // =======================

    const string NAME = "CuaHang";
    const string SPAWN_NAME = "ChoRaQuai";
    const string FOLDER = "Assets/_Data/Env/Hang/";
    const string PREFAB_PATH = FOLDER + NAME + ".prefab";
    const string PACK = "Assets/BillemotdonggulLavaTubePack/Prefabs/";
    const string GROUND_MAT = "Assets/_Data/Env/Ground/Dat_Da.mat";

    // Toa do rieng cua hang: Z = 0 la mieng hang, Z tang la di vao trong
    static readonly Vector3 spawnLocal = new Vector3(1.5f, 0f, 20f);

    // Vach da quai khong di qua duoc (nhin tu tren xuong)
    static readonly Rect[] blocks =
    {
        Rect.MinMaxRect(-13.5f, 0f, -2.2f, 4f),
        Rect.MinMaxRect(-13.5f, 4f, -3.5f, 14f),
        Rect.MinMaxRect(-14f, 14f, -7.5f, 24f),
        Rect.MinMaxRect(5.2f, 0f, 10.5f, 4f),
        Rect.MinMaxRect(6.2f, 4f, 11f, 12f),
        Rect.MinMaxRect(8.2f, 12f, 11f, 24f),
        Rect.MinMaxRect(-14f, 24f, 13f, 35f),
    };

    class Part
    {
        public string mesh, source;
        public bool dark, solid;
        public Part(string mesh, string source, bool dark, bool solid)
        {
            this.mesh = mesh; this.source = source; this.dark = dark; this.solid = solid;
        }
    }

    // Luoi nao dung anh da cua prefab nao trong goi
    static readonly Part[] parts =
    {
        new Part("Hang_Tran_Ngoai", "SM_Ceiling05A", false, true),
        new Part("Hang_Vach_Ngoai", "SM_Wall05B", false, true),
        new Part("Hang_Nen_Ngoai", "SM_Floor02A", false, false),
        new Part("Hang_Tran_Trong", "SM_Ceiling05B", true, true),
        new Part("Hang_Ngoai_Tran_Trong", "SM_Ceiling05B", false, true),
        new Part("Hang_Tran_Trong2", "SM_Ceiling05D", true, true),
        new Part("Hang_Ngoai_Tran_Trong2", "SM_Ceiling05D", false, true),
        new Part("Hang_Vach_Trong", "SM_Wall05A", true, true),
        new Part("Hang_Ngoai_Vach_Trong", "SM_Wall05A", false, true),
        new Part("Hang_Nen_Trong", "SM_Floor02B", true, false),
        new Part("Hang_Man_Toi", null, true, true),
        new Part("Hang_Da_Sau", null, false, true),
    };

    [MenuItem("Tools/Moi truong/9. Cua hang cho quai di ra")]
    public static void Build()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Cua hang", "Tat Play roi bam lai.", "OK");
            return;
        }
        EnemySpawning spawning = Object.FindObjectOfType<EnemySpawning>();
        GameObject groundObj = GameObject.Find("Env/Ground");
        Renderer ground = groundObj != null ? groundObj.GetComponent<Renderer>() : null;
        if (spawning == null || ground == null)
        {
            EditorUtility.DisplayDialog("Cua hang",
                "Scene dang mo khong co EnemySpawning hoac Env/Ground. Mo SampleScene (khong phai Demo) roi bam lai.", "OK");
            return;
        }

        GameObject prefab = BuildPrefab();
        if (prefab == null) return;

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Dat cua hang");

        // Da co hang thi giu nguyen cho dang dat, chi lam moi hinh
        Vector3 pos = POSITION;
        Quaternion rot = Quaternion.Euler(0f, ANGLE, 0f);
        GameObject old = GameObject.Find("/" + NAME);
        if (old != null)
        {
            pos = old.transform.position;
            rot = old.transform.rotation;
            Undo.DestroyObjectImmediate(old);
        }
        pos.y = ground.bounds.max.y;

        // De ngoai Env de NavMeshSurface khong bake len noc hang
        GameObject cave = (GameObject)PrefabUtility.InstantiatePrefab(prefab, spawning.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(cave, "Dat cua hang");
        cave.transform.SetPositionAndRotation(pos, rot);

        Transform spawnPoint = cave.transform.Find(SPAWN_NAME);
        SerializedObject data = new SerializedObject(spawning);
        data.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
        data.ApplyModifiedProperties();

        int removed = ClearPlants(cave.transform);

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(cave.scene);
        Selection.activeGameObject = cave;
        Debug.Log("[CuaHang] Da dat hang tai " + pos + ", bo " + removed
            + " cum co cay nam trong hang. Quai sinh ra tai " + spawnPoint.position + ". Nho Ctrl+S.", cave);

        if (!NavMesh.SamplePosition(spawnPoint.position, out NavMeshHit _, 2f, NavMesh.AllAreas))
            Debug.LogWarning("[CuaHang] Trong hang chua co NavMesh nen quai se dung im. Chon Env, bam Bake o NavMeshSurface.", cave);
    }

    // ---------- Prefab ----------

    static GameObject BuildPrefab()
    {
        GameObject root = new GameObject(NAME);
        try
        {
            Transform model = Child(root.transform, "DaHang");
            foreach (Part part in parts)
            {
                Mesh mesh = LoadMesh(FOLDER + part.mesh + ".obj");
                Material mat = LoadMaterial(part);
                if (mesh == null || mat == null)
                {
                    EditorUtility.DisplayDialog("Cua hang", "Thieu luoi hoac material cho " + part.mesh
                        + ". Xem Console.", "OK");
                    return null;
                }
                Transform obj = Child(model, part.mesh);
                obj.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = obj.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                if (part.mesh == "Hang_Man_Toi") renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (part.solid) obj.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            Transform holder = Child(root.transform, "ChanQuai");
            foreach (Rect r in blocks)
            {
                NavMeshObstacle block = Child(holder, "Vach").gameObject.AddComponent<NavMeshObstacle>();
                block.shape = NavMeshObstacleShape.Box;
                block.center = new Vector3(r.center.x, 1.5f, r.center.y);
                block.size = new Vector3(r.width, 4f, r.height);
                block.carving = true;
            }

            Child(root.transform, SPAWN_NAME).localPosition = spawnLocal;
            return PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static Transform Child(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static Mesh LoadMesh(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[CuaHang] Khong thay " + path);
            return null;
        }
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
    }

    static Material LoadMaterial(Part part)
    {
        if (part.mesh == "Hang_Man_Toi")
            return Copy("Man_Toi", null, mat => mat.SetColor("_BaseColor", Color.black));

        if (part.mesh == "Hang_Da_Sau")
        {
            Material soil = AssetDatabase.LoadAssetAtPath<Material>(GROUND_MAT);
            if (soil == null) { Debug.LogError("[CuaHang] Khong thay " + GROUND_MAT); return null; }
            return Copy("Da_Sau", soil, mat => mat.SetTextureScale("_BaseMap", Vector2.one));
        }

        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PACK + part.source + ".prefab");
        Renderer renderer = source != null ? source.GetComponentInChildren<Renderer>() : null;
        Material rock = renderer != null ? renderer.sharedMaterial : null;
        if (rock == null) { Debug.LogError("[CuaHang] Khong thay material cua " + PACK + part.source); return null; }
        if (!part.dark) return rock;
        return Copy("Toi_" + part.source, rock, mat => mat.SetColor("_BaseColor", new Color(DARK, DARK, DARK, 1f)));
    }

    static Material Copy(string name, Material from, System.Action<Material> setup)
    {
        string path = FOLDER + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = from != null ? new Material(from) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        setup(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ---------- Don co cay ----------

    // Bo co cay nam trong hang va ngay truoc mieng hang
    static int ClearPlants(Transform cave)
    {
        GameObject plants = GameObject.Find("/CoCay");
        if (plants == null) return 0;
        List<GameObject> remove = new List<GameObject>();
        foreach (Transform group in plants.transform)
        {
            float margin = group.name == "Cay" ? 1.5f : 0f;
            foreach (Transform plant in group)
            {
                Vector3 p = cave.InverseTransformPoint(plant.position);
                bool inside = p.x > -15f - margin && p.x < 13f + margin && p.z > -1f && p.z < 36f + margin;
                bool front = group.name != "Co" && p.x > -8f && p.x < 10f && p.z > -9f && p.z <= -1f;
                if (inside || front) remove.Add(plant.gameObject);
            }
        }
        foreach (GameObject plant in remove) Undo.DestroyObjectImmediate(plant);
        return remove.Count;
    }
}
