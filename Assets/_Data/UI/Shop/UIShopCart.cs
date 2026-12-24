using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Chu huong dan duoi tam ngam (hang tren ke, quay, cua, ban nang cap) va gio hang ben phai khi dang trong Shop.
// ShopCart tu tao ra trong Canvas, khoi dung tay.
public class UIShopCart : MonoBehaviour
{
    protected ShopCart cart;
    protected GameObject promptBox;
    protected TextMeshProUGUI promptText;
    protected Image holdFill;
    protected GameObject cartBox;
    protected TextMeshProUGUI cartText;

    public static UIShopCart Create(ShopCart cart)
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;
        RectTransform root = UISwordCharge.NewRect("UIShopCart", canvas.transform, Vector2.zero);
        UISwordCharge.Stretch(root);
        root.SetAsFirstSibling(); // nam duoi tui do, setting, bang thua

        UIShopCart ui = root.gameObject.AddComponent<UIShopCart>();
        ui.cart = cart;
        ui.Build(root);
        return ui;
    }

    protected virtual void Build(RectTransform root)
    {
        RectTransform prompt = UISwordCharge.NewRect("Prompt", root, new Vector2(460f, 120f));
        prompt.anchoredPosition = new Vector2(0f, -150f);
        UISwordCharge.NewImage(prompt, new Color(0f, 0f, 0f, 0.6f));
        this.promptBox = prompt.gameObject;
        this.promptText = this.NewText(prompt, 22f, TextAlignmentOptions.Center);

        RectTransform bar = UISwordCharge.NewRect("HoldBar", prompt, Vector2.zero);
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = new Vector2(0f, 0f);
        bar.pivot = new Vector2(0f, 0f);
        bar.sizeDelta = new Vector2(0f, 8f); // cao 8, rong theo anchorMax.x
        bar.anchoredPosition = Vector2.zero;
        this.holdFill = UISwordCharge.NewImage(bar, new Color(1f, 0.8f, 0.2f));

        RectTransform box = UISwordCharge.NewRect("Cart", root, new Vector2(330f, 330f));
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(1f, 0.5f);
        box.anchoredPosition = new Vector2(-20f, 20f);
        UISwordCharge.NewImage(box, new Color(0f, 0f, 0f, 0.6f));
        this.cartBox = box.gameObject;
        this.cartText = this.NewText(box, 20f, TextAlignmentOptions.TopLeft);
    }

    protected virtual TextMeshProUGUI NewText(RectTransform parent, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = UISwordCharge.NewRect("Text", parent, Vector2.zero);
        UISwordCharge.Stretch(rect);
        rect.offsetMin = new Vector2(14f, 12f);
        rect.offsetMax = new Vector2(-14f, -10f);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    protected virtual void LateUpdate()
    {
        if (this.cart == null) return;
        bool isShopping = this.cart.IsShopping();
        string prompt = this.GetPrompt(isShopping);
        this.SetActive(this.promptBox, prompt != "");
        this.SetActive(this.cartBox, isShopping);
        if (prompt != "" && this.promptText.text != prompt) this.promptText.text = prompt;
        this.holdFill.rectTransform.anchorMax = new Vector2(this.cart.HoldPercent, 0f);
        if (!isShopping) return;
        string list = this.GetCartText();
        if (this.cartText.text != list) this.cartText.text = list;
    }

    protected virtual string GetPrompt(bool isShopping)
    {
        if (UpgradeBench.IsOpen) return "";
        if (this.cart.Message != "") return this.cart.Message;
        string other = ShopInteract.HasInstance ? ShopInteract.Instance.Prompt : ""; // cua, ban nang cap
        if (!isShopping || !InputHotkeys.HasInstance) return other;
        string key = InputHotkeys.Instance.ShopPanelKey.ToString();
        if (this.cart.IsAtCounter) return "Giu " + key + " de tra tien\n" + this.GetTotalText();
        if (this.cart.Focus == null) return other;

        ShopItemSO item = this.cart.Focus.Item;
        string text = item.displayName + " - " + this.cart.GetNextPrice(item) + " " + item.CurrencyName()
            + "\n<size=75%>" + item.description + "</size>\n";
        return text + (this.cart.CanTake(item, out string reason) ? "Giu " + key + " de lay" : "<color=#FF7766>" + reason + "</color>");
    }

    protected virtual string GetCartText()
    {
        string text = "GIO HANG\n<size=80%>Vang dang co: " + ShopManager.Instance.GetMoney(ItemCode.Gold) + "</size>\n\n";
        if (this.cart.Items.Count == 0) return text + "<size=80%>Nhin vao mon do tren ke\nroi giu phim de lay</size>";

        List<ShopItemSO> shown = new List<ShopItemSO>();
        foreach (ShopItemSO item in this.cart.Items)
        {
            if (shown.Contains(item)) continue;
            shown.Add(item);
            text += this.cart.CountOf(item) + " x " + item.displayName + "\n";
        }
        return text + "\n" + this.GetTotalText() + "\n<size=80%>Ra quay de tra tien</size>";
    }

    protected virtual string GetTotalText()
    {
        return "Tong: " + this.cart.GetTotal(ItemCode.Gold) + " Vang";
    }

    protected virtual void SetActive(GameObject obj, bool active)
    {
        if (obj.activeSelf != active) obj.SetActive(active);
    }
}
