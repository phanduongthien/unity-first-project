using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TextGoldCount : TextAbstract
{

    protected virtual void FixedUpdate()
    {
        this.LoadGoldCount();
    }
    protected virtual void LoadGoldCount()
    {
        ItemInventory item =InventoryManager.Instance.Monies().FindItem(ItemCode.Gold);
        this.ShowNumber(item == null ? 0 : item.itemCount);
    }
}
