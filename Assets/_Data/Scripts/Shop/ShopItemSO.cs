using UnityEngine;

// 1 mon trong shop = 1 file .asset kieu nay, nam trong thu muc Resources/ShopItems.
// Tao them: chuot phai Project > Create > ScriptableObjects > ShopItem.
[CreateAssetMenu(fileName = "ShopItem", menuName = "ScriptableObjects/ShopItem", order = 2)]
public class ShopItemSO : ScriptableObject
{
    public ShopItemCode code;
    public string displayName;              // font TMP mac dinh khong co dau -> viet khong dau
    [TextArea] public string description;
    public ItemCode currency = ItemCode.Gold; // Gold, PlayerExp hoac Wand
    public int basePrice = 50;
    public float priceGrowth = 1.5f;        // moi lan mua gia nhan them bao nhieu (1 = gia khong doi)
    public int maxLevel = 10;               // 0 = mua bao nhieu lan cung duoc (do dung 1 lan nhu tui mau)
    public int order = 0;                   // so nho xep len tren

    public virtual bool IsConsumable => this.maxLevel <= 0;

    // Mon len duoc nhieu cap = nang cap -> ban o Gara. Con lai (do dung 1 lan, kiem...) -> ban o Shop
    public virtual ShopType SoldAt => this.maxLevel > 1 ? ShopType.Gara : ShopType.Shop;

    // level = so lan da mua. Lan dau (level 0) = basePrice
    public virtual int GetPrice(int level)
    {
        return Mathf.RoundToInt(this.basePrice * Mathf.Pow(this.priceGrowth, level));
    }

    public virtual string CurrencyName()
    {
        if (this.currency == ItemCode.PlayerExp) return "Exp";
        if (this.currency == ItemCode.Wand) return "Wand";
        return "Vang";
    }
}
