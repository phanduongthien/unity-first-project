using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Menu 10: nui va dat rung bao quanh map, chi de nhin. Mep map co tuong vo hinh chan nguoi choi.
// Menu 11: ngay va dem (object NgayDem, script DayNight).
// Ca hai nam ngoai Env nen khong phai bake lai NavMesh. Ctrl+Z duoc.
public static class EnvNuiDemTool
{
    // ===== Chinh o day =====
    static readonly Vector3 MOUNTAIN_SCALE = new Vector3(0.043f, 0.078f, 0.055f); // vong nui goc rong 16km, thu lai cho vua map
    const float MOUNTAIN_SINK = 13f;    // chan nui chim duoi dat bao nhieu met
    const float FLOOR_OUT = 260f;       // dat ngoai map rong ra bao nhieu met
    const int TREE_COUNT = 150;         // cay ngoai map
    const float TREE_OUT = 65f;         // cay moc cach mep map xa nhat bao nhieu met
    const float TREE_SPACING = 7f;
    const float TREE_MIN = 10f, TREE_MAX = 17f;
    const float WALL_INSIDE = 1f;       // tuong nam trong mep dat bao nhieu met
    const float WALL_HEIGHT = 60f, WALL_THICK = 6f; // day de dang luot nhanh cung khong lot qua
    const float CAMERA_FAR = 1000f;     // camera phai nhin xa hon day nui
    // =======================

    const string ROOT = "CanhXa";
    const string NIGHT_ROOT = "NgayDem";
    const string FOLDER = "Assets/_Data/Env/Nui";
    const string MODEL = "Assets/TerrainDemoScene_HDRP/Prefabs/Skybox/Models/SkyboxMountains0";
    const string TEXTURE = "Assets/TerrainDemoScene_HDRP/Prefabs/Skybox/Textures/SkyboxHorizon_Albedo.png";
    const string NIGHT_SKY = "Assets/RetroStyleGames/GasStation/Settings/NightSky/M_RSG_Sky_Night_BiRP.mat";
    const int IGNORE_RAYCAST = 2;       // tia ngam, dan cua thap di xuyen tuong, chi than nguoi bi chan

    [MenuItem("Tools/Moi truong/10. Nui xung quanh va tuong vo hinh")]
    public static void BuildMountains()
    {
        if (!EnvCanhQuanTool.Ready(out Renderer ground)) return;
        Material rock = LoadMountainMaterial();
        if (rock == null) return;

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Nui xung quanh");
        GameObject old = EnvCanhQuanTool.FindRoot(ROOT);
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject(ROOT);
        Undo.RegisterCreatedObjectUndo(root, "Nui xung quanh");

        Bounds area = ground.bounds;
        int mountains = AddMountains(root.transform, area, rock);
        AddFloor(root.transform, area, ground.sharedMaterial);
        int trees = AddTrees(root.transform, area);
        AddWalls(root.transform, area);
        foreach (Camera cam in Object.FindObjectsOfType<Camera>(true))
        {
            if (cam.targetTexture != null || cam.orthographic || cam.farClipPlane >= CAMERA_FAR) continue;
            Undo.RecordObject(cam, "Nui xung quanh");
            cam.farClipPlane = CAMERA_FAR;
        }

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[CanhXa] Xong: " + mountains + " day nui, " + trees + " cay ngoai map, 4 tuong vo hinh. Nho Ctrl+S.");
    }

    static int AddMountains(Transform root, Bounds area, Material rock)
    {
        Transform ring = NewChild(root, "Nui");
        ring.position = new Vector3(area.center.x, area.max.y - MOUNTAIN_SINK, area.center.z);
        ring.localScale = MOUNTAIN_SCALE;
        int count = 0;
        for (int i = 1; i <= 8; i++)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL + i + ".fbx");
            if (model == null)
            {
                Debug.LogWarning("[CanhXa] Khong thay " + MODEL + i + ".fbx");
                continue;
            }
            GameObject piece = (GameObject)PrefabUtility.InstantiatePrefab(model, ring);
            foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = Enumerable.Repeat(rock, renderer.sharedMaterials.Length).ToArray();
                NoShadow(renderer);
            }
            count++;
        }
        return count;
    }

    // Khung dat noi tiep Ground ra toi chan nui. Khong co Collider, chi de nhin
    static void AddFloor(Transform root, Bounds area, Material mat)
    {
        Mesh mesh = BuildFrame(area);
        EnvCanhQuanTool.MakeFolder(FOLDER);
        string path = FOLDER + "/DatNgoaiMap.asset";
        Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved != null)
        {
            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, path);
            saved = mesh;
        }
        saved.name = "DatNgoaiMap";
        EditorUtility.SetDirty(saved);
        AssetDatabase.SaveAssets();

        Transform floor = NewChild(root, "DatNgoaiMap");
        floor.position = new Vector3(area.center.x, area.max.y, area.center.z);
        floor.gameObject.AddComponent<MeshFilter>().sharedMesh = saved;
        MeshRenderer renderer = floor.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        NoShadow(renderer);
    }

    // 8 hinh chu nhat quanh map (o giua bo trong). UV noi tiep UV cua Ground nen hoa tiet dat khong bi lech co
    static Mesh BuildFrame(Bounds area)
    {
        float x = area.extents.x, z = area.extents.z;
        float[] xs = { -x - FLOOR_OUT, -x, x, x + FLOOR_OUT };
        float[] zs = { -z - FLOOR_OUT, -z, z, z + FLOOR_OUT };
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int j = 0; j < 4; j++)
        {
            for (int i = 0; i < 4; i++)
            {
                points.Add(new Vector3(xs[i], 0f, zs[j]));
                uvs.Add(new Vector2(xs[i] / (2f * x) + 0.5f, zs[j] / (2f * z) + 0.5f));
            }
        }
        for (int j = 0; j < 3; j++)
        {
            for (int i = 0; i < 3; i++)
            {
                if (i == 1 && j == 1) continue; // cho cua Ground
                int a = j * 4 + i;
                triangles.AddRange(new[] { a, a + 4, a + 1, a + 1, a + 4, a + 5 });
            }
        }
        Mesh mesh = new Mesh();
        mesh.name = "DatNgoaiMap";
        mesh.SetVertices(points);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    static int AddTrees(Transform root, Bounds area)
    {
        List<GameObject> prefabs = EnvCanhQuanTool.LoadAll(EnvCanhQuanTool.trees.Select(t => EnvCanhQuanTool.TREE + t + ".prefab"));
        if (prefabs.Count == 0) return 0;
        Transform holder = NewChild(root, "CayNgoaiMap");
        List<Vector3> used = new List<Vector3>();
        for (int i = 0; i < 8000 && used.Count < TREE_COUNT; i++)
        {
            Vector3 pos = new Vector3(
                Random.Range(area.min.x - TREE_OUT, area.max.x + TREE_OUT), area.max.y,
                Random.Range(area.min.z - TREE_OUT, area.max.z + TREE_OUT));
            float outX = Mathf.Max(area.min.x - pos.x, pos.x - area.max.x);
            float outZ = Mathf.Max(area.min.z - pos.z, pos.z - area.max.z);
            float distance = Mathf.Max(outX, outZ);
            if (distance < 3f) continue;                                  // trong map, hoac sat mep qua
            if (Random.value < distance / TREE_OUT * 0.75f) continue;     // cang xa cang thua
            if (EnvCanhQuanTool.NearAny(used, pos, TREE_SPACING)) continue;

            GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];
            LODGroup lod = prefab.GetComponentInChildren<LODGroup>();
            float height = lod != null && lod.size > 0.1f ? lod.size : 25f;
            GameObject tree = EnvCanhQuanTool.Place(prefab, pos, Random.Range(TREE_MIN, TREE_MAX) / height, holder);
            foreach (Renderer renderer in tree.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (Collider collider in tree.GetComponentsInChildren<Collider>()) collider.enabled = false;
            used.Add(pos);
        }
        return used.Count;
    }

    static void AddWalls(Transform root, Bounds area)
    {
        Transform walls = NewChild(root, "TuongVoHinh");
        float x = area.extents.x - WALL_INSIDE + WALL_THICK * 0.5f;
        float z = area.extents.z - WALL_INSIDE + WALL_THICK * 0.5f;
        AddWall(walls, "Dong", area, new Vector3(x, 0f, 0f), new Vector3(WALL_THICK, WALL_HEIGHT, area.size.z + WALL_THICK * 2f));
        AddWall(walls, "Tay", area, new Vector3(-x, 0f, 0f), new Vector3(WALL_THICK, WALL_HEIGHT, area.size.z + WALL_THICK * 2f));
        AddWall(walls, "Bac", area, new Vector3(0f, 0f, z), new Vector3(area.size.x + WALL_THICK * 2f, WALL_HEIGHT, WALL_THICK));
        AddWall(walls, "Nam", area, new Vector3(0f, 0f, -z), new Vector3(area.size.x + WALL_THICK * 2f, WALL_HEIGHT, WALL_THICK));
    }

    static void AddWall(Transform walls, string name, Bounds area, Vector3 offset, Vector3 size)
    {
        Transform wall = NewChild(walls, name);
        wall.gameObject.layer = IGNORE_RAYCAST;
        wall.position = new Vector3(area.center.x, area.max.y + WALL_HEIGHT * 0.5f - 5f, area.center.z) + offset;
        wall.gameObject.AddComponent<BoxCollider>().size = size;
    }

    static Material LoadMountainMaterial()
    {
        Shader shader = Shader.Find("Game/NuiXa");
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE);
        if (shader == null || texture == null)
        {
            EditorUtility.DisplayDialog("Moi truong", "Thieu " + (shader == null ? FOLDER + "/NuiXa.shader" : TEXTURE), "OK");
            return null;
        }
        string path = FOLDER + "/Nui_Xa.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat; // giu nguyen cac so da chinh trong Inspector
        mat = new Material(shader);
        mat.SetTexture("_BaseMap", texture);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ---------- Ngay va dem ----------

    [MenuItem("Tools/Moi truong/11. Ngay va dem")]
    public static void BuildDayNight()
    {
        if (!EnvCanhQuanTool.Ready(out Renderer ground)) return;
        Light sun = RenderSettings.sun;
        if (sun == null) sun = Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (sun == null)
        {
            EditorUtility.DisplayDialog("Moi truong", "Scene khong co Directional Light. Bam menu 5 truoc.", "OK");
            return;
        }

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Ngay va dem");
        GameObject root = EnvCanhQuanTool.FindRoot(NIGHT_ROOT);
        DayNight dayNight = root != null ? root.GetComponent<DayNight>() : null;
        if (dayNight == null)
        {
            if (root == null)
            {
                root = new GameObject(NIGHT_ROOT);
                Undo.RegisterCreatedObjectUndo(root, "Ngay va dem");
            }
            dayNight = Undo.AddComponent<DayNight>(root);
        }
        Undo.RecordObject(dayNight, "Ngay va dem");
        dayNight.sun = sun;
        if (dayNight.nightSky == null) dayNight.nightSky = AssetDatabase.LoadAssetAtPath<Material>(NIGHT_SKY);
        if (dayNight.nightSky == null) Debug.LogWarning("[NgayDem] Khong thay " + NIGHT_SKY + ", ban dem se khong co sao");

        // Bam lai lan 2 thi giu nguyen den da keo cho khac
        dayNight.lamps.RemoveAll(l => l == null);
        if (dayNight.lamps.Count == 0)
        {
            Color warm = new Color(1f, 0.78f, 0.5f);
            AddLamp(dayNight, "Shop", ground.bounds.max.y, warm);
            AddLamp(dayNight, "Gara", ground.bounds.max.y, warm);
            AddLamp(dayNight, "MainHouse", ground.bounds.max.y, warm);
            AddLamp(dayNight, "CuaHang", ground.bounds.max.y, new Color(1f, 0.35f, 0.2f)); // cua hang quai: do
        }
        EditorUtility.SetDirty(dayNight);

        Undo.CollapseUndoOperations(undo);
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[NgayDem] Xong, " + dayNight.lamps.Count + " den. Bam Play roi keo thanh Hour cua NgayDem de xem thu ban dem. Nho Ctrl+S.");
    }

    static void AddLamp(DayNight dayNight, string building, float groundY, Color color)
    {
        GameObject target = Object.FindObjectsOfType<Transform>().Where(t => t.name == building)
            .Select(t => t.gameObject).OrderByDescending(g => g.GetComponentsInChildren<Renderer>().Length).FirstOrDefault();
        Renderer[] renderers = target != null ? target.GetComponentsInChildren<Renderer>() : new Renderer[0];
        if (renderers.Length == 0)
        {
            Debug.LogWarning("[NgayDem] Khong thay " + building + " nen khong dat den cho no");
            return;
        }
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);

        Transform lamp = NewChild(dayNight.transform, "Den_" + building);
        Undo.RegisterCreatedObjectUndo(lamp.gameObject, "Ngay va dem");
        lamp.position = new Vector3(bounds.center.x, groundY + 4.5f, bounds.center.z);
        Light light = lamp.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = Mathf.Min(Mathf.Max(bounds.extents.x, bounds.extents.z) + 10f, 28f);
        light.intensity = 0f; // DayNight bat len khi troi toi
        light.shadows = LightShadows.None;
        dayNight.lamps.Add(light);
    }

    static Transform NewChild(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static void NoShadow(Renderer renderer)
    {
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
