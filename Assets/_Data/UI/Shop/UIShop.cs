using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Bang Shop. Tu mo khi het dot quai (GameState.Shop), tu dong khi dot moi bat dau.
// Bam P (InputHotkeys) de mo/dong bang tay.
// Can: 1 object con "ShowHide" chua noi dung, trong do co 1 nut mau BtnShopItem (se bi an,
// script nhan ban no cho moi mon) va 1 Text (TMP) ten "TextShopInfo" hien tien + thoi gian.
public class UIShop : SaiSingleton<UIShop>
{
    protected bool isShow = true;
    public bool IsShow => isShow;

    [SerializeField] protected Transform showHide;
    [SerializeField] protected BtnShopItem defaultBtn;
    [SerializeField] protected TextMeshProUGUI textInfo;
    [SerializeField] protected EnemySpawning enemySpawning;
    [SerializeField] protected float messageTime = 2f;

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
        if (state == GameState.Shop) this.Show();
        else this.Hide(); // Wave, BossWave, GameOver
    }

    protected virtual void LateUpdate()
    {
        if (InputHotkeys.HasInstance && InputHotkeys.Instance.IsToogleShopUI) this.Toggle();
    }

    protected virtual void Update()
    {
        if (!this.isShow) return;
        if (this.messageTimer > 0f) this.messageTimer -= Time.unscaledDeltaTime;
        this.UpdateInfo();
    }

    public virtual void Show()
    {
        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return;
        this.isShow = true;
        if (this.showHide != null) this.showHide.gameObject.SetActive(true);
        this.CreateButtons();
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

        if (this.enemySpawning != null && !this.enemySpawning.IsWaveRunning)
            text += "\nDot sau bat dau sau " + Mathf.CeilToInt(this.enemySpawning.ShopTimeLeft) + " giay";
        else
            text += "\nDang co quai! (P de dong)";

        if (this.messageTimer > 0f) text += "\n" + this.message;
        this.textInfo.text = text;
    }
}
