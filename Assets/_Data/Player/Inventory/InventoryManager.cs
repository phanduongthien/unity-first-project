using System.Collections;
using com.cyborgAssets.inspectorButtonPro;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : SaiSingleton<InventoryManager>
{
    [SerializeField] protected List<InventoryCtrl> inventoriesCtrls = new List<InventoryCtrl>();
    [SerializeField] protected List<ItemProfileSO> itemProfiles = new List<ItemProfileSO>();
    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadInventories();
        this.LoadItemProfiles();
    }
    protected virtual void LoadItemProfiles()
    {
        // Luôn load lại để có thêm .asset mới (vd: WandEnergy) mà không phải bấm Reset
        // Resources.LoadAll chi tim trong cac thu muc ten "Resources"
        ItemProfileSO[] itemProfiles = Resources.LoadAll<ItemProfileSO>("");
        this.itemProfiles = new List<ItemProfileSO>(itemProfiles);
        if (this.itemProfiles.Count == 0)
            Debug.LogWarning(transform.name + ": khong tim thay ItemProfileSO nao. Hay dua Gold/Wand vao thu muc Resources!", gameObject);
    }
    protected virtual void LoadInventories()
    {
        if (this.inventoriesCtrls.Count > 0) return;
        foreach (Transform child in transform)
        {
            InventoryCtrl inventoryCtrl = child.GetComponent<InventoryCtrl>();
            if (inventoryCtrl == null) continue; // object con nào không có script thì bỏ qua
            this.inventoriesCtrls.Add(inventoryCtrl);
        }
        Debug.Log(transform.name + ": LoadInventories", gameObject);
    }
    public virtual InventoryCtrl GetByName(InvCodeName name)
    {
        foreach (InventoryCtrl inventoryCtrl in inventoriesCtrls)
        {
            if(inventoryCtrl.GetName()==name)return inventoryCtrl;
        }    
        return null;
    }
    public virtual ItemProfileSO GetProfileByCode(ItemCode name)
    {
        foreach(ItemProfileSO inventoryCtrl in this.itemProfiles)
        {
            if(inventoryCtrl.itemCode==name)return inventoryCtrl;
        }
        return null;
    }
    public virtual InventoryCtrl Monies()
    {
        return GetByName(InvCodeName.Currency);
    }

    public virtual InventoryCtrl Items()
    {
        return GetByName(InvCodeName.Items);
    }
}
