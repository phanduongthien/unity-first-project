using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bang mua do, dung chung cho 2 cua hang. Buoc vao Gara (ShopZone.HasPanel) thi tu mo va chi hien mon cua noi do,
// buoc ra thi tu dong. Dang o trong co the bam E (InputHotkeys) de dong/mo lai.
// Can: 1 object con "ShowHide" chua noi dung, trong do co 1 nut mau BtnShopItem (se bi an,
// script nhan ban no cho moi mon), 1 Image "Background" va 1 Text (TMP) ten "TextShopInfo" hien tien + thoi gian.
public class UIShop : SaiSingleton<UIShop>
{
    protected bool isShow = true;
    public bool IsShow => isShow;

    [SerializeField] protected Transform showHide;
    [SerializeField] protected BtnShopItem defaultBtn;
    [SerializeField] protected TextMeshProUGUI textInfo;
    [SerializeField] protected EnemySpawning enemySpawning;
    [SerializeField] protected float messageTime = 2f;

    [Header("Khung cuon (tu tao luc Play)")]
    [SerializeField] protected float headerHeight = 95f;  // chua cho phia tren cho dong tien + thoi gian
    [SerializeField] protected float footerHeight = 75f;  // chua cho phia duoi cho nut Danh tiep
    [SerializeField] protected float barWidth = 22f;
    [SerializeField] protected float scrollSpeed = 60f;   // lan 1 nac chuot thi di bao nhieu
    protected ScrollRect scroll;
    protected ShopZone zone; // cua hang dang dung, o ngoai thi null

    protected List<BtnShopItem> btnItems = new List<BtnShopItem>();
    protected string message = "";
    protected float messageTimer = 0f;

    protected override void Start()
    {
        base.Start();
        this.Hide();
        if (this.defaultBtn != null) this.defaultBtn.gameObject.SetActive(false);
        if (GameManager.HasInstance) GameManager.Instance.OnStateChanged += this.OnGameStateChanged;
    }

    protected virtual void OnDestroy()
    {
        if (GameManager.HasInstance) GameManager.Instance.OnStateChanged -= this.OnGameStateChanged;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadShowHide();
        this.LoadDefaultBtn();
        this.LoadTextInfo();
        this.LoadEnemySpawning();
    }

    protected virtual void LoadShowHide()
    {
        if (this.showHide != null) return;
        this.showHide = transform.Find("ShowHide");
        if (this.showHide == null) Debug.LogError(transform.name + ": thieu object con ShowHide", gameObject);
    }

    protected virtual void LoadDefaultBtn()
    {
        if (this.defaultBtn != null) return;
        this.defaultBtn = GetComponentInChildren<BtnShopItem>(true); // true: tim ca object dang tat
        if (this.defaultBtn == null) Debug.LogWarning(transform.name + ": chua co nut mau BtnShopItem", gameObject);
    }

    protected virtual void LoadTextInfo()
    {
        if (this.textInfo != null) return;
        Transform info = this.FindDeep(transform, "TextShopInfo");
        if (info != null) this.textInfo = info.GetComponent<TextMeshProUGUI>();
    }

    protected virtual void LoadEnemySpawning()
    {
        if (this.enemySpawning != null) return;
        this.enemySpawning = FindAnyObjectByType<EnemySpawning>();
    }

    // transform.Find chi tim con truc tiep, ham nay tim ca chau chat
    protected virtual Transform FindDeep(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform found = this.FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    protected virtual void OnGameStateChanged(GameState state)
    {
        if (state != GameState.Shop) this.Hide(); // Wave, BossWave, GameOver. Con o trong cua hang thi bam E mo lai
    }

    protected virtual void LateUpdate()
    {
        // Shop da bay hang tren ke thi mua bang ShopCart, khong mo bang
        ShopZone current = ShopZone.Current != null && ShopZone.Current.HasPanel ? ShopZone.Current : null;
        if (this.zone != current)
        {
            this.zone = current;
            if (this.zone != null) this.Show();
            else this.Hide();
            return;
        }
        if (this.zone != null && InputHotkeys.HasInstance && InputHotkeys.Instance.IsToogleShopUI) this.Toggle();
    }

    protected virtual void Update()
    {
        if (!this.isShow) return;
        if (this.messageTimer > 0f) this.messageTimer -= Time.unscaledDeltaTime;
        this.UpdateInfo();
    }

    public virtual void Show()
    {
        if (this.zone == null) return; // phai dung trong cua hang
        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return;
        this.messageTimer = 0f;
        this.isShow = true;
        if (this.showHide != null) this.showHide.gameObject.SetActive(true);
        this.CreateButtons();
        this.FilterButtons();
        if (this.scroll != null) this.scroll.verticalNormalizedPosition = 1f; // mo shop la o tren cung
    }

    public virtual void Hide()
    {
        this.isShow = false;
        if (this.showHide != null) this.showHide.gameObject.SetActive(false);
    }

    public virtual void Toggle()
    {
        if (this.isShow) this.Hide();
        else this.Show();
    }

    // Chi hien mon ma cua hang nay ban
    protected virtual void FilterButtons()
    {
        foreach (BtnShopItem btn in this.btnItems)
            btn.gameObject.SetActive(ShopManager.Instance.IsSoldAt(btn.Item, this.zone.Type));
        if (this.scroll != null) LayoutRebuilder.ForceRebuildLayoutImmediate(this.scroll.content);
    }

    // Tao nut cho moi mon (chi tao 1 lan). Goi luc Show vi ShopManager tu tao sau khi scene load
    protected virtual void CreateButtons()
    {
        if (this.btnItems.Count > 0) return;
        if (this.defaultBtn == null || !ShopManager.HasInstance) return;

        foreach (ShopItemSO item in ShopManager.Instance.Items)
        {
            BtnShopItem newBtn = Instantiate(this.defaultBtn);
            newBtn.transform.SetParent(this.defaultBtn.transform.parent, false);
            newBtn.name = "Btn" + item.code;
            newBtn.SetItem(item);
            newBtn.gameObject.SetActive(true);
            this.btnItems.Add(newBtn);
        }
        this.CreateScroll();
    }

    // Boc danh sach nut vao khung cuon vua trong Background. Them bao nhieu mon cung khong tran ra ngoai
    protected virtual void CreateScroll()
    {
        RectTransform content = this.defaultBtn.transform.parent as RectTransform;
        RectTransform background = this.showHide.Find("Background") as RectTransform;
        GridLayoutGroup grid = content != null ? content.GetComponent<GridLayoutGroup>() : null;
        if (grid == null || background == null)
        {
            Debug.LogWarning(transform.name + ": thieu Background hoac GridLayoutGroup, shop khong cuon duoc", gameObject);
            return;
        }

        RectTransform view = this.CreateRect("ItemScroll", this.showHide);
        view.SetSiblingIndex(content.GetSiblingIndex()); // nam tren nen, duoi nut Danh tiep
        view.anchorMin = background.anchorMin;
        view.anchorMax = background.anchorMax;
        view.pivot = background.pivot;
        view.anchoredPosition = background.anchoredPosition;
        view.sizeDelta = background.sizeDelta;
        view.offsetMin += new Vector2(10f, this.footerHeight);
        view.offsetMax -= new Vector2(10f + this.barWidth, this.headerHeight);
        view.gameObject.AddComponent<RectMask2D>(); // cat phan nut nam ngoai khung
        view.gameObject.AddComponent<Image>().color = Color.clear; // de lan chuot o khe giua cac nut van cuon duoc

        content.SetParent(view, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero; // rong bang khung, cao thi ContentSizeFitter tu tinh
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Khung rong bao nhieu thi xep vua bay nhieu cot
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, Mathf.FloorToInt(
            (view.rect.width - grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
        grid.childAlignment = TextAnchor.UpperCenter;

        this.scroll = view.gameObject.AddComponent<ScrollRect>();
        this.scroll.viewport = view;
        this.scroll.content = content;
        this.scroll.horizontal = false;
        this.scroll.movementType = ScrollRect.MovementType.Clamped;
        this.scroll.scrollSensitivity = this.scrollSpeed;
        this.scroll.verticalScrollbar = this.CreateScrollbar(view);
        this.scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; // it mon thi an thanh keo
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }

    // Thanh keo ben phai khung cuon
    protected virtual Scrollbar CreateScrollbar(RectTransform view)
    {
        RectTransform bar = this.CreateRect("Scrollbar", this.showHide);
        bar.SetSiblingIndex(view.GetSiblingIndex() + 1);
        bar.anchorMin = view.anchorMin;
        bar.anchorMax = view.anchorMax;
        bar.pivot = view.pivot;
        bar.offsetMin = new Vector2(view.offsetMax.x, view.offsetMin.y);
        bar.offsetMax = new Vector2(view.offsetMax.x + this.barWidth, view.offsetMax.y);
        bar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        RectTransform handle = this.CreateRect("Handle", bar);
        handle.sizeDelta = Vector2.zero; // Scrollbar tu dat anchor cho tay nam
        Image handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = new Color(1f, 0.85f, 0.2f, 1f); // vang giong chu gia tien

        Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        Navigation navigation = scrollbar.navigation;
        navigation.mode = Navigation.Mode.None; // phim WASD di chuyen khong lam cuon shop
        scrollbar.navigation = navigation;
        return scrollbar;
    }

    protected virtual RectTransform CreateRect(string rectName, Transform parent)
    {
        GameObject obj = new GameObject(rectName, typeof(RectTransform));
        obj.layer = gameObject.layer;
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    public virtual void ShowMessage(string text)
    {
        this.message = text;
        this.messageTimer = this.messageTime;
    }

    protected virtual void UpdateInfo()
    {
        if (this.textInfo == null) return;
        int gold = ShopManager.HasInstance ? ShopManager.Instance.GetMoney(ItemCode.Gold) : 0;
        int exp = ShopManager.HasInstance ? ShopManager.Instance.GetMoney(ItemCode.PlayerExp) : 0;
        string text = "Vang: " + gold + "    Exp: " + exp;
        if (this.zone != null) text = this.zone.GetTitle() + "    " + text;

        if (this.enemySpawning != null && !this.enemySpawning.IsWaveRunning)
            text += "\nDot sau bat dau sau " + Mathf.CeilToInt(this.enemySpawning.ShopTimeLeft) + " giay";
        else
            text += "\nDang co quai!";
        if (InputHotkeys.HasInstance) text += " (" + InputHotkeys.Instance.ShopPanelKey + " de dong)";

        if (this.messageTimer > 0f) text += "\n" + this.message;
        this.textInfo.text = text;
    }
}
