using UnityEngine;

// Doi 1 mon nang cap thanh chu cho nguoi choi doc: ten chi so, gia tri bay gio va gia tri sau khi nang.
public static class UpgradeStat
{
    public static string GetName(ShopItemCode code)
    {
        switch (code)
        {
            case ShopItemCode.SwordNormalDamage:
            case ShopItemCode.SwordFireDamage:
            case ShopItemCode.SwordIceDamage: return "Dame moi nhat chem";
            case ShopItemCode.SwordSpeed: return "Toc do chem";
            case ShopItemCode.WandDamage: return "Dame gay phep";
            case ShopItemCode.Stun: return "Thoi gian choang";
            case ShopItemCode.GunDamage: return "Dame moi vien dan";
            case ShopItemCode.HouseMaxHP: return "Mau toi da cua nha";
            case ShopItemCode.PlayerMaxHP: return "Mau toi da";
            case ShopItemCode.Armor: return "Giam dame quai danh";
            case ShopItemCode.Power: return "Moi dame cua player";
        }
        return "Chi so";
    }

    // extra = 0: chi so bay gio. extra = 1: neu nang them 1 cap
    public static string GetValue(ShopItemCode code, SwordSO sword, int extra)
    {
        switch (code)
        {
            case ShopItemCode.PlayerMaxHP:
                if (!PlayerCtrl.HasInstance || PlayerCtrl.Instance.DameReceiver == null || !PlayerUpgrades.HasInstance) return "?";
                return (PlayerCtrl.Instance.DameReceiver.MaxMP + PlayerUpgrades.Instance.HpPerLevel * extra).ToString();
            case ShopItemCode.HouseMaxHP:
                if (!HouseCtrl.HasInstance || HouseCtrl.Instance.Receiver == null || !ShopManager.HasInstance) return "?";
                return (HouseCtrl.Instance.Receiver.MaxMP + ShopManager.Instance.HouseHpPerLevel * extra).ToString();
        }

        if (!PlayerUpgrades.HasInstance) return "?";
        PlayerUpgrades upgrades = PlayerUpgrades.Instance;
        switch (code)
        {
            case ShopItemCode.SwordNormalDamage:
            case ShopItemCode.SwordFireDamage:
            case ShopItemCode.SwordIceDamage:
                if (sword == null) return "?";
                return (sword.damage * upgrades.GetSwordDamageMul(sword.itemCode, extra)).ToString("0.#");
            case ShopItemCode.Stun: return upgrades.GetStunDuration(extra).ToString("0.#") + " giay";
        }
        return Mathf.RoundToInt(upgrades.GetPercent(code, extra) * 100f) + "%";
    }
}
