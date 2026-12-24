using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Dung 1 lan trong scene: bay hang len ke, them collider cho gara, gan cua (bam E), dat ban nang cap.
// Chay lai bao nhieu lan cung duoc, no xoa cai cu roi lam lai (vi tri hang da keo tay se ve mac dinh).
public static class ShopBuildTool
{
    const string itemFolder = "Assets/_Data/Shop/Resources/ShopItems/";
    const string garaFolder = "Assets/Gara/Built-In/Prefabs/";
    const string soundFolder = "Assets/_Data/Audio/Shop/DaCat/"; // ban da cat bo doan im lang o dau file
    const string imageFolder = "Assets/_Data/Images/";
    const string goodsName = "HangHoa", wallName = "VaCham", benchName = "BanNangCap";

    [MenuItem("Tools/Cua hang/1. Bay hang, va cham, cua, ban nang cap")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Cua hang", "Tat Play roi moi chay menu nay.", "OK");
            return;
        }
        GameObject shop = GameObject.Find("Env/Shop/Shop");
        GameObject gara = GameObject.Find("Env/Shop/Gara");
        if (shop == null || gara == null)
        {
            EditorUtility.DisplayDialog("Cua hang", "Khong tim thay Env/Shop/Shop hoac Env/Shop/Gara. Mo SampleScene truoc.", "OK");
            return;
        }

        int goods = BuildGoods(shop.transform);
        int doors = BuildShopDoors(shop.transform);
        Transform walls = BuildGaraWalls(gara.transform);
        int props = AddPropColliders(gara.transform);
        doors += BuildGaraDoors(gara.transform, walls);
        int entries = BuildBench(gara.transform);

        EditorSceneManager.MarkSceneDirty(shop.scene);
        string result = "Da bay " + goods + "/9 mon, gan " + doors + "/6 cua, them va cham cho tuong va " + props + " do vat trong gara, ban nang cap co " + entries + " mon.";
        Debug.Log("[CuaHang] " + result);
        EditorUtility.DisplayDialog("Cua hang", result + "\nNho Ctrl+S de luu scene.", "OK");
    }

    // ===== Hang tren ke =====

    static int BuildGoods(Transform shop)
    {
        Transform old = shop.Find(goodsName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform root = NewChild(goodsName, shop);

        // Ca 3 ke deu quay ra cung 1 loi di o giua shop
        int count = 0;
        count += Put(root, shop, "SM_Shelf.003", -1, 1.42f, 0f, "SwordNormal", SwordModel("SwordNormal"), 1f, true);
        count += Put(root, shop, "SM_Shelf.003", -1, 1.02f, 0f, "SwordIce", SwordModel("SwordIce"), 1f, true);
        count += Put(root, shop, "SM_Shelf.004", -1, 1.42f, 0f, "SwordFire", SwordModel("SwordFire"), 1f, true);
        count += Put(root, shop, "SM_Shelf.004", -1, 1.02f, -0.38f, "Grenade", HandModel("Grenade"), 0.2f, false);
        count += Put(root, shop, "SM_Shelf.004", -1, 1.02f, 0f, "StunGrenade", HandModel("StunGrenade"), 0.2f, false);
        count += Put(root, shop, "SM_Shelf.004", -1, 1.02f, 0.36f, "GrenadeAim", Load(garaFolder + "DartBoard.prefab"), 0.3f, true);
        count += Put(root, shop, "SM_Shelf.001", 1, 1.42f, -0.28f, "HealthPack", HandModel("HealthPotion"), 0.24f, false);
        count += Put(root, shop, "SM_Shelf.001", 1, 1.42f, 0.28f, "HealthPackLarge", HandModel("HealthPotionLarge"), 0.3f, false);
        count += Put(root, shop, "SM_Shelf.001", 1, 1.02f, 0f, "HouseRepair", Load(garaFolder + "Hammer.prefab"), 0.4f, true);

        Transform counter = FindDeep(shop, "SM_ShopCounter");
        if (counter == null) Debug.LogWarning("[CuaHang] Khong thay SM_ShopCounter, chua co cho tra tien");
        else if (counter.GetComponent<ShopCounter>() == null) counter.gameObject.AddComponent<ShopCounter>();
        return count;
    }

    // side: mat ke phia +Z hay -Z. height: mat tam ke. lean = dung tua vao vach ke, quay mat ra loi di
    static int Put(Transform root, Transform shop, string shelfName, int side, float height, float x,
        string itemName, GameObject prefab, float maxSize, bool lean)
    {
        ShopItemSO item = AssetDatabase.LoadAssetAtPath<ShopItemSO>(itemFolder + itemName + ".asset");
        Transform shelf = FindDeep(shop, shelfName);
        if (item == null || prefab == null || shelf == null)
        {
            Debug.LogWarning("[CuaHang] Bo qua " + itemName + ": thieu " + (item == null ? "ShopItem" : prefab == null ? "model" : shelfName));
            return 0;
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene);
        model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (Collider col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        ClearStatic(model.transform);

        Vector3 outDir = shelf.forward * side;
        if (lean) model.transform.rotation = LeanRotation(model, outDir, shelf.right);
        else model.transform.rotation = Quaternion.LookRotation(outDir, Vector3.up);

        Bounds bounds = MeasureBounds(model);
        float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (size > 0.0001f) model.transform.localScale *= maxSize / size;
        bounds = MeasureBounds(model);

        // Day model cham mat ke, tam nam giua nua ke phia loi di
        Vector3 bottom = shelf.TransformPoint(new Vector3(x, height, (lean ? 0.12f : 0.2f) * side));
        GameObject product = new GameObject("Hang_" + itemName);
        product.transform.SetParent(root, false);
        product.transform.position = bottom + Vector3.up * bounds.extents.y;
        model.transform.position += product.transform.position - bounds.center;
        model.transform.SetParent(product.transform, true);
        product.AddComponent<ShopProduct>().Setup(item, model.transform, outDir);
        return 1;
    }

    // Chieu dai nam doc theo ke, chieu mong nhat quay ra loi di
    static Quaternion LeanRotation(GameObject model, Vector3 outDir, Vector3 right)
    {
        MeshFilter mesh = model.GetComponentInChildren<MeshFilter>();
        if (mesh == null || mesh.sharedMesh == null) return Quaternion.LookRotation(outDir, Vector3.up);
        Vector3 size = Vector3.Scale(mesh.sharedMesh.bounds.size, mesh.transform.lossyScale);
        int longAxis = 0, thinAxis = 0;
        for (int i = 1; i < 3; i++)
        {
            if (Mathf.Abs(size[i]) > Mathf.Abs(size[longAxis])) longAxis = i;
            if (Mathf.Abs(size[i]) <= Mathf.Abs(size[thinAxis])) thinAxis = i;
        }
        if (longAxis == thinAxis) return Quaternion.LookRotation(outDir, Vector3.up);
        Vector3 longDir = mesh.transform.rotation * Axis(longAxis);
        Vector3 thinDir = mesh.transform.rotation * Axis(thinAxis);
        return Quaternion.LookRotation(outDir, right) * Quaternion.Inverse(Quaternion.LookRotation(thinDir, longDir));
    }

    static Vector3 Axis(int index)
    {
        return index == 0 ? Vector3.right : index == 1 ? Vector3.up : Vector3.forward;
    }

    // Khong tinh hat lua, khoi cua kiem
    static Bounds MeasureBounds(GameObject model)
    {
        Bounds bounds = new Bounds(model.transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
            if (first) bounds = renderer.bounds;
            else bounds.Encapsulate(renderer.bounds);
            first = false;
        }
        return bounds;
    }

    static GameObject SwordModel(string swordName)
    {
        SwordSO sword = AssetDatabase.LoadAssetAtPath<SwordSO>("Assets/_Data/Shop/Resources/Swords/" + swordName + ".asset");
        return sword == null ? null : sword.prefab;
    }

    static GameObject HandModel(string profileName)
    {
        ItemProfileSO profile = AssetDatabase.LoadAssetAtPath<ItemProfileSO>(
            "Assets/_Data/Player/Inventory/Item/Resources/ItemProfile/" + profileName + ".asset");
        return profile == null ? null : profile.handModel;
    }

    static GameObject Load(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // ===== Cua cua Shop =====

    static int BuildShopDoors(Transform shop)
    {
        int count = 0;
        count += AddShopDoor(shop, "SM_Door.002", 0f);
        count += AddShopDoor(shop, "SM_Door.002 (1)", 180f);
        count += AddShopDoor(shop, "SM_Door", 90f);
        return count;
    }

    // closedAngle: goc Y luc cua dong kin vao khung. Tam model nam ngay ban le, canh cua dai 1.15 m ve phia -X
    static int AddShopDoor(Transform shop, string doorName, float closedAngle)
    {
        Transform door = FindDeep(shop, doorName);
        if (door == null) return 0;
        ClearStatic(door);
        door.localRotation = Quaternion.Euler(0f, closedAngle, 0f);
        GetDoor(door).SetupSwing(new Vector3(-0.57f, 0f, 0f), Vector3.zero, -80f, GetLeafCollider(door), LoadSound("MoCua"));
        return 1;
    }

    // ===== Gara =====

    // Tuong cua goi nay chi la 1 lop mong 1 mat, MeshCollider se bi di xuyen tu phia sau -> dung hop
    static Transform BuildGaraWalls(Transform gara)
    {
        Transform old = gara.Find(wallName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform root = NewChild(wallName, gara);

        AddBox(root, "San", -6.1f, 6.1f, -0.2f, 0f, -15f, 5.1f);
        AddBox(root, "Tran", -6.1f, 6.1f, 4.6f, 4.8f, -15f, 5.1f);
        AddBox(root, "TuongTrai", -6.2f, -5.9f, 0f, 4.6f, -15f, 5.1f);
        AddBox(root, "TuongPhai", 5.9f, 6.2f, 0f, 4.6f, -15f, 5.1f);
        AddBox(root, "TuongSau", -6.1f, 6.1f, 0f, 4.6f, -10.5f, -10.15f);
        AddBox(root, "VachGiua", -0.2f, 0.29f, 0f, 4.6f, -10.2f, -4.75f);
        AddBox(root, "VachVanPhong1", -6f, -4.87f, 0f, 4.6f, -4.92f, -4.76f);
        AddBox(root, "VachVanPhong2", -3.57f, -0.2f, 0f, 4.6f, -4.92f, -4.76f);
        AddBox(root, "VachVanPhongTren", -4.87f, -3.57f, 2.06f, 4.6f, -4.92f, -4.76f);
        // Mat tien: chua 3 o cua
        AddBox(root, "MatTien1", -6.1f, -4.72f, 0f, 4.6f, 4.85f, 5.1f);
        AddBox(root, "MatTien2", -2.01f, -0.42f, 0f, 4.6f, 4.85f, 5.1f);
        AddBox(root, "MatTien3", 0.55f, 2.22f, 0f, 4.6f, 4.85f, 5.1f);
        AddBox(root, "MatTien4", 4.94f, 6.1f, 0f, 4.6f, 4.85f, 5.1f);
        AddBox(root, "MatTienTren", -6.1f, 6.1f, 2.02f, 4.6f, 4.85f, 5.1f);

        // San gara cao hon mat dat gan 20 cm: them doc vo hinh de buoc vao khong bi van
        AddRamp(root, "Doc1", -4.72f, -2.01f);
        AddRamp(root, "Doc2", -0.42f, 0.55f);
        AddRamp(root, "Doc3", 2.22f, 4.94f);
        return root;
    }

    static BoxCollider AddBox(Transform root, string boxName, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        Transform child = NewChild(boxName, root);
        child.localPosition = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
        BoxCollider box = child.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
        return box;
    }

    static void AddRamp(Transform root, string rampName, float x0, float x1)
    {
        const float length = 1f, drop = 0.25f, thick = 0.1f;
        Transform child = NewChild(rampName, root);
        float angle = Mathf.Atan2(drop, length) * Mathf.Rad2Deg;
        child.localRotation = Quaternion.Euler(angle, 0f, 0f);
        // Mat tren cua hop di tu mep san (y = 0, z = 5.1) xuong mat dat
        Vector3 topCenter = new Vector3((x0 + x1) * 0.5f, -drop * 0.5f, 5.1f + length * 0.5f);
        child.localPosition = topCenter - child.localRotation * Vector3.up * (thick * 0.5f);
        child.gameObject.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, thick, Mathf.Sqrt(length * length + drop * drop));
    }

    static readonly HashSet<string> solidProps = new HashSet<string>
    {
        "WorkBench", "Shelves", "Locker", "Couch", "Desk", "Table", "Archive Cabin", "LiftBase", "AirCompressor",
        "TirerMachine", "Barell", "Sink", "Cart", "WorkTable", "TireHolder",
    };

    static int AddPropColliders(Transform gara)
    {
        int count = 0;
        foreach (MeshFilter mesh in gara.GetComponentsInChildren<MeshFilter>(true))
        {
            string objName = Regex.Replace(mesh.name.Trim(), @"\s*\(\d+\)$", ""); // "Locker (2)" -> "Locker"
            if (!solidProps.Contains(objName) || mesh.sharedMesh == null) continue;
            count++;
            if (mesh.GetComponent<Collider>() == null) mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
        }
        return count;
    }

    static int BuildGaraDoors(Transform gara, Transform walls)
    {
        int count = 0;
        Transform entrance = FindDeep(gara, "EntranceDoor");
        if (entrance != null)
        {
            ClearStatic(entrance);
            GetDoor(entrance).SetupSwing(new Vector3(-0.07f, 1f, 0f), new Vector3(0.4f, 0f, 0f), 85f, GetLeafCollider(entrance), LoadSound("MoCua"));
            count++;
        }

        // 2 canh cua cuon cung 1 model: canh ben phai dang dong, canh ben trai dang mo do -> chep tu the dong sang
        Transform closed = FindDeep(gara, "GarageDoor");
        Transform half = FindDeep(gara, "GarageDoor  (1)");
        if (closed != null && half != null) CopyPose(closed, half);
        if (closed != null) count += AddRollDoor(closed, AddBox(walls, "CuaCuon1", 2.22f, 4.94f, 0f, 2.02f, 4.9f, 5.05f));
        if (half != null) count += AddRollDoor(half, AddBox(walls, "CuaCuon2", -4.72f, -2.01f, 0f, 2.02f, 4.9f, 5.05f));
        return count;
    }

    // Collider nam ngay tren canh cua, quay theo canh. Chua co thi them hop vua khit voi luoi, day it nhat 8 cm
    static Collider GetLeafCollider(Transform door)
    {
        Collider old = door.GetComponentInChildren<Collider>(true);
        if (old != null)
        {
            old.enabled = true;
            old.isTrigger = false;
            return old;
        }
        MeshFilter mesh = door.GetComponentInChildren<MeshFilter>(true);
        if (mesh == null || mesh.sharedMesh == null)
        {
            Debug.LogWarning("[CuaHang] " + door.name + " khong co luoi nen chua chan duoc nguoi");
            return null;
        }
        Bounds bounds = mesh.sharedMesh.bounds;
        BoxCollider box = mesh.gameObject.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = Vector3.Max(bounds.size, Vector3.one * 0.08f);
        return box;
    }

    static AudioClip LoadSound(string clipName)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(soundFolder + clipName + ".wav");
        if (clip == null) Debug.LogWarning("[CuaHang] Khong thay am thanh " + soundFolder + clipName + ".wav");
        return clip;
    }

    // ===== Ban nang cap =====

    // Da co ban roi thi giu nguyen, de anh / model Thien tu doi trong Inspector khong bi mat.
    // Muon lam lai tu dau: xoa object Gara/BanNangCap roi chay menu.
    static int BuildBench(Transform gara)
    {
        Transform old = gara.Find(benchName);
        UpgradeBench bench = old != null ? old.GetComponent<UpgradeBench>() : null;
        if (bench != null) return bench.Entries.Count;

        // Mat tren cua 2 cai WorkBench ghep lai giua phong sua xe
        Transform root = NewChild(benchName, gara);
        root.localPosition = new Vector3(2.65f, 1.09f, -7.4f);
        List<BenchEntry> entries = new List<BenchEntry>
        {
            SwordEntry("Kiem thuong", "SwordNormal", "Sword/Sword-normal.png"),
            SwordEntry("Kiem lua", "SwordFire", "Sword/Flame-sword.png"),
            SwordEntry("Kiem bang", "SwordIce", "Sword/Ice-Sword.png"),
            Entry("Gay phep", "Wand/Screenshot 2026-12-24 205500.png", Load("Assets/_Data/Player/Weapon/Wand_Medium_1.prefab"), 0.8f, true, "WandDamage", "Stun"),
            Entry("Sung may", "Turret/Turret-1.png", Load("Assets/FST/Fixed Machine Gun Turret/Prefab/_MG_turret_portable.prefab"), 0.6f, false, "GunDamage"),
            Entry("Nha", "House/House.png", Load("Assets/_Data/Art/Tool/NormalWrench.prefab"), 0.45f, true, "HouseMaxHP"),
            Entry("Nhan vat", "UpgradeIcon/Upgrade-icon.png", HandModel("HealthPotionLarge"), 0.35f, false, "PlayerMaxHP", "Armor", "Power"),
        };
        root.gameObject.AddComponent<UpgradeBench>().Setup(entries, LoadSound("SuaDo"), LoadSound("LenCap"));
        return entries.Count;
    }

    static BenchEntry SwordEntry(string displayName, string swordName, string image)
    {
        BenchEntry entry = Entry(displayName, image, null, 0.85f, true, swordName + "Damage", "SwordSpeed");
        entry.sword = AssetDatabase.LoadAssetAtPath<SwordSO>("Assets/_Data/Shop/Resources/Swords/" + swordName + ".asset");
        if (entry.sword == null) Debug.LogWarning("[CuaHang] Khong thay file kiem " + swordName);
        return entry;
    }

    static BenchEntry Entry(string displayName, string image, GameObject model, float size, bool lying, params string[] itemNames)
    {
        BenchEntry entry = new BenchEntry
        {
            displayName = displayName,
            icon = AssetDatabase.LoadAssetAtPath<Texture2D>(imageFolder + image),
            model = model,
            modelSize = size,
            isLying = lying,
        };
        if (entry.icon == null) Debug.LogWarning("[CuaHang] Khong thay anh " + imageFolder + image);
        foreach (string itemName in itemNames)
        {
            ShopItemSO item = AssetDatabase.LoadAssetAtPath<ShopItemSO>(itemFolder + itemName + ".asset");
            if (item != null) entry.upgrades.Add(item);
            else Debug.LogWarning("[CuaHang] Khong thay mon nang cap " + itemName);
        }
        return entry;
    }

    static int AddRollDoor(Transform door, BoxCollider box)
    {
        ClearStatic(door);
        GetDoor(door).SetupRoll(new Vector3(0f, 1f, 0f), box, LoadSound("CuaCuon"));
        return 1;
    }

    static void CopyPose(Transform from, Transform to)
    {
        for (int i = 0; i < from.childCount && i < to.childCount; i++)
        {
            Transform a = from.GetChild(i), b = to.GetChild(i);
            b.localPosition = a.localPosition;
            b.localRotation = a.localRotation;
            CopyPose(a, b);
        }
    }

    // ===== Dung chung =====

    static ShopDoor GetDoor(Transform door)
    {
        ShopDoor ctrl = door.GetComponent<ShopDoor>();
        return ctrl != null ? ctrl : door.gameObject.AddComponent<ShopDoor>();
    }

    // Object danh dau Static bi gop luoi luc Play nen khong nhuc nhich duoc
    static void ClearStatic(Transform root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
    }

    static Transform NewChild(string childName, Transform parent)
    {
        Transform child = new GameObject(childName).transform;
        child.SetParent(parent, false);
        return child;
    }

    // Trim: trong goi co ten dinh dau cach o cuoi, vi du "GarageDoor "
    static Transform FindDeep(Transform parent, string childName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child != parent && child.name.Trim() == childName) return child;
        }
        return null;
    }
}
