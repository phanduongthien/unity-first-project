using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Do nuoc vao ho Pond, them collider cho ho, thap da va MainHouse.
// Chi dung trong Editor. Bam lai bao nhieu lan cung duoc, Ctrl+Z duoc.
public static class EnvNhaNuocTool
{
    // ===== Chinh o day =====
    const float POND_WATER = 1.6f;      // mat nuoc cao bao nhieu trong ho (thanh ho cao 2.05)
    static readonly Color WATER_COLOR = new Color(0.10f, 0.32f, 0.36f, 0.80f); // so cuoi: 1 = duc, 0 = trong
    // =======================

    const string FOLDER = "Assets/_Data/Env/Nuoc";
    const string MAT_PATH = FOLDER + "/Nuoc.mat";
    const string POND_MESH_PATH = FOLDER + "/MatNuocHo.asset";
    const string PLANE_MESH_PATH = FOLDER + "/MatNuocVuong.asset";
    const string PREFAB_PATH = FOLDER + "/MatNuoc.prefab";
    const string WAVE_PATH = "Assets/TerrainDemoScene_HDRP/Prefabs/Water/Textures/Water_Normal.png";

    const string WATER_NAME = "MatNuoc";
    const string OLD_FLOOR_NAME = "DayHo"; // ban truoc co day ho cao sat mat nuoc nen player dung tren nuoc
    const string BLOCK_NAME = "ColliderNha";

    // Ho hinh chu U, ghep tu 3 o chu nhat (toa do rieng cua prefab Pond, do tu tim thanh ho)
    static readonly Rect[] pondShape =
    {
        Rect.MinMaxRect(-14.18f, -10.38f, 13.82f, 1.77f),
        Rect.MinMaxRect(-14.18f, 1.77f, -8.18f, 13.62f),
        Rect.MinMaxRect(7.82f, 1.77f, 13.82f, 13.62f),
    };

    [MenuItem("Tools/Moi truong/7. Nuoc vao ho va collider nha")]
    public static void BuildAll()
    {
        if (!Ready(out Renderer ground)) return;
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Nuoc va collider nha");

        float groundTop = ground.bounds.max.y;
        List<string> report = new List<string>();
        Transform[] all = Object.FindObjectsOfType<Transform>();

        foreach (Transform pond in all.Where(t => HasPart(t, "SM_Pond"))) FixPond(pond, groundTop, report);
        foreach (Transform tower in all.Where(t => HasPart(t, "SM_Outer_Castle"))) FixTower(tower, groundTop, report);
        FixHouse(groundTop, report);
        FixNegativeBoxes(report);

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[NhaNuoc] " + string.Join(" ", report) + " Nho bake lai NavMesh o Env roi Ctrl+S.");
    }

    [MenuItem("Tools/Moi truong/8. Them mot mat nuoc truoc mat")]
    public static void AddWater()
    {
        if (!Ready(out Renderer ground)) return;
        GameObject prefab = LoadWaterPrefab();
        if (prefab == null) return;

        GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : ground.bounds.center;
        pos.y = ground.bounds.max.y + 0.05f;
        water.transform.position = pos;
        Undo.RegisterCreatedObjectUndo(water, "Them mat nuoc");
        Selection.activeGameObject = water;
        Debug.Log("[NhaNuoc] Da them mat nuoc 10 x 10 m. Phim R de keo to, W de doi cho.");
    }

    // ---------- Ho nuoc ----------

    static void FixPond(Transform pond, float groundTop, List<string> report)
    {
        DropToGround(pond, groundTop - 0.05f);
        int walls = 0;
        foreach (MeshFilter part in Parts(pond, "SM_Pond"))
        {
            FitBox(part);
            walls++;
        }

        RemoveChild(pond, WATER_NAME);
        GameObject water = Child(pond, WATER_NAME);
        water.transform.localPosition = new Vector3(0f, POND_WATER, 0f);
        SetupWater(water, SaveMesh(POND_MESH_PATH, pondShape));

        // Day ho chinh la Ground: nuoc sau khoang 1 m, ngang nguc. Nhay vao duoc thi nhay ra duoc
        RemoveChild(pond, OLD_FLOOR_NAME);

        report.Add("Ho " + pond.name + ": co nuoc, " + walls + " collider thanh ho.");
    }

    static void SetupWater(GameObject water, Mesh mesh)
    {
        water.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = water.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = LoadWaterMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        water.AddComponent<WaterFlow>();
    }

    static GameObject LoadWaterPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
        if (prefab != null) return prefab;
        GameObject temp = new GameObject(WATER_NAME);
        SetupWater(temp, SaveMesh(PLANE_MESH_PATH, new[] { Rect.MinMaxRect(-5f, -5f, 5f, 5f) }));
        prefab = PrefabUtility.SaveAsPrefabAsset(temp, PREFAB_PATH);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    static Mesh SaveMesh(string path, Rect[] rects)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();
        foreach (Rect r in rects)
        {
            int start = vertices.Count;
            vertices.Add(new Vector3(r.xMin, 0f, r.yMin));
            vertices.Add(new Vector3(r.xMin, 0f, r.yMax));
            vertices.Add(new Vector3(r.xMax, 0f, r.yMax));
            vertices.Add(new Vector3(r.xMax, 0f, r.yMin));
            for (int i = start; i < start + 4; i++) uvs.Add(new Vector2(vertices[i].x, vertices[i].z)); // 1 don vi = 1 met
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        MakeFolder(FOLDER);
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.SetNormals(vertices.Select(v => Vector3.up).ToList());
        mesh.SetTangents(vertices.Select(v => new Vector4(1f, 0f, 0f, -1f)).ToList());
        mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // Material da co san thi dung lai, nen ban doi mau trong Inspector thoai mai
    static Material LoadWaterMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MAT_PATH);
        if (mat != null) return mat;

        MakeFolder(FOLDER);
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", WATER_COLOR);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.93f);
        mat.SetTextureScale("_BaseMap", Vector2.one * 0.2f);          // song to: 5 met mot vong
        mat.SetTextureScale("_DetailAlbedoMap", Vector2.one * 2.7f);  // song nho: chia nho tiep

        Texture2D wave = AssetDatabase.LoadAssetAtPath<Texture2D>(WAVE_PATH);
        if (wave != null)
        {
            mat.SetTexture("_BumpMap", wave);
            mat.SetFloat("_BumpScale", 0.35f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_DetailNormalMap", wave);
            mat.SetFloat("_DetailNormalMapScale", 0.3f);
            mat.EnableKeyword("_DETAIL_MULX2");
        }
        else Debug.LogWarning("[NhaNuoc] Khong thay " + WAVE_PATH + ", nuoc se phang lang.");

        // Trong suot, van giu vet nang loa tren mat nuoc
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_BlendModePreserveSpecular", 1f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.One);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetShaderPassEnabled("DepthOnly", false);
        mat.SetShaderPassEnabled("ShadowCaster", false);
        AssetDatabase.CreateAsset(mat, MAT_PATH);
        return mat;
    }

    // ---------- Thap da ----------

    static void FixTower(Transform tower, float groundTop, List<string> report)
    {
        // Bac thang dau tien o do cao 0.49, dat goc thap thap hon dat 0.3 thi buoc len vua chan
        DropToGround(tower, groundTop - 0.3f);
        int count = 0;
        foreach (string part in new[] { "SM_Outer_Castle", "SM_Battlement", "SM_Stair" })
            foreach (MeshFilter filter in Parts(tower, part))
            {
                // Hinh tron, co manh bi lat guong (scale am) nen phai dung MeshCollider
                FitMesh(filter);
                count++;
            }
        report.Add("Thap " + tower.name + ": " + count + " collider.");
    }

    // ---------- MainHouse ----------

    static void FixHouse(float groundTop, List<string> report)
    {
        HouseCtrl ctrl = Object.FindObjectOfType<HouseCtrl>();
        Transform house = ctrl == null ? null
            : ctrl.GetComponentsInChildren<Transform>().FirstOrDefault(t => HasPart(t, "SM_CGJ_Wall"));
        if (house == null)
        {
            report.Add("KHONG thay MainHouse.");
            return;
        }

        DropToGround(house, groundTop - 0.05f + 1.2f); // nen da an sau 1.2 duoi goc cua nha

        RemoveChild(house, BLOCK_NAME);
        GameObject block = Child(house, BLOCK_NAME);
        // Nen da: khoi nay cung la cho quai nham vao de danh nha (phai la BoxCollider)
        BoxCollider body = AddBox(block, new Vector3(-9.64f, -1.2f, -4.97f), new Vector3(9.74f, 0.35f, 4.41f));
        AddBox(block, new Vector3(-7.95f, 0.35f, -3.28f), new Vector3(8.55f, 0.9f, 3.22f)); // san go

        // Quai khong di xuyen qua nha
        NavMeshObstacle obstacle = block.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = body.center;
        obstacle.size = body.size;
        obstacle.carving = true;

        int count = 2;
        foreach (string part in new[] { "SM_CGJ_Wall", "SM_Pillar01b", "SM_Chimney", "SM_Castle_Roof" })
            foreach (MeshFilter filter in Parts(house, part))
            {
                if (part == "SM_Castle_Roof" || IsMirrored(filter.transform)) FitMesh(filter);
                else FitBox(filter);
                count++;
            }

        // Hop 10x10x10 cu lech voi nha: hai dau nha di xuyen duoc, cho trong lai bi chan
        foreach (BoxCollider old in ctrl.GetComponents<BoxCollider>())
        {
            Undo.RecordObject(old, "Collider nha");
            old.enabled = false;
        }
        SerializedObject data = new SerializedObject(ctrl);
        data.FindProperty("houseCollider").objectReferenceValue = body;
        data.ApplyModifiedProperties();
        report.Add("MainHouse: " + count + " collider.");
    }

    // ---------- Canh bao "BoxCollider does not support negative scale or size" ----------

    static void FixNegativeBoxes(List<string> report)
    {
        int flipped = 0;
        List<string> mirrored = new List<string>();
        foreach (BoxCollider box in Object.FindObjectsOfType<BoxCollider>())
        {
            Vector3 s = box.size;
            if (s.x < 0f || s.y < 0f || s.z < 0f)
            {
                Undo.RecordObject(box, "Collider nha");
                box.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                flipped++;
            }
            if (IsMirrored(box.transform)) mirrored.Add(box.name);
        }
        if (flipped > 0) report.Add("Sua " + flipped + " BoxCollider co size am.");
        if (mirrored.Count > 0)
            Debug.LogWarning("[NhaNuoc] " + mirrored.Count + " BoxCollider nam tren vat bi lat guong (scale am), chua sua: "
                + string.Join(", ", mirrored.Distinct().Take(15)));
    }

    // ---------- Dung chung ----------

    // t la goc cua mot cong trinh: co con truc tiep ten bat dau bang part
    static bool HasPart(Transform t, string part)
    {
        foreach (Transform child in t)
            if (child.name.StartsWith(part) && child.GetComponent<MeshFilter>() != null) return true;
        return false;
    }

    static IEnumerable<MeshFilter> Parts(Transform root, string part)
    {
        return root.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null && f.name.StartsWith(part)).ToArray();
    }

    // Chi ha xuong khi dang lo lung, khong keo len
    static void DropToGround(Transform root, float y)
    {
        if (root.position.y <= y + 0.01f) return;
        Undo.RecordObject(root, "Ha xuong dat");
        root.position = new Vector3(root.position.x, y, root.position.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(root);
    }

    static bool IsMirrored(Transform t)
    {
        Vector3 s = t.lossyScale;
        return s.x < 0f || s.y < 0f || s.z < 0f;
    }

    static void FitBox(MeshFilter filter)
    {
        BoxCollider box = filter.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(filter.gameObject);
        else Undo.RecordObject(box, "Collider nha");
        box.center = filter.sharedMesh.bounds.center;
        box.size = filter.sharedMesh.bounds.size;
    }

    static void FitMesh(MeshFilter filter)
    {
        MeshCollider mesh = filter.GetComponent<MeshCollider>();
        if (mesh == null) mesh = Undo.AddComponent<MeshCollider>(filter.gameObject);
        else Undo.RecordObject(mesh, "Collider nha");
        mesh.sharedMesh = filter.sharedMesh;
    }

    static BoxCollider AddBox(GameObject obj, Vector3 min, Vector3 max)
    {
        BoxCollider box = obj.AddComponent<BoxCollider>();
        box.center = (min + max) * 0.5f;
        box.size = max - min;
        return box;
    }

    static GameObject Child(Transform parent, string name)
    {
        GameObject child = new GameObject(name);
        child.layer = parent.gameObject.layer;
        child.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(child, "Nuoc va collider nha");
        return child;
    }

    static void RemoveChild(Transform parent, string name)
    {
        Transform old = parent.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    static void MakeFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        int cut = folder.LastIndexOf('/');
        MakeFolder(folder.Substring(0, cut));
        AssetDatabase.CreateFolder(folder.Substring(0, cut), folder.Substring(cut + 1));
    }

    static bool Ready(out Renderer ground)
    {
        ground = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Moi truong", "Tat Play truoc da, sua luc dang Play se mat het.", "OK");
            return false;
        }
        GameObject env = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Env");
        Transform found = env != null ? env.transform.Find("Ground") : null;
        if (found != null) ground = found.GetComponent<Renderer>();
        if (ground != null) return true;
        EditorUtility.DisplayDialog("Moi truong", "Khong thay Env/Ground. Mo SampleScene roi bam lai.", "OK");
        return false;
    }
}
