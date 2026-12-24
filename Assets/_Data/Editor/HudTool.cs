using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Xep lai chu tren man hinh: nhan nam ben trai, so nam ben phai, moi dong co cho rieng nen so dai cung khong de len chu.
// Chi doi vi tri, neo va co chu nen xong roi van keo tay lai duoc. Ctrl+Z duoc.
public static class HudTool
{
    // ===== Chinh o day (don vi pixel tren man hinh 1920x1080) =====
    const float MARGIN = 15f;       // cach mep man hinh
    const float PADDING = 14f;      // cach mep khung
    const float ROW = 46f;          // chieu cao 1 dong
    const float RIGHT_WIDTH = 300f; // khung vang, exp, wand
    const float LEFT_WIDTH = 360f;  // khung level, mau
    const float LABEL = 120f;       // cho danh cho nhan
    const float FONT = 32f;
    static readonly Color BACK = new Color(0f, 0f, 0f, 0.45f);
    // =======================

    static readonly Vector2 TOP_RIGHT = new Vector2(1f, 1f);
    static readonly Vector2 TOP_LEFT = new Vector2(0f, 1f);
    static readonly Vector2 TOP = new Vector2(0.5f, 1f);

    [MenuItem("Tools/Giao dien/1. Xep lai chu tren man hinh")]
    public static void Arrange()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Giao dien", "Tat Play truoc da, sua luc dang Play se mat het.", "OK");
            return;
        }
        TextGoldCount gold = Object.FindObjectOfType<TextGoldCount>(true);
        Canvas canvas = gold != null ? gold.GetComponentInParent<Canvas>(true) : null;
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Giao dien", "Khong thay chu vang (TextGoldCount). Mo SampleScene roi bam lai.", "OK");
            return;
        }
        Transform root = canvas.rootCanvas.transform;
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Xep lai HUD");

        // Goc phai: vang, exp, wand
        Back(root, "NenTienExp", TOP_RIGHT, RIGHT_WIDTH, 3);
        Row(gold.transform, "TextGoldLabel", TOP_RIGHT, RIGHT_WIDTH, 0, TextAlignmentOptions.Right);
        Row(Find<TextExpCount>(), "TextExpLabel", TOP_RIGHT, RIGHT_WIDTH, 1, TextAlignmentOptions.Right);
        Row(Find<TextWandCount>(), "TextWandLabel", TOP_RIGHT, RIGHT_WIDTH, 2, TextAlignmentOptions.Right);

        // Goc trai: level, mau. Khung cao 2 dong ruoi vi duoi thanh mau con thanh no cua luu dan
        Back(root, "NenLevelMau", TOP_LEFT, LEFT_WIDTH, 2.4f);
        Row(Find<PlayerLevelCount>(), "TextPlayerLevelLabel", TOP_LEFT, LEFT_WIDTH, 0, TextAlignmentOptions.Left);
        PlayerHp hp = Object.FindObjectOfType<PlayerHp>(true);
        if (hp != null)
        {
            float width = LEFT_WIDTH - PADDING * 2f - LABEL;
            Vector2 center = new Vector2(MARGIN + PADDING + LABEL + width * 0.5f, -(MARGIN + PADDING + ROW * 1.5f));
            RectTransform bar = (RectTransform)hp.transform;
            Put(bar, TOP_LEFT, center, new Vector2(width, 20f));
            Transform label = bar.Find("Health");
            if (label != null)
                Put((RectTransform)label, new Vector2(0.5f, 0.5f), new Vector2(-(width + LABEL) * 0.5f, 0f), new Vector2(LABEL, ROW));
            Style(label, TextAlignmentOptions.Left);
        }

        // Giua: truoc day neo vao giua man hinh nen cua so Game thap la troi ra ngoai. Neo len mep tren thi luon thay
        HouseHp house = Object.FindObjectOfType<HouseHp>(true);
        if (house != null) Put((RectTransform)house.transform, TOP, new Vector2(0f, -99f), null);
        UIBossHp boss = Object.FindObjectOfType<UIBossHp>(true);
        if (boss != null) Put((RectTransform)boss.transform, TOP, new Vector2(0f, -190f), null);

        SetWandPicture();
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[GiaoDien] Da xep lai chu tren man hinh. Nho Ctrl+S.");
    }

    static Transform Find<T>() where T : Component
    {
        T found = Object.FindObjectOfType<T>(true);
        return found != null ? found.transform : null;
    }

    static void Back(Transform canvas, string name, Vector2 corner, float width, float rows)
    {
        Transform old = canvas.Find(name);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(obj, "Xep lai HUD");
        obj.layer = canvas.gameObject.layer;
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(canvas, false);
        rect.SetAsFirstSibling(); // nam duoi tat ca
        rect.pivot = corner;
        float side = corner.x > 0.5f ? -1f : 1f;
        Put(rect, corner, new Vector2(MARGIN * side, -MARGIN), new Vector2(width, ROW * rows + PADDING * 2f));
        Image image = obj.GetComponent<Image>();
        image.color = BACK;
        image.raycastTarget = false;
    }

    // 1 dong: nhan rong LABEL ben trai, con lai la cho cua so
    static void Row(Transform count, string labelName, Vector2 corner, float width, int row, TextAlignmentOptions align)
    {
        if (count == null) return;
        float left = corner.x > 0.5f ? -(MARGIN + width) + PADDING : MARGIN + PADDING;
        float y = -(MARGIN + PADDING + ROW * (row + 0.5f));
        float countWidth = width - PADDING * 2f - LABEL;
        RectTransform label = count.parent != null ? count.parent.Find(labelName) as RectTransform : null;
        PutFromCorner(label, corner, new Vector2(left + LABEL * 0.5f, y), new Vector2(LABEL, ROW));
        PutFromCorner((RectTransform)count, corner, new Vector2(left + LABEL + countWidth * 0.5f, y), new Vector2(countWidth, ROW));
        Style(label, TextAlignmentOptions.Left);
        Style(count, align);
    }

    // Chu nam trong cac object rong 100x100 (TopRight/UIGold...), nen doi object rong do ra dung goc man hinh truoc
    static void PutFromCorner(RectTransform rect, Vector2 corner, Vector2 position, Vector2 size)
    {
        if (rect == null) return;
        Transform holder = rect.parent;
        while (holder != null && holder.GetComponent<Canvas>() == null)
        {
            Undo.RecordObject(holder, "Xep lai HUD");
            RectTransform box = (RectTransform)holder;
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            box.offsetMin = box.offsetMax = Vector2.zero;
            holder = holder.parent;
        }
        Put(rect, corner, position, size);
    }

    static void Put(RectTransform rect, Vector2 anchor, Vector2 position, Vector2? size)
    {
        Undo.RecordObject(rect, "Xep lai HUD");
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        if (size.HasValue) rect.sizeDelta = size.Value;
    }

    static void Style(Transform target, TextAlignmentOptions align)
    {
        TextMeshProUGUI text = target != null ? target.GetComponent<TextMeshProUGUI>() : null;
        if (text == null) return;
        Undo.RecordObject(text, "Xep lai HUD");
        text.alignment = align;
        text.enableWordWrapping = false;
        text.enableAutoSizing = true; // so dai qua thi chu tu nho lai chu khong tran ra
        text.fontSizeMin = 14f;
        text.fontSizeMax = FONT;
        text.raycastTarget = false;
    }

    // Gay phep o ban nang cap truoc day muon tam hinh mui ten vi chua co anh
    static void SetWandPicture()
    {
        UpgradeBench bench = Object.FindObjectOfType<UpgradeBench>(true);
        ItemProfileSO wand = AssetDatabase.LoadAssetAtPath<ItemProfileSO>("Assets/_Data/Player/Inventory/Item/Resources/ItemProfile/WeaponWand.asset");
        if (bench == null || wand == null || wand.icon == null) return;
        BenchEntry entry = bench.Entries.Find(e => e.displayName == "Gay phep");
        if (entry == null) return;
        Undo.RecordObject(bench, "Xep lai HUD");
        entry.icon = wand.icon;
        EditorUtility.SetDirty(bench);
    }
}
