using TMPro;
using UnityEngine;

// 1 nut trong shop. Can 2 Text (TMP) con: "ItemName" (ten, cap, mo ta) va "ItemPrice" (gia).
// Khong dat ten dung thi script lay Text thu nhat lam ten, Text thu hai lam gia.
public class BtnShopItem : ButtonAbstract
{
    [SerializeField] protected TextMeshProUGUI textName;
    [SerializeField] protected TextMeshProUGUI textPrice;
    [SerializeField] protected ShopItemSO item;
    public ShopItemSO Item => item;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadTexts();
    }

    protected virtual void LoadTexts()
    {
        if (this.textName != null && this.textPrice != null) return;
        Transform nameObj = transform.Find("ItemName");
        Transform priceObj = transform.Find("ItemPrice");
        if (nameObj != null) this.textName = nameObj.GetComponent<TextMeshProUGUI>();
        if (priceObj != null) this.textPrice = priceObj.GetComponent<TextMeshProUGUI>();

        TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
        if (this.textName == null && texts.Length > 0) this.textName = texts[0];
        if (this.textPrice == null && texts.Length > 1) this.textPrice = texts[1];
    }

    public virtual void SetItem(ShopItemSO item)
    {
        this.item = item;
        this.Refresh();
    }

    protected virtual void Update()
    {
        this.Refresh();
    }

    protected virtual void Refresh()
    {
        if (this.item == null || !ShopManager.HasInstance) return;
        ShopManager shop = ShopManager.Instance;
        int level = shop.GetLevel(this.item.code);

        string levelText = this.item.IsConsumable ? "" : " (" + level + "/" + this.item.maxLevel + ")";
        string priceText = shop.IsMaxed(this.item) ? "MAX" : shop.GetPrice(this.item) + " " + this.item.CurrencyName();

        if (this.textName != null) this.textName.text = this.item.displayName + levelText + "\n<size=70%>" + this.item.description + "</size>";
        if (this.textPrice != null) this.textPrice.text = priceText;
        else if (this.textName != null) this.textName.text += "  -  " + priceText; // chi co 1 Text thi ghi gia chung

        if (this.button != null) this.button.interactable = shop.CanBuy(this.item, out _);
    }

    protected override void OnClick()
    {
        if (this.item == null || !ShopManager.HasInstance) return;
        ShopManager.Instance.Buy(this.item, out string message);
        if (UIShop.HasInstance) UIShop.Instance.ShowMessage(message);
    }
}
