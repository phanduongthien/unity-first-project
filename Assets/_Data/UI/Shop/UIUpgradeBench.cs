using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Bang cua ban nang cap: ben trai chon do (anh cua Thien), ben phai la chi so bay gio -> sau khi nang.
// O giua de trong cho thay mon do nam tren ban. UpgradeBench tu tao trong Canvas, khoi dung tay.
public class UIUpgradeBench : MonoBehaviour
{
    protected UpgradeBench bench;
    protected EnemySpawning enemySpawning;
    protected readonly List<Image> entryBoxes = new List<Image>();
    protected readonly List<UIUpgradeRow> rows = new List<UIUpgradeRow>();
    protected RectTransform rightPanel;
    protected TextMeshProUGUI titleText, moneyText, messageText;
    protected Button waveButton;
    protected float messageTimer = 0f;

    protected static readonly Color panelColor = new Color(0.05f, 0.06f, 0.08f, 0.82f);
    protected static readonly Color boxColor = new Color(1f, 1f, 1f, 0.08f);
    protected static readonly Color selectedColor = new Color(1f, 0.75f, 0.2f, 0.45f);
    protected static readonly Color buttonColor = new Color(0.2f, 0.55f, 0.25f, 1f);

    public static UIUpgradeBench Create(UpgradeBench bench)
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        RectTransform root = UISwordCharge.NewRect("UIUpgradeBench", canvas.transform, Vector2.zero);
        UISwordCharge.Stretch(root);
        UIUpgradeBench ui = root.gameObject.AddComponent<UIUpgradeBench>();
        ui.bench = bench;
        ui.enemySpawning = FindAnyObjectByType<EnemySpawning>();
        ui.Build(root);
        root.gameObject.SetActive(false);
        return ui;
    }

    // ===== Dung giao dien =====

    protected virtual void Build(RectTransform root)
    {
        List<BenchEntry> entries = this.bench.Entries;
        RectTransform left = this.NewPanel("Left", root, 0f, new Vector2(350f, 90f + entries.Count * 100f));
        this.NewText(left, "BAN NANG CAP", 30f, new Vector2(0f, -15f), new Vector2(320f, 50f), TextAlignmentOptions.Center);
        for (int i = 0; i < entries.Count; i++) this.BuildEntry(left, entries[i], i);

        this.rightPanel = this.NewPanel("Right", root, 1f, new Vector2(480f, 800f));
        this.titleText = this.NewText(this.rightPanel, "", 34f, new Vector2(0f, -15f), new Vector2(440f, 50f), TextAlignmentOptions.Center);
        this.moneyText = this.NewText(this.rightPanel, "", 22f, new Vector2(0f, -65f), new Vector2(440f, 60f), TextAlignmentOptions.Center);
        for (int i = 0; i < 3; i++)
        {
            UIUpgradeRow row = UIUpgradeRow.Create(this, this.rightPanel, new Vector2(0f, -135f - i * 175f));
            this.rows.Add(row);
        }
        this.messageText = this.NewText(this.rightPanel, "", 22f, new Vector2(0f, -662f), new Vector2(440f, 56f), TextAlignmentOptions.Center);
        this.waveButton = this.NewButton(this.rightPanel, "Danh tiep", new Vector2(-112f, -725f), new Vector2(210f, 58f), buttonColor, out _);
        this.waveButton.onClick.AddListener(this.StartWave);
        Button close = this.NewButton(this.rightPanel, "Dong (E)", new Vector2(112f, -725f), new Vector2(210f, 58f), new Color(0.5f, 0.2f, 0.2f), out _);
        close.onClick.AddListener(this.bench.Close);
    }

    protected virtual void BuildEntry(RectTransform parent, BenchEntry entry, int index)
    {
        Button button = this.NewButton(parent, "", new Vector2(0f, -75f - index * 100f), new Vector2(320f, 92f), boxColor, out TextMeshProUGUI label);
        this.entryBoxes.Add(button.GetComponent<Image>());
        button.onClick.AddListener(() => this.Choose(entry));

        label.text = entry.displayName;
        label.alignment = TextAlignmentOptions.Left;
        label.rectTransform.offsetMin = new Vector2(105f, 0f);
        if (entry.icon == null) return;
        RectTransform rect = UISwordCharge.NewRect("Icon", button.transform, new Vector2(80f, 80f));
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(8f, 0f);
        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = entry.icon;
        image.raycastTarget = false;
        // Anh hinh chu nhat: cat phan giua thanh hinh vuong, khong bi bop meo
        float aspect = (float)entry.icon.width / entry.icon.height;
        image.uvRect = aspect >= 1f
            ? new Rect((1f - 1f / aspect) * 0.5f, 0f, 1f / aspect, 1f)
            : new Rect(0f, (1f - aspect) * 0.5f, 1f, aspect);
    }

    // sideX = 0: dinh mep trai man hinh, 1: dinh mep phai
    protected virtual RectTransform NewPanel(string panelName, RectTransform parent, float sideX, Vector2 size)
    {
        RectTransform panel = UISwordCharge.NewRect(panelName, parent, size);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(sideX, 0.5f);
        panel.anchoredPosition = new Vector2(sideX < 0.5f ? 30f : -30f, 0f);
        UISwordCharge.NewImage(panel, panelColor).raycastTarget = true;
        return panel;
    }

    // Vi tri tinh tu mep tren, giua khung cha
    public virtual TextMeshProUGUI NewText(RectTransform parent, string text, float fontSize, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
    {
        RectTransform rect = UISwordCharge.NewRect("Text", parent, size);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    public virtual Button NewButton(RectTransform parent, string text, Vector2 position, Vector2 size, Color color, out TextMeshProUGUI label)
    {
        RectTransform rect = UISwordCharge.NewRect("Button", parent, size);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        Image image = UISwordCharge.NewImage(rect, color);
        image.raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None; // phim WASD khong nhay qua nut khac
        button.navigation = navigation;

        label = this.NewText(rect, text, 24f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        UISwordCharge.Stretch(label.rectTransform);
        return button;
    }

    // ===== Mo, dong, bam nut =====

    public virtual void Show()
    {
        this.messageTimer = 0f;
        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // nam tren cac thanh mau, skill
        this.Refresh();
    }

    public virtual void Hide()
    {
        gameObject.SetActive(false);
    }

    protected virtual void Choose(BenchEntry entry)
    {
        this.ClearFocus();
        this.messageTimer = 0f;
        this.bench.Select(entry);
        this.Refresh();
    }

    public virtual void Upgrade(ShopItemSO item)
    {
        this.ClearFocus();
        this.bench.Upgrade(item, out string message);
        this.messageText.text = message;
        this.messageTimer = 2.5f;
        this.Refresh();
    }

    protected virtual void StartWave()
    {
        this.ClearFocus();
        if (this.enemySpawning != null) this.enemySpawning.StartNextWaveNow();
        this.bench.Close();
    }

    // Nut vua bam con duoc "chon", bam Space se bam lai nut do -> bo chon
    protected virtual void ClearFocus()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    protected virtual void Update()
    {
        if (this.messageTimer > 0f) this.messageTimer -= Time.unscaledDeltaTime;
        else if (this.messageText.text != "") this.messageText.text = "";
        this.Refresh();
    }

    protected virtual void Refresh()
    {
        BenchEntry selected = this.bench.Selected;
        if (selected == null || !ShopManager.HasInstance) return;
        for (int i = 0; i < this.entryBoxes.Count; i++)
            this.entryBoxes[i].color = this.bench.Entries[i] == selected ? selectedColor : boxColor;

        this.titleText.text = selected.displayName;
        this.moneyText.text = this.GetMoneyText();
        for (int i = 0; i < this.rows.Count; i++)
            this.rows[i].Refresh(i < selected.upgrades.Count ? selected.upgrades[i] : null, selected.sword);
        this.waveButton.interactable = this.enemySpawning != null && !this.enemySpawning.IsWaveRunning;
    }

    protected virtual string GetMoneyText()
    {
        ShopManager shop = ShopManager.Instance;
        string text = "Vang " + shop.GetMoney(ItemCode.Gold) + "    Exp " + shop.GetMoney(ItemCode.PlayerExp) + "    Wand " + shop.GetMoney(ItemCode.Wand);
        if (this.enemySpawning == null) return text;
        if (this.enemySpawning.IsWaveRunning) return text + "\n<color=#FF7766>Dang co quai!</color>";
        return text + "\nDot sau bat dau sau " + Mathf.CeilToInt(this.enemySpawning.ShopTimeLeft) + " giay";
    }
}
