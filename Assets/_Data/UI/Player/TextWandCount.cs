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
        this.ShowNumber(item == null ? 0 : item.itemCount);
    }
}
