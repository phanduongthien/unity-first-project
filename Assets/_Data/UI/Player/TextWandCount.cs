using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TextWandCount : TextAbstract
{

    protected virtual void FixedUpdate()
    {
        this.LoadWandCount();
    }
    protected virtual void LoadWandCount()
    {
        ItemInventory item = InventoryManager.Instance.Items().FindItem(ItemCode.Wand);
        string wandCount;
        if (item == null) wandCount = "0";
        else wandCount = item.itemCount.ToString();
        this.textPro.text = wandCount;
    }
}
