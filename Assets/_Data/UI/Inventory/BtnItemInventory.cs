using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Keo o nay tha len o khac de doi cho 2 mon. Lan chuot van cuon tui binh thuong.
public class BtnItemInventory : ButtonAbstract, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    [SerializeField] protected TextMeshProUGUI textItemName;
    [SerializeField] protected TextMeshProUGUI textItemCount;
    protected ItemInventory itemInventory;
    public ItemInventory ItemInventory => itemInventory;
    protected virtual void FixedUpdate()
    {
        this.ItemUpdating();
    }
    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadItemText();
        this.LoadItemCount();
    }
    protected virtual void LoadItemText()
    {
        if (textItemName != null) return;
        this.textItemName = transform.Find("ItemName").GetComponent<TextMeshProUGUI>();
    }
    protected virtual void LoadItemCount()
    {
        if (textItemCount != null) return;
        this.textItemCount = transform.Find("ItemCount").GetComponent<TextMeshProUGUI>();
    }
    public virtual void SetItem(ItemInventory itemInventory)
    {
        this.itemInventory = itemInventory;
        this.ShowIcon();
    }

    // Anh o tren, ten o duoi, so luong o goc phai tren. Mon chua co anh thi ten nam giua o
    protected virtual void ShowIcon()
    {
        this.LoadItemText(); // nut con dang tat nen Awake chua chay
        this.LoadItemCount();
        ItemProfileSO profile = this.itemInventory != null ? this.itemInventory.itemProfile : null;
        Texture2D icon = profile != null ? profile.icon : null;

        RectTransform nameRect = this.textItemName.rectTransform;
        nameRect.anchorMin = Vector2.zero;
        nameRect.anchorMax = icon != null ? new Vector2(1f, 0.32f) : Vector2.one;
        nameRect.offsetMin = new Vector2(5f, 4f);
        nameRect.offsetMax = new Vector2(-5f, icon != null ? 0f : -30f);
        this.textItemName.enableWordWrapping = true;
        this.textItemName.enableAutoSizing = true;
        this.textItemName.fontSizeMin = 12f;
        this.textItemName.fontSizeMax = 19f;
        this.textItemName.raycastTarget = false;

        if (icon != null)
        {
            RectTransform iconRect = UISwordCharge.NewRect("Icon", transform, Vector2.zero);
            iconRect.anchorMin = new Vector2(0f, 0.34f);
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(18f, 0f);
            iconRect.offsetMax = new Vector2(-18f, -6f);
            iconRect.SetAsFirstSibling(); // chu nam de len anh
            this.picture = iconRect.gameObject.AddComponent<RawImage>();
            this.picture.texture = icon;
            this.picture.raycastTarget = false;

            // Anh khong vuong thi cat bot hai ben, khong bop meo
            float aspect = (float)icon.width / icon.height;
            this.picture.uvRect = aspect >= 1f
                ? new Rect((1f - 1f / aspect) * 0.5f, 0f, 1f / aspect, 1f)
                : new Rect(0f, (1f - aspect) * 0.5f, 1f, aspect);
        }

        // So luong: nen den chu trang cho de doc tren moi anh
        this.countBadge = UISwordCharge.NewRect("NenSoLuong", transform, new Vector2(48f, 26f));
        this.countBadge.anchorMin = this.countBadge.anchorMax = this.countBadge.pivot = Vector2.one;
        this.countBadge.anchoredPosition = new Vector2(-4f, -4f);
        UISwordCharge.NewImage(this.countBadge, new Color(0f, 0f, 0f, 0.7f));
        RectTransform countRect = this.textItemCount.rectTransform;
        countRect.SetParent(this.countBadge, false);
        UISwordCharge.Stretch(countRect);
        this.textItemCount.enableAutoSizing = true;
        this.textItemCount.fontSizeMin = 10f;
        this.textItemCount.fontSizeMax = 18f;
        this.textItemCount.color = Color.white;
        this.textItemCount.alignment = TextAlignmentOptions.Center;
        this.textItemCount.raycastTarget = false;
    }

    protected RectTransform countBadge;
    protected RawImage picture;
    protected Image image;
    protected Color normalColor;

    protected virtual bool IsWeapon()
    {
        return this.itemInventory != null && this.itemInventory.itemProfile != null
            && WeaponSwitcher.IsWeapon(this.itemInventory.itemProfile.itemCode);
    }

    // Bam vu khi: chon de doi cho. Mon khac chua co tac dung gi
    protected override void OnClick()
    {
        if (this.IsWeapon() && InventoryUI.HasInstance) InventoryUI.Instance.ClickWeapon(this.itemInventory);
    }

    // ---------- Keo tha ----------

    protected bool isDragging = false;
    protected CanvasGroup canvasGroup;

    public virtual void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || this.itemInventory == null || !InventoryUI.HasInstance) return;
        this.isDragging = true;
        eventData.eligibleForClick = false; // keo roi tha lai cho cu thi khong tinh la bam
        InventoryUI.Instance.BeginDrag(this, eventData.position);
    }

    public virtual void OnDrag(PointerEventData eventData)
    {
        if (this.isDragging && InventoryUI.HasInstance) InventoryUI.Instance.Drag(eventData.position);
    }

    // Unity goi OnDrop cua o nhan truoc, roi moi goi OnEndDrag cua o dang keo
    public virtual void OnDrop(PointerEventData eventData)
    {
        if (InventoryUI.HasInstance) InventoryUI.Instance.DropOn(this);
    }

    public virtual void OnEndDrag(PointerEventData eventData)
    {
        this.StopDrag();
    }

    // Dang keo ma mon do bi dung het hoac tui bi dong thi OnEndDrag khong chay
    protected virtual void OnDisable()
    {
        this.StopDrag();
    }

    protected virtual void StopDrag()
    {
        if (!this.isDragging) return;
        this.isDragging = false;
        if (InventoryUI.HasInstance) InventoryUI.Instance.EndDrag();
    }

    public virtual void SetFaded(bool isFaded)
    {
        if (this.canvasGroup == null) this.canvasGroup = gameObject.AddComponent<CanvasGroup>();
        this.canvasGroup.alpha = isFaded ? 0.35f : 1f;
    }

    // Ve cai bong: co anh thi hien anh, khong thi hien ten
    public virtual void DrawGhost(RectTransform ghost)
    {
        UISwordCharge.NewImage(ghost, new Color(0f, 0f, 0f, 0.45f));
        RectTransform inside = UISwordCharge.NewRect("Anh", ghost, Vector2.zero);
        UISwordCharge.Stretch(inside);
        if (this.picture != null)
        {
            float side = Mathf.Min(ghost.sizeDelta.x, ghost.sizeDelta.y) - 16f;
            inside.anchorMin = inside.anchorMax = Vector2.one * 0.5f;
            inside.sizeDelta = Vector2.one * side;
            RawImage copy = inside.gameObject.AddComponent<RawImage>();
            copy.texture = this.picture.texture;
            copy.uvRect = this.picture.uvRect;
            copy.raycastTarget = false; // khong thi chinh cai bong che mat o ben duoi, khong tha duoc
            return;
        }
        TextMeshProUGUI label = inside.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = this.itemInventory.itemName;
        label.fontSize = 19f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    // Vu khi: hien phim so thay cho so luong, to mau cai dang chon de doi cho
    protected virtual void WeaponUpdating()
    {
        if (!this.IsWeapon() || !WeaponSwitcher.HasInstance) return;
        ItemCode code = this.itemInventory.itemProfile.itemCode;
        this.textItemName.text = "[" + WeaponSwitcher.Instance.GetSlotNumber(code) + "] " + this.itemInventory.itemName;
        this.textItemCount.text = WeaponSwitcher.Instance.Current == code ? "Cam" : "";

        if (this.image == null)
        {
            this.image = GetComponent<Image>();
            if (this.image == null) return;
            this.normalColor = this.image.color;
        }
        bool isSelected = InventoryUI.HasInstance && InventoryUI.Instance.SelectedWeapon == this.itemInventory;
        this.image.color = isSelected ? new Color(1f, 0.85f, 0.3f, 1f) : this.normalColor;
    }
    protected virtual void ItemUpdating()
    {
        this.textItemName.text = this.itemInventory.itemName;
        this.textItemCount.text = this.itemInventory.itemCount.ToString();
        this.WeaponUpdating();
        if (this.countBadge != null) this.countBadge.gameObject.SetActive(this.textItemCount.text != "");
        if (this.itemInventory.itemCount == 0)
        {   
            Destroy(this.gameObject);
        }

    }

  
}
