using UnityEngine;

// Gan vao 1 Text (TMP) giua man hinh. Player chet: hien "Hoi sinh sau 12s" va gia hoi sinh ngay.
// Dang dung trong Shop/Gara ma da dong bang: nhac phim mo lai. Con lai thi de trong.
public class TextRespawn : TextAbstract
{
    [SerializeField] protected string message = "Hoi sinh sau {0}s";

    protected virtual void Update()
    {
        if (this.textPro == null) return;
        if (!PlayerCtrl.HasInstance || !PlayerCtrl.Instance.IsDead)
        {
            string hint = this.GetShopHint();
            if (this.textPro.text != hint) this.textPro.text = hint;
            return;
        }
        int seconds = Mathf.CeilToInt(PlayerCtrl.Instance.DameReceiver.RespawnTimer);
        this.textPro.text = string.Format(this.message, seconds) + this.GetReviveHint();
    }

    protected virtual string GetShopHint()
    {
        if (ShopZone.Current == null || !ShopZone.Current.HasPanel || !UIShop.HasInstance || UIShop.Instance.IsShow || !InputHotkeys.HasInstance) return "";
        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return "";
        return "Bam " + InputHotkeys.Instance.ShopPanelKey + " de mo " + ShopZone.Current.Type;
    }

    protected virtual string GetReviveHint()
    {
        if (!ShopManager.HasInstance || !InputHotkeys.HasInstance) return "";
        ShopItemSO revive = ShopManager.Instance.FindItem(ShopItemCode.InstantRevive);
        if (revive == null) return "";
        string price = ShopManager.Instance.GetPrice(revive) + " " + revive.CurrencyName();
        if (!ShopManager.Instance.CanBuy(revive, out _)) return "\n<size=70%>Hoi sinh ngay can " + price + "</size>";
        return "\n<size=70%>Bam " + InputHotkeys.Instance.ReviveKey + " hoi sinh ngay (" + price + ")</size>";
    }
}
