using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Thanh gong ulti o duoi man hinh, chi hien khi cam kiem. Vach trang o giua = moc "ulti nua".
// AttackSword tu tao ra trong Canvas, khoi dung tay.
public class UISwordCharge : MonoBehaviour
{
    protected AttackSword attack;
    protected GameObject content;
    protected Image fill;
    protected TextMeshProUGUI label;

    protected static readonly Color waitColor = new Color(0.6f, 0.6f, 0.6f);
    protected static readonly Color halfColor = new Color(1f, 0.8f, 0.2f);
    protected static readonly Color fullColor = new Color(1f, 0.35f, 0.15f);

    public static UISwordCharge Create(AttackSword attack)
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        RectTransform root = NewRect("UISwordCharge", canvas.transform, new Vector2(320f, 18f));
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 110f);
        root.SetAsFirstSibling(); // nam duoi shop, tui do, bang thua

        UISwordCharge ui = root.gameObject.AddComponent<UISwordCharge>();
        ui.attack = attack;
        ui.Build(root);
        return ui;
    }

    protected virtual void Build(RectTransform root)
    {
        RectTransform box = NewRect("Content", root, Vector2.zero);
        Stretch(box);
        this.content = box.gameObject;
        NewImage(box, new Color(0f, 0f, 0f, 0.55f));

        RectTransform fillRect = NewRect("Fill", box, Vector2.zero);
        Stretch(fillRect);
        this.fill = NewImage(fillRect, waitColor);

        RectTransform mark = NewRect("HalfMark", box, new Vector2(3f, 0f));
        mark.anchorMin = new Vector2(this.attack.HalfPercent, 0f);
        mark.anchorMax = new Vector2(this.attack.HalfPercent, 1f);
        mark.anchoredPosition = Vector2.zero;
        NewImage(mark, Color.white);

        RectTransform text = NewRect("Label", box, new Vector2(320f, 26f));
        text.anchoredPosition = new Vector2(0f, 24f);
        this.label = text.gameObject.AddComponent<TextMeshProUGUI>();
        this.label.fontSize = 18f;
        this.label.alignment = TextAlignmentOptions.Center;
        this.label.raycastTarget = false;
    }

    protected virtual void Update()
    {
        bool isShow = this.attack != null && WeaponSwitcher.HasInstance && WeaponSwitcher.Instance.IsHoldingSword;
        if (this.content.activeSelf != isShow) this.content.SetActive(isShow);
        if (!isShow) return;

        float percent = this.attack.IsCharging ? this.attack.ChargePercent : 0f;
        this.fill.rectTransform.anchorMax = new Vector2(percent, 1f);
        this.fill.color = percent >= 1f ? fullColor : percent >= this.attack.HalfPercent ? halfColor : waitColor;

        string text = "Giu chuot phai: ulti";
        if (this.attack.CooldownLeft > 0f) text = "Ulti: " + Mathf.CeilToInt(this.attack.CooldownLeft) + "s";
        else if (percent >= 1f) text = "ULTI DAY!";
        else if (percent >= this.attack.HalfPercent) text = "Ulti nua";
        if (this.label.text != text) this.label.text = text;
    }

    public static RectTransform NewRect(string objName, Transform parent, Vector2 size)
    {
        RectTransform rect = new GameObject(objName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static Image NewImage(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false; // khong chan chuot cua cac nut khac
        return image;
    }
}
