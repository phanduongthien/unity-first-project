using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : SaiSingleton<InventoryUI>
{
    protected bool isShow = true;
    public bool IsShow => isShow;
    [SerializeField] protected Transform showHide;
    
    [SerializeField] protected BtnItemInventory defaultItemInventoryUI;
    [SerializeField] protected List<BtnItemInventory> btnItems=new();

    [Header("Bo cuc")]
    [SerializeField] protected Vector2 panelOffset = new Vector2(0f, -70f); // ha tui do xuong duoi thanh mau boss
    [SerializeField] protected Vector2 cellSize = new Vector2(130f, 150f);  // o vua du cho anh va ten
    [SerializeField] protected float closeButtonSize = 60f;

    // Vu khi da bam lan 1, dang cho bam vu khi thu 2 de doi cho
    protected ItemInventory selectedWeapon;
    public ItemInventory SelectedWeapon => selectedWeapon;

    // O dang keo va cai bong cua no chay theo chuot
    protected BtnItemInventory draggedButton;
    protected RectTransform dragGhost;

    protected virtual void FixedUpdate()
    {
        this.ItemUpdating();
    }
    protected override void Start()
    {
        base.Start();
        this.ApplyLayout();
        this.UnblockMouse();
        this.Hide(); // vao game thi tui do dong, bam Tab moi mo
        this.HideDefaultItemInventory();
    }
    protected virtual void ApplyLayout()
    {
        if (this.showHide == null) return;
        if (this.showHide is RectTransform panel) panel.anchoredPosition = this.panelOffset;

        GridLayoutGroup grid = this.showHide.GetComponentInChildren<GridLayoutGroup>(true);
        if (grid != null) grid.cellSize = this.cellSize;

        ButtonCloseInventory close = this.showHide.GetComponentInChildren<ButtonCloseInventory>(true);
        if (close != null) ((RectTransform)close.transform).sizeDelta = Vector2.one * this.closeButtonSize;
    }
    // Tam ngam ve de len giua tui do nen no nhan chuot truoc cac o o do
    protected virtual void UnblockMouse()
    {
        Transform crossHair = transform.parent != null ? transform.parent.Find("CrossHair") : null;
        if (crossHair == null) return;
        foreach (Graphic graphic in crossHair.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
    }
    protected virtual void LateUpdate()
    {
        this.HotKeyToogleInventory();
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadBtnItemInventory();
        this.LoadShowHIde();
    }
    protected virtual void LoadShowHIde()
    {
        if (showHide != null) return;
        this.showHide = transform.Find("ShowHide");
    }
    protected virtual void LoadBtnItemInventory()
    {
        if (defaultItemInventoryUI != null) return;
        // true = tim ca object con dang bi tat (inactive)
        this.defaultItemInventoryUI = GetComponentInChildren<BtnItemInventory>(true);
        if (this.defaultItemInventoryUI == null)
            Debug.LogWarning(transform.name + ": khong tim thay BtnItemInventory trong con. Hay gan script BtnItemInventory vao object BtnItemInventory!", gameObject);
    }
    public virtual void Show()
    {
        this.isShow = true;
        this.showHide.gameObject.SetActive(this.isShow);
    }
    public virtual void Hide()
    {
        this.isShow = false;
        this.selectedWeapon = null;
        this.EndDrag();
        this.showHide.gameObject.SetActive(this.isShow);
    }
    public virtual void Toggle()
    {
        if (this.isShow) this.Hide();
        else this.Show();
    }
    public virtual void HideDefaultItemInventory()
    {
        if (this.defaultItemInventoryUI == null) return;
        this.defaultItemInventoryUI.gameObject.SetActive(false);
    }
    public virtual void ItemUpdating()
    {
        if(this.isShow==false) return;
        if (this.defaultItemInventoryUI == null) return;
        InventoryCtrl itemInvCtrl = InventoryManager.Instance.Items();
        foreach (ItemInventory itemInventory in itemInvCtrl.Items)
        {
            BtnItemInventory newBtnItem = this.GetExistItem(itemInventory);
            if (newBtnItem == null)
            {
                 newBtnItem = Instantiate(this.defaultItemInventoryUI);
                newBtnItem.transform.SetParent(this.defaultItemInventoryUI.transform.parent, false);
                newBtnItem.SetItem(itemInventory);
                newBtnItem.gameObject.SetActive(true);
                newBtnItem.name=itemInventory.itemName+"-"+itemInventory.itemId;
                this.btnItems.Add(newBtnItem);
            }
           
        }
        this.SortButtons(itemInvCtrl);
    }

    // Nut xep dung thu tu trong tui (nut mau bi an nam o vi tri 0)
    protected virtual void SortButtons(InventoryCtrl itemInvCtrl)
    {
        for (int i = 0; i < itemInvCtrl.Items.Count; i++)
        {
            BtnItemInventory btn = this.GetExistItem(itemInvCtrl.Items[i]);
            if (btn != null && btn.transform.GetSiblingIndex() != i + 1) btn.transform.SetSiblingIndex(i + 1);
        }
    }

    // Bam vu khi nay roi bam vu khi kia -> doi cho cho nhau, phim so doi theo
    public virtual void ClickWeapon(ItemInventory weapon)
    {
        if (this.selectedWeapon == null)
        {
            this.selectedWeapon = weapon;
            return;
        }
        this.SwapItems(this.selectedWeapon, weapon);
        this.selectedWeapon = null; // bam lai chinh no = bo chon
    }

    public virtual void SwapItems(ItemInventory a, ItemInventory b)
    {
        if (a == null || b == null || a == b) return;
        InventoryCtrl bag = InventoryManager.Instance.Items();
        bag.Swap(a, b);
        this.SortButtons(bag); // xep lai nut ngay, khong doi toi FixedUpdate
    }

    // ---------- Keo tha: BtnItemInventory goi ----------

    public virtual void BeginDrag(BtnItemInventory button, Vector2 screenPosition)
    {
        this.EndDrag();
        this.selectedWeapon = null;
        this.draggedButton = button;
        this.draggedButton.SetFaded(true);

        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
        this.dragGhost = UISwordCharge.NewRect("ODangKeo", canvas.transform, this.cellSize * 0.9f);
        this.dragGhost.SetAsLastSibling(); // nam tren moi thu
        button.DrawGhost(this.dragGhost);
        this.Drag(screenPosition);
    }

    public virtual void Drag(Vector2 screenPosition)
    {
        if (this.dragGhost != null) this.dragGhost.position = screenPosition; // canvas Overlay: vi tri = pixel man hinh
    }

    // Tha len o khac thi doi cho 2 o
    public virtual void DropOn(BtnItemInventory target)
    {
        if (this.draggedButton == null || target == this.draggedButton) return;
        this.SwapItems(this.draggedButton.ItemInventory, target.ItemInventory);
    }

    public virtual void EndDrag()
    {
        if (this.draggedButton != null) this.draggedButton.SetFaded(false);
        this.draggedButton = null;
        if (this.dragGhost != null) Destroy(this.dragGhost.gameObject);
        this.dragGhost = null;
    }
    protected virtual BtnItemInventory GetExistItem(ItemInventory item)
    {
        foreach(BtnItemInventory btnItemInventory in this.btnItems)
        {
            if(btnItemInventory.ItemInventory.itemId==item.itemId)return btnItemInventory;
        }
        return null;
    }
    protected virtual void HotKeyToogleInventory()
    {
        if (InputHotkeys.Instance.IsToogleInventoryUI) this.Toggle();
    }
}
