using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Rai co, bui, cay len Env/Ground va chinh mat troi, bau troi, suong mu.
// Chi dung trong Editor. Moi menu deu Ctrl+Z duoc.
public static class EnvCanhQuanTool
{
    // ===== Chinh o day =====
    const int PATCH_COUNT = 1500;       // so mang co (moi mang rong khoang 6m, 14 bui)
    const int BUSH_COUNT = 130;         // so bui cay thap
    const float TREE_SPACING = 7f;      // cay cach nhau it nhat bao nhieu met
    const float TREE_BORDER = 9f;       // vien cay sat mep dat rong bao nhieu met
    const int TREE_COUNT = 260;         // toi da bao nhieu cay o vien va o rung ngoai khu danh nhau
    const float GROVE_SPACING = 9f;     // cay trong rung cach nhau it nhat
    const float PLAY_MARGIN = 8f;       // rung cach khu danh nhau it nhat bao nhieu met
    const float TREE_MIN = 9f, TREE_MAX = 15f; // chieu cao cay (met)

    const int OAK_COUNT = 24;           // so cay soi trong giua map
    const int OAK_IN_LANE = 12;         // trong do bao nhieu cay nam giua cac tuong
    const float OAK_SPACING = 13f;      // cay soi giua map cach nhau it nhat
    const float OAK_MIN = 10f, OAK_MAX = 14f;

    const float PATH_GRASS = 0f;        // 0 = co moc ca tren duong quai (co khong chan duong)
    const float PATH_OAK = 3.5f;        // than cay soi cach duong quai di
    const float PATH_BUSH = 4f;
    const float PATH_TREE = 7f;

    const float FOG_DENSITY = 0.007f;   // suong day hon thi tang len 0.01
    const float GROUND_TILE = 10f;      // hoa tiet dat lap lai moi bao nhieu met
    static readonly Color FOG_COLOR = new Color(0.70f, 0.77f, 0.82f);
    static readonly Color SUN_COLOR = new Color(1f, 0.93f, 0.80f);
    const float SUN_INTENSITY = 1.35f;
    static readonly Vector3 SUN_ANGLE = new Vector3(35f, 40f, 0f); // X la do cao mat troi
    // =======================

    const string ROOT = "CoCay";
    const string DETAIL = "Assets/TerrainDemoScene_HDRP/Prefabs/Details/";
    internal const string TREE = "Assets/TerrainDemoScene_HDRP/Prefabs/Trees/";
    const string OAK = "Assets/_Data/Env/OakBigTree01_pr.prefab";
    const string PATCH_FOLDER = "Assets/_Data/Env/CoCay";
    const string SKY_FOLDER = "Assets/_Data/Env/Sky";
    const string SKY_PATH = SKY_FOLDER + "/Troi_Nang.mat";

    // Moi dong la mot kieu mang co
    static readonly string[][] patchKinds =
    {
        new[] { "Grass_B", "Grass_B", "Grass_C", "Grass_A" },
        new[] { "Grass_C", "Grass_D", "Grass_B", "Grass_A" },
        new[] { "Grass_B", "Fern_A", "Grass_A", "Grass_C" },
        new[] { "Grass_B", "GrassDry_B", "GrassDry_C", "Grass_A" },
    };

    static readonly string[] bushes = { "Bush_A", "Bush_B", "Shrub" };

    internal static readonly string[] trees =
    {
        "Pines/Pine_A/Pine_A", "Pines/Pine_B/Pine_B", "Pines/Pine_C/Pine_C", "Pines/Pine_D/Pine_D",
        "Conifer/Conifer",
    };

    [MenuItem("Tools/Moi truong/4. Rai co cay len Ground")]
    public static void Scatter()
    {
        if (!Ready(out Renderer ground)) return;

        List<GameObject> patches = LoadPatches();
        List<GameObject> bushPrefabs = LoadAll(bushes.Select(b => DETAIL + b + ".prefab"));
        List<GameObject> treePrefabs = LoadAll(trees.Select(t => TREE + t + ".prefab"));
        GameObject oak = AssetDatabase.LoadAssetAtPath<GameObject>(OAK);
        if (oak != null) treePrefabs.Add(oak);
        else Debug.LogWarning("[CanhQuan] Khong thay " + OAK);
        if (patches.Count == 0)
        {
            EditorUtility.DisplayDialog("Moi truong", "Khong tim thay prefab co trong " + DETAIL, "OK");
            return;
        }

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Rai co cay");
        Random.InitState(System.Environment.TickCount);

        RemoveOld();
        TileGround(ground);
        Bounds area = ground.bounds;
        List<Bounds> obstacles = FindObstacles(ground);
        List<Bounds> buildings = FindBuildings(ground);
        obstacles.AddRange(buildings);
        List<Vector3[]> paths = FindPaths();
        Bounds playArea = FindPlayArea(area, paths, buildings);

        // De ngoai Env: NavMeshSurface cua Env gom moi thu nam trong no, co ma vao do thi quai bi chan duong
        GameObject root = new GameObject(ROOT);
        Undo.RegisterCreatedObjectUndo(root, "Rai co cay");
        Transform grassHolder = Child(root, "Co");
        Transform bushHolder = Child(root, "Bui");
        Transform treeHolder = Child(root, "Cay");

        int grass = ScatterGrass(patches, area, obstacles, paths, grassHolder);
        int bush = ScatterBushes(bushPrefabs, area, obstacles, paths, bushHolder);
        int tree = ScatterTrees(treePrefabs, area, playArea, obstacles, paths, treeHolder);
        int oaks = ScatterOaks(oak, area, obstacles, paths, treeHolder);

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("[CanhQuan] Da rai " + grass + " mang co, " + bush + " bui, " + tree + " cay o vien va rung ngoai, "
            + oaks + " cay soi o giua. Tranh "
            + obstacles.Count + " vat can, " + paths.Count + " duong quai. Nho Ctrl+S.");
    }

    [MenuItem("Tools/Moi truong/5. Mat troi va suong mu")]
    public static void SunAndFog()
    {
        if (!Ready(out Renderer _)) return;

        Light sun = RenderSettings.sun;
        if (sun == null)
            sun = Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        if (sun == null)
        {
            EditorUtility.DisplayDialog("Moi truong", "Scene khong co Directional Light de lam mat troi.", "OK");
            return;
        }

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Mat troi va suong mu");
        Object settings = Unsupported.GetSerializedAssetInterfaceSingleton("RenderSettings");
        if (settings != null) Undo.RecordObject(settings, "Mat troi va suong mu");
        Undo.RecordObject(sun, "Mat troi va suong mu");
        Undo.RecordObject(sun.transform, "Mat troi va suong mu");

        sun.color = SUN_COLOR;
        sun.intensity = SUN_INTENSITY;
        sun.transform.rotation = Quaternion.Euler(SUN_ANGLE);
        RenderSettings.sun = sun;

        Material sky = LoadSky();
        if (sky != null) RenderSettings.skybox = sky;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = FOG_COLOR;
        RenderSettings.fogDensity = FOG_DENSITY;

        // Anh sang nen: truoc gan nhu den nen mat khuat nang cua tuong, cay toi thui
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.48f, 0.56f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.36f, 0.34f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.17f, 0.14f);

        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[CanhQuan] Da chinh mat troi (" + sun.name + "), bau troi va suong mu. Nho Ctrl+S.");
    }

    [MenuItem("Tools/Moi truong/6. Xoa het co cay da rai")]
    public static void Clear()
    {
        if (!Ready(out Renderer _)) return;
        bool removed = RemoveOld();
        if (removed) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(removed ? "[CanhQuan] Da xoa object " + ROOT + "." : "[CanhQuan] Khong co gi de xoa.");
    }

    // ---------- Rai ----------

    static int ScatterGrass(List<GameObject> patches, Bounds area, List<Bounds> obstacles, List<Vector3[]> paths, Transform holder)
    {
        List<Vector3> used = new List<Vector3>();
        float seed = Random.value * 1000f;
        for (int i = 0; i < PATCH_COUNT * 25 && used.Count < PATCH_COUNT; i++)
        {
            Vector3 pos = RandomPoint(area, 3.5f);
            // Nhieu Perlin de co moc thanh cum, cho day cho thua, khong deu nhu ke o
            float noise = Mathf.PerlinNoise(seed + pos.x * 0.045f, seed + pos.z * 0.045f);
            if (noise < Random.Range(0.1f, 0.5f)) continue;
            if (NearAny(used, pos, 3.2f)) continue;
            if (Blocked(obstacles, pos, 3.4f) || NearPath(paths, pos, PATH_GRASS)) continue;

            Place(patches[Random.Range(0, patches.Count)], pos, Random.Range(0.85f, 1.2f), holder);
            used.Add(pos);
        }
        return used.Count;
    }

    static int ScatterBushes(List<GameObject> prefabs, Bounds area, List<Bounds> obstacles, List<Vector3[]> paths, Transform holder)
    {
        if (prefabs.Count == 0) return 0;
        List<Vector3> used = new List<Vector3>();
        for (int i = 0; i < BUSH_COUNT * 25 && used.Count < BUSH_COUNT; i++)
        {
            Vector3 pos = RandomPoint(area, 2f);
            if (NearAny(used, pos, 4f)) continue;
            if (Blocked(obstacles, pos, 1.5f) || NearPath(paths, pos, PATH_BUSH)) continue;

            Place(prefabs[Random.Range(0, prefabs.Count)], pos, Random.Range(1.2f, 1.9f), holder);
            used.Add(pos);
        }
        return used.Count;
    }

    static int ScatterTrees(List<GameObject> prefabs, Bounds area, Bounds playArea, List<Bounds> obstacles, List<Vector3[]> paths, Transform holder)
    {
        if (prefabs.Count == 0) return 0;
        List<Vector3> used = new List<Vector3>();
        float seed = Random.value * 1000f;
        for (int i = 0; i < 15000 && used.Count < TREE_COUNT; i++)
        {
            Vector3 pos = RandomPoint(area, 1.5f);
            float edge = Mathf.Min(
                Mathf.Min(pos.x - area.min.x, area.max.x - pos.x),
                Mathf.Min(pos.z - area.min.z, area.max.z - pos.z));
            bool inBorder = edge <= TREE_BORDER;
            if (!inBorder)
            {
                // Dat trong ngoai khu danh nhau: trong thanh tung khoanh rung, chua lai bai co trong
                if (Inside(playArea, pos)) continue;
                if (Mathf.PerlinNoise(seed + pos.x * 0.03f, seed + pos.z * 0.03f) < 0.45f) continue;
            }
            if (NearAny(used, pos, inBorder ? TREE_SPACING : GROVE_SPACING)) continue;
            if (Blocked(obstacles, pos, 4f) || NearPath(paths, pos, PATH_TREE)) continue;

            PlaceTree(prefabs[Random.Range(0, prefabs.Count)], pos, Random.Range(TREE_MIN, TREE_MAX), holder);
            used.Add(pos);
        }
        return used.Count;
    }

    // Cay soi trong giua map, xen giua cac buc tuong
    static int ScatterOaks(GameObject oak, Bounds area, List<Bounds> obstacles, List<Vector3[]> paths, Transform holder)
    {
        if (oak == null) return 0;
        bool hasWalls = FindWalls(out Bounds walls);
        List<Vector3> used = new List<Vector3>();
        for (int i = 0; i < 6000 && used.Count < OAK_COUNT; i++)
        {
            // 4000 lan dau uu tien khoang giua cac tuong, sau do moi trong o cho trong con lai
            bool inLane = hasWalls && i < 4000 && used.Count < OAK_IN_LANE;
            Vector3 pos = inLane ? RandomPoint(walls, 0f) : RandomPoint(area, TREE_BORDER + 4f);
            pos.y = area.max.y;
            if (NearAny(used, pos, OAK_SPACING)) continue;
            if (Blocked(obstacles, pos, 2f) || NearPath(paths, pos, PATH_OAK)) continue;

            PlaceTree(oak, pos, Random.Range(OAK_MIN, OAK_MAX), holder);
            used.Add(pos);
        }
        return used.Count;
    }

    static void PlaceTree(GameObject prefab, Vector3 pos, float wantedHeight, Transform holder)
    {
        // Cay goc cao 20 toi 38m, qua to so voi map nay nen thu lai theo chieu cao mong muon
        LODGroup lod = prefab.GetComponentInChildren<LODGroup>();
        float height = lod != null && lod.size > 0.1f ? lod.size : 25f;
        float scale = wantedHeight / height;
        GameObject tree = Place(prefab, pos, scale, holder);

        // Cay soi co them MeshCollider bao tan la, de vay thi dan va tia ngam cua thap bi la chan.
        // Than cay van con Collider rieng.
        foreach (MeshCollider leaves in tree.GetComponentsInChildren<MeshCollider>()) leaves.enabled = false;

        // Quai khong di xuyen than cay, khong can bake lai NavMesh
        NavMeshObstacle block = tree.AddComponent<NavMeshObstacle>();
        block.shape = NavMeshObstacleShape.Capsule;
        block.radius = 0.5f / scale;
        block.height = 3f / scale;
        block.center = new Vector3(0f, 1.5f / scale, 0f);
        block.carving = true;
    }

    internal static GameObject Place(GameObject prefab, Vector3 pos, float scale, Transform holder)
    {
        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
        obj.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        obj.transform.localScale = Vector3.one * scale;
        return obj;
    }

    static Vector3 RandomPoint(Bounds area, float margin)
    {
        return new Vector3(
            Random.Range(area.min.x + margin, area.max.x - margin),
            area.max.y,
            Random.Range(area.min.z + margin, area.max.z - margin));
    }

    // ---------- Cho nao khong duoc trong ----------

    static List<Bounds> FindObstacles(Renderer ground)
    {
        List<Bounds> result = new List<Bounds>();
        foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
        {
            if (r == ground || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            Bounds b = r.bounds;
            if (b.size.x > 100f && b.size.z > 100f) continue; // nen dat lon, bau troi
            result.Add(b);
        }
        return result;
    }

    // Moi ngoi nha, ho nuoc la mot khoi: khong cho co cay moc ben trong
    static List<Bounds> FindBuildings(Renderer ground)
    {
        List<Transform> roots = new List<Transform>();
        foreach (Transform child in ground.transform.parent)
        {
            if (child == ground.transform || child.name.StartsWith("Wall")) continue;
            if (child.name == "Shop") roots.AddRange(child.Cast<Transform>());
            else if (child.name != "Tree") roots.Add(child);
        }
        HouseCtrl house = Object.FindObjectOfType<HouseCtrl>();
        if (house != null) roots.Add(house.transform);

        List<Bounds> result = new List<Bounds>();
        foreach (Transform root in roots)
        {
            Renderer[] parts = root.GetComponentsInChildren<Renderer>();
            if (parts.Length == 0) continue;
            Bounds b = parts[0].bounds;
            foreach (Renderer part in parts) b.Encapsulate(part.bounds);
            if (b.size.x < 100f && b.size.z < 100f) result.Add(b);
        }
        return result;
    }

    // Khu danh nhau = tuong + duong quai + nha, noi rong them mot chut
    static Bounds FindPlayArea(Bounds ground, List<Vector3[]> paths, List<Bounds> buildings)
    {
        List<Bounds> parts = new List<Bounds>(buildings);
        if (FindWalls(out Bounds walls)) parts.Add(walls);
        foreach (Vector3[] points in paths)
            foreach (Vector3 point in points) parts.Add(new Bounds(point, Vector3.zero));
        if (parts.Count == 0) return new Bounds(ground.center, ground.size * 0.5f);

        Bounds result = parts[0];
        foreach (Bounds part in parts) result.Encapsulate(part);
        result.Expand(PLAY_MARGIN * 2f);
        return result;
    }

    static bool Inside(Bounds area, Vector3 pos)
    {
        return pos.x > area.min.x && pos.x < area.max.x && pos.z > area.min.z && pos.z < area.max.z;
    }

    // Keo to Ground thi hoa tiet dat cung bi keo gian, nen chinh so lan lap theo kich thuoc that
    static void TileGround(Renderer ground)
    {
        Material mat = ground.sharedMaterial;
        if (mat == null || !mat.HasProperty("_BaseMap")) return;
        if (!AssetDatabase.GetAssetPath(mat).StartsWith("Assets/_Data/Env/Ground/")) return;
        Undo.RecordObject(mat, "Rai co cay");
        mat.SetTextureScale("_BaseMap", new Vector2(
            Mathf.Round(ground.bounds.size.x / GROUND_TILE), Mathf.Round(ground.bounds.size.z / GROUND_TILE)));
        EditorUtility.SetDirty(mat);
    }

    // Vung bao quanh tat ca Wall trong Env
    static bool FindWalls(out Bounds area)
    {
        area = new Bounds();
        bool found = false;
        GameObject env = FindRoot("Env");
        if (env == null) return false;
        foreach (Transform child in env.transform)
        {
            Renderer r = child.GetComponentInChildren<Renderer>();
            if (r == null || !child.name.StartsWith("Wall")) continue;
            if (found) area.Encapsulate(r.bounds);
            else area = r.bounds;
            found = true;
        }
        return found;
    }

    static List<Vector3[]> FindPaths()
    {
        List<Vector3[]> result = new List<Vector3[]>();
        PathsManager manager = Object.FindObjectOfType<PathsManager>();
        if (manager == null)
        {
            Debug.LogWarning("[CanhQuan] Khong thay PathsManager nen co cay co the moc tren duong quai di.");
            return result;
        }
        foreach (Transform path in manager.transform)
        {
            Vector3[] points = path.Cast<Transform>().Select(p => p.position).ToArray();
            if (points.Length > 0) result.Add(points);
        }
        return result;
    }

    static bool Blocked(List<Bounds> obstacles, Vector3 pos, float margin)
    {
        foreach (Bounds b in obstacles)
        {
            if (pos.x > b.min.x - margin && pos.x < b.max.x + margin
                && pos.z > b.min.z - margin && pos.z < b.max.z + margin) return true;
        }
        return false;
    }

    static bool NearPath(List<Vector3[]> paths, Vector3 pos, float distance)
    {
        if (distance <= 0f) return false;
        Vector2 p = new Vector2(pos.x, pos.z);
        foreach (Vector3[] points in paths)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = new Vector2(points[i].x, points[i].z);
                Vector3 next = points[Mathf.Min(i + 1, points.Length - 1)];
                Vector2 ab = new Vector2(next.x, next.z) - a;
                float t = ab.sqrMagnitude < 0.001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                if ((a + ab * t - p).sqrMagnitude < distance * distance) return true;
            }
        }
        return false;
    }

    internal static bool NearAny(List<Vector3> used, Vector3 pos, float distance)
    {
        foreach (Vector3 u in used)
            if ((u - pos).sqrMagnitude < distance * distance) return true;
        return false;
    }

    // ---------- Prefab va material ----------

    // Gom 14 bui co thanh mot prefab "mang co" de scene nhe va de keo tay them.
    // Prefab da co san thi dung lai, nen ban sua prefab thoai mai.
    static List<GameObject> LoadPatches()
    {
        MakeFolder(PATCH_FOLDER);
        List<GameObject> result = new List<GameObject>();
        for (int i = 0; i < patchKinds.Length; i++)
        {
            string path = PATCH_FOLDER + "/MangCo_" + (i + 1) + ".prefab";
            GameObject patch = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (patch == null) patch = BuildPatch(path, patchKinds[i]);
            if (patch != null) result.Add(patch);
        }
        return result;
    }

    static GameObject BuildPatch(string path, string[] kinds)
    {
        List<GameObject> prefabs = LoadAll(kinds.Select(k => DETAIL + k + ".prefab"));
        if (prefabs.Count == 0) return null;

        GameObject root = new GameObject("MangCo");
        for (int i = 0; i < 14; i++)
        {
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i % prefabs.Count], root.transform);
            Vector2 spot = Random.insideUnitCircle * 3f;
            obj.transform.localPosition = new Vector3(spot.x, 0f, spot.y);
            obj.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            obj.transform.localScale = Vector3.one * Random.Range(0.8f, 1.3f);
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers) r.shadowCastingMode = ShadowCastingMode.Off;

        // O xa khoang 50m thi an ca mang co cho nhe may
        LODGroup lod = root.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(0.2f, renderers) });
        lod.RecalculateBounds();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }

    static Material LoadSky()
    {
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(SKY_PATH);
        if (sky != null) return sky;

        Shader shader = Shader.Find("Skybox/Procedural");
        if (shader == null)
        {
            Debug.LogWarning("[CanhQuan] Khong thay shader Skybox/Procedural, giu nguyen bau troi cu.");
            return null;
        }
        sky = new Material(shader);
        sky.SetFloat("_SunDisk", 2f);
        sky.EnableKeyword("_SUNDISK_HIGH_QUALITY");
        sky.SetFloat("_SunSize", 0.05f);
        sky.SetFloat("_SunSizeConvergence", 4f);
        sky.SetFloat("_AtmosphereThickness", 0.9f);
        sky.SetFloat("_Exposure", 1.1f);
        sky.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
        sky.SetColor("_GroundColor", FOG_COLOR); // duoi chan troi cung mau suong, khong lo mep dat
        MakeFolder(SKY_FOLDER);
        AssetDatabase.CreateAsset(sky, SKY_PATH);
        return sky;
    }

    internal static List<GameObject> LoadAll(IEnumerable<string> paths)
    {
        List<GameObject> result = new List<GameObject>();
        foreach (string path in paths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) result.Add(prefab);
            else Debug.LogWarning("[CanhQuan] Khong thay " + path);
        }
        return result;
    }

    internal static void MakeFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        int cut = folder.LastIndexOf('/');
        MakeFolder(folder.Substring(0, cut));
        AssetDatabase.CreateFolder(folder.Substring(0, cut), folder.Substring(cut + 1));
    }

    // ---------- Scene ----------

    internal static bool Ready(out Renderer ground)
    {
        ground = null;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Moi truong", "Tat Play truoc da, sua luc dang Play se mat het.", "OK");
            return false;
        }
        GameObject env = FindRoot("Env");
        Transform found = env != null ? env.transform.Find("Ground") : null;
        if (found != null) ground = found.GetComponent<Renderer>();
        if (ground != null) return true;

        EditorUtility.DisplayDialog("Moi truong", "Khong thay Env/Ground. Mo SampleScene roi bam lai.", "OK");
        return false;
    }

    internal static GameObject FindRoot(string name)
    {
        return SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);
    }

    static bool RemoveOld()
    {
        GameObject old = FindRoot(ROOT);
        if (old == null) return false;
        Undo.DestroyObjectImmediate(old);
        return true;
    }

    static Transform Child(GameObject root, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(root.transform, false);
        return child;
    }
}
