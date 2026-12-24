using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 1 dong nang cap: ten, cap, chi so bay gio -> sau khi nang, va nut tra tien.
public class UIUpgradeRow : MonoBehaviour
{
    protected ShopItemSO item;
    protected TextMeshProUGUI infoText, priceText;
    protected Button button;

    public static UIUpgradeRow Create(UIUpgradeBench ui, RectTransform parent, Vector2 position)
    {
        RectTransform rect = UISwordCharge.NewRect("Row", parent, new Vector2(440f, 165f));
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
        UISwordCharge.NewImage(rect, new Color(1f, 1f, 1f, 0.08f));

        UIUpgradeRow row = rect.gameObject.AddComponent<UIUpgradeRow>();
        row.infoText = ui.NewText(rect, "", 23f, new Vector2(0f, -8f), new Vector2(410f, 98f), TextAlignmentOptions.TopLeft);
        row.button = ui.NewButton(rect, "", new Vector2(0f, -110f), new Vector2(410f, 46f), new Color(0.2f, 0.55f, 0.25f), out row.priceText);
        row.button.onClick.AddListener(() => ui.Upgrade(row.item));
        return row;
    }

    public virtual void Refresh(ShopItemSO newItem, SwordSO sword)
    {
        this.item = newItem;
        if (gameObject.activeSelf != (newItem != null)) gameObject.SetActive(newItem != null);
        if (newItem == null) return;

        ShopManager shop = ShopManager.Instance;
        bool isMaxed = shop.IsMaxed(newItem);
        string now = UpgradeStat.GetValue(newItem.code, sword, 0);
        string text = "<b>" + newItem.displayName + "</b>   cap " + shop.GetLevel(newItem.code) + "/" + newItem.maxLevel
            + "\n<size=85%>" + UpgradeStat.GetName(newItem.code) + "</size>\n<size=120%>" + now;
        if (!isMaxed) text += " -> <color=#7CFF7C>" + UpgradeStat.GetValue(newItem.code, sword, 1) + "</color>";
        this.SetText(this.infoText, text + "</size>");

        bool canBuy = shop.CanBuy(newItem, out string reason);
        string price = "Nang cap - " + shop.GetPrice(newItem) + " " + newItem.CurrencyName();
        if (isMaxed) price = "Da toi da";
        else if (!canBuy) price = "<size=85%>" + shop.GetPrice(newItem) + " " + newItem.CurrencyName() + " - " + reason + "</size>";
        this.SetText(this.priceText, price);
        this.button.interactable = canBuy;
    }

    protected virtual void SetText(TextMeshProUGUI label, string text)
    {
        if (label.text != text) label.text = text;
    }
}
