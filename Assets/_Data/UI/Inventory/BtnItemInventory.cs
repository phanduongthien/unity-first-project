using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BtnItemInventory : ButtonAbstract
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
    }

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
        if (this.itemInventory.itemCount == 0)
        {   
            Destroy(this.gameObject);
        }

    }

  
}
