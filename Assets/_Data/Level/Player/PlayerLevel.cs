using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLevel : LevelByItem
{
    [SerializeField] protected ItemInventory playerExp;
    protected override int GetCurrentExp()
    {
        if (this.GetPlayerExp() == null) return 0;
        return this.GetPlayerExp().itemCount;
    }
    protected override bool DeductExp(int exp)
    {
        return this.GetPlayerExp().Deduct(exp);
    }
    // Exp gio la TIEN de mua nang cap trong shop -> khong tu tru exp de len cap nua.
    // Cap cua player = 1 + so lan da nang cap bang Exp (mau, giap, suc manh).
    protected override void Leveling()
    {
        if (!PlayerUpgrades.HasInstance) return;
        this.currentLevel = 1 + PlayerUpgrades.Instance.ExpUpgradeCount;
    }

    protected virtual ItemInventory GetPlayerExp()
    {
        if (this.playerExp == null || this.playerExp.itemId == 0)
        this.playerExp = InventoryManager.Instance.Monies().FindItem(ItemCode.PlayerExp);
        return this.playerExp;
                
    }
}
