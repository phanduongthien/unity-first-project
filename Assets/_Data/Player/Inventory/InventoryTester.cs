using System.Collections;
using com.cyborgAssets.inspectorButtonPro;
using System.Collections.Generic;
using UnityEngine;

public class InventoryTester : SaiMonoBehaviour
{
    [ProButton]
    protected virtual void AddTestItems(ItemCode itemCode,int count)
    {
        if (!this.CanTest(itemCode, count)) return;
        InventoryCtrl items = this.GetBag(itemCode);
        for (int i = 0; i < count; i++)
        {
            ItemInventory wand = new();
            wand.itemProfile = InventoryManager.Instance.GetProfileByCode(itemCode);
            wand.itemName = wand.itemProfile.itemName;
            wand.itemCount = 1;
            items.AddItem(wand);
        }
        Debug.Log("AddTestItems: them " + count + " " + itemCode, gameObject);
    }
    [ProButton]
    protected virtual void RemoveTestItems(ItemCode itemCode, int count)
    {
        if (!this.CanTest(itemCode, count)) return;
        InventoryCtrl items = this.GetBag(itemCode);
        for (int i = 0; i < count; i++)
        {
            ItemInventory wand = new();
            wand.itemProfile = InventoryManager.Instance.GetProfileByCode(itemCode);
            wand.itemName = wand.itemProfile.itemName;
            wand.itemCount = 1;
            items.RemoveItem(wand);
        }
    }

    // Nhap thieu thi noi ro thieu gi, khong im lang nhu truoc
    protected virtual bool CanTest(ItemCode itemCode, int count)
    {
        string problem = "";
        if (!Application.isPlaying) problem = "phai bam Play truoc";
        else if (count <= 0) problem = "o count dang la " + count + ", nhap so lon hon 0";
        else if (InventoryManager.Instance.GetProfileByCode(itemCode) == null) problem = itemCode + " khong co ItemProfile, chon itemCode khac";
        if (problem == "") return true;
        Debug.LogWarning("InventoryTester: " + problem, gameObject);
        return false;
    }

    // Vang va Exp nam trong tui tien, bo nham vao tui do thi so Gold tren man hinh khong tang
    protected virtual InventoryCtrl GetBag(ItemCode itemCode)
    {
        bool isMoney = itemCode == ItemCode.Gold || itemCode == ItemCode.PlayerExp;
        return isMoney ? InventoryManager.Instance.Monies() : InventoryManager.Instance.Items();
    }

    [ProButton]
    protected virtual void AddTestGold(int count)
    {
        InventoryCtrl inventoryCtrl = InventoryManager.Instance.GetByName(InvCodeName.Currency);
        ItemInventory gold = new();
        gold.itemId = UnityEngine.Random.Range(0, 999999999);
        gold.itemProfile = InventoryManager.Instance.GetProfileByCode(ItemCode.Gold);
        gold.itemName = gold.itemProfile.itemName;
        gold.itemCount = count;
        inventoryCtrl.AddItem(gold);   
    }
    [ProButton]
    protected virtual void RemoveTestGold(int count)
    {
        InventoryCtrl inventoryCtrl = InventoryManager.Instance.GetByName(InvCodeName.Currency);
        ItemInventory gold = new();
        gold.itemId = UnityEngine.Random.Range(0, 999999999);
        gold.itemProfile = InventoryManager.Instance.GetProfileByCode(ItemCode.Gold);
        gold.itemName = gold.itemProfile.itemName;
        gold.itemCount = count;
        inventoryCtrl.RemoveItem(gold);
    }


}
