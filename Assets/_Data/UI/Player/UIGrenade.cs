using TMPro;
using UnityEngine;
using UnityEngine.UI;

// - Goc duoi phai: hinh luu dan dang cam + so luong, chi hien khi cam luu dan. O nho ben trai la loai se doi sang khi lan chuot.
// - Ngay duoi thanh mau player: thanh thoi gian truoc khi no, hien tu luc rut chot toi luc no.
// PlayerGrenade tu tao ra trong Canvas, khoi dung tay.
public class UIGrenade : MonoBehaviour
{
    protected PlayerGrenade grenade;
    protected GameObject panel;
    protected RawImage mainIcon;
    protected RawImage nextIcon;
    protected TextMeshProUGUI nameText;
    protected TextMeshProUGUI countText;
    protected GameObject fuseBar;
    protected Image fuseFill;
    protected TextMeshProUGUI fuseText;
    protected int shownCount = -1;
    protected int shownFuse = -1;

    protected static readonly Color safeColor = new Color(1f, 0.8f, 0.2f);
    protected static readonly Color dangerColor = new Color(1f, 0.2f, 0.1f);
    protected static readonly Color backColor = new Color(0f, 0f, 0f, 0.55f);

    public static UIGrenade Create(PlayerGrenade grenade)
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        RectTransform root = UISwordCharge.NewRect("UIGrenade", canvas.transform, new Vector2(180f, 200f));
        root.anchorMin = root.anchorMax = new Vector2(1f, 0f);
        root.anchoredPosition = new Vector2(-105f, 180f); // phia tren nut Setting, Inventory
        root.SetAsFirstSibling(); // nam duoi shop, tui do, bang thua

        UIGrenade ui = root.gameObject.AddComponent<UIGrenade>();
        ui.grenade = grenade;
        ui.BuildPanel(root);
        ui.BuildFuse(canvas.transform);
        return ui;
    }

    protected virtual void BuildPanel(RectTransform root)
    {
        RectTransform box = UISwordCharge.NewRect("Content", root, Vector2.zero);
        UISwordCharge.Stretch(box);
        this.panel = box.gameObject;
        UISwordCharge.NewImage(box, backColor);
        this.mainIcon = this.NewIcon(box, 130f, new Vector2(0f, 10f));
        this.nameText = this.NewText(box, 16f, new Vector2(0f, 86f), new Vector2(180f, 26f));
        this.countText = this.NewText(box, 26f, new Vector2(62f, -42f), new Vector2(60f, 34f));
        this.NewText(box, 13f, new Vector2(0f, -78f), new Vector2(180f, 40f)).text = "Chuot phai: ngam\nChuot trai: nem, F: cat";

        RectTransform next = UISwordCharge.NewRect("Next", box, new Vector2(80f, 100f));
        next.anchoredPosition = new Vector2(-138f, -50f);
        UISwordCharge.NewImage(next, backColor);
        this.nextIcon = this.NewIcon(next, 60f, new Vector2(0f, 10f));
        this.nextIcon.color = new Color(1f, 1f, 1f, 0.6f);
        this.NewText(next, 12f, new Vector2(0f, -36f), new Vector2(80f, 20f)).text = "Lan chuot";
        this.panel.SetActive(false);
    }

    protected virtual void BuildFuse(Transform canvas)
    {
        PlayerHp playerHp = FindAnyObjectByType<PlayerHp>(FindObjectsInactive.Include);
        RectTransform bar = UISwordCharge.NewRect("FuseBar", playerHp != null ? playerHp.transform : canvas, new Vector2(160f, 12f));
        if (playerHp != null)
        {
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, -12f);
        }
        this.fuseBar = bar.gameObject;
        UISwordCharge.NewImage(bar, backColor);
        RectTransform fill = UISwordCharge.NewRect("Fill", bar, Vector2.zero);
        UISwordCharge.Stretch(fill);
        this.fuseFill = UISwordCharge.NewImage(fill, safeColor);
        this.fuseText = this.NewText(bar, 16f, new Vector2(108f, 0f), new Vector2(50f, 24f));
        this.fuseBar.SetActive(false);
    }

    protected virtual RawImage NewIcon(RectTransform parent, float iconSize, Vector2 position)
    {
        RectTransform rect = UISwordCharge.NewRect("Icon", parent, new Vector2(iconSize, iconSize));
        rect.anchoredPosition = position;
        RawImage icon = rect.gameObject.AddComponent<RawImage>();
        icon.raycastTarget = false;
        return icon;
    }

    protected virtual TextMeshProUGUI NewText(RectTransform parent, float fontSize, Vector2 position, Vector2 textSize)
    {
        RectTransform rect = UISwordCharge.NewRect("Text", parent, textSize);
        rect.anchoredPosition = position;
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    protected virtual void Update()
    {
        if (this.grenade == null) return;
        this.UpdatePanel();
        this.UpdateFuse();
    }

    protected virtual void UpdatePanel()
    {
        bool isShow = this.grenade.IsHolding && this.grenade.Current != null;
        if (this.panel.activeSelf != isShow) this.panel.SetActive(isShow);
        if (!isShow) return;

        GrenadeSO current = this.grenade.Current;
        this.mainIcon.texture = current.icon;
        this.nameText.text = current.displayName;
        int count = this.grenade.GetCount(current.itemCode);
        if (count != this.shownCount)
        {
            this.shownCount = count;
            this.countText.text = "x" + count;
        }

        // Da rut chot thi khong doi loai duoc nua
        GrenadeSO next = this.grenade.GetNext(1);
        bool hasNext = next != current && !this.grenade.IsThrowing;
        GameObject nextBox = this.nextIcon.transform.parent.gameObject;
        if (nextBox.activeSelf != hasNext) nextBox.SetActive(hasNext);
        if (hasNext) this.nextIcon.texture = next.icon;
    }

    protected virtual void UpdateFuse()
    {
        float left = this.grenade.FuseLeft;
        bool isShow = left >= 0f;
        if (this.fuseBar.activeSelf != isShow) this.fuseBar.SetActive(isShow);
        if (!isShow) return;

        float percent = this.grenade.FusePercent;
        this.fuseFill.rectTransform.anchorMax = new Vector2(percent, 1f);
        this.fuseFill.color = Color.Lerp(dangerColor, safeColor, percent * 1.5f - 0.25f);
        int tenth = Mathf.CeilToInt(left * 10f);
        if (tenth == this.shownFuse) return; // so khong doi thi khong tao chuoi moi
        this.shownFuse = tenth;
        this.fuseText.text = (tenth / 10f).ToString("0.0") + "s";
    }
}
