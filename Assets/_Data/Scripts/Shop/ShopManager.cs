using System;
using System.Collections.Generic;
using UnityEngine;

// Bo nao cua shop: doc danh sach mon (ShopItemSO trong Resources/ShopItems),
// nho moi mon da mua may lan, tinh gia, tru dung loai tien (Vang hoac Exp) roi ap hieu ung.
// Phai dung trong dung cua hang moi mua duoc: Shop ban do, Gara ban nang cap (xem ShopZone, ShopItemSO.SoldAt).
// Scene chua co ShopManager thi tu tao (giong PlayerUpgrades).
public class ShopManager : SaiSingleton<ShopManager>
{
    [SerializeField] protected List<ShopItemSO> items = new List<ShopItemSO>();
    public List<ShopItemSO> Items => items;

    [Header("Mo shop")]
    [SerializeField] protected bool canBuyDuringWave = true; // dang danh van vao cua hang mua duoc

    [Header("Gia tri moi lan mua")]
    [SerializeField] protected int houseHpPerLevel = 100;
    public int HouseHpPerLevel => houseHpPerLevel;
    [SerializeField] protected int houseRepairAmount = 200;

    // Mon nao da mua may lan. Dictionary khong hien trong Inspector nen co them ham GetLevel de xem
    protected Dictionary<ShopItemCode, int> levels = new Dictionary<ShopItemCode, int>();

    public event Action<ShopItemSO> OnBought;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    protected static void AutoCreate()
    {
        if (FindAnyObjectByType<ShopManager>() != null) return;
        new GameObject("ShopManager").AddComponent<ShopManager>();
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadItems();
    }

    protected virtual void LoadItems()
    {
        // Luon load lai de them file .asset moi la co ngay
        ShopItemSO[] found = Resources.LoadAll<ShopItemSO>("ShopItems");
        this.items = new List<ShopItemSO>(found);
        this.items.Sort((a, b) => a.order.CompareTo(b.order));
        if (this.items.Count == 0)
            Debug.LogWarning(transform.name + ": khong tim thay ShopItemSO nao trong Resources/ShopItems", gameObject);
    }

    // Hoi sinh ngay: luc chet khong vao shop duoc, nen mua thang bang 1 phim
    protected virtual void Update()
    {
        if (!PlayerCtrl.HasInstance || !PlayerCtrl.Instance.IsDead) return;
        if (!InputHotkeys.HasInstance || !InputHotkeys.Instance.IsReviveDown()) return;
        ShopItemSO revive = this.FindItem(ShopItemCode.InstantRevive);
        if (revive != null) this.Buy(revive, out _);
    }

    public virtual ShopItemSO FindItem(ShopItemCode code)
    {
        return this.items.Find(item => item.code == code);
    }

    // Hoi sinh khong bay trong cua hang nao, chi mua bang phim luc chet
    public virtual bool IsSoldAt(ShopItemSO item, ShopType shopType)
    {
        return item.code != ShopItemCode.InstantRevive && item.SoldAt == shopType;
    }

    protected virtual bool IsInRightShop(ShopItemSO item)
    {
        if (item.code == ShopItemCode.InstantRevive) return true;
        return ShopZone.Current != null && this.IsSoldAt(item, ShopZone.Current.Type);
    }

    public virtual int GetLevel(ShopItemCode code)
    {
        return this.levels.TryGetValue(code, out int lv) ? lv : 0;
    }

    public virtual int GetPrice(ShopItemSO item)
    {
        return item.GetPrice(this.GetLevel(item.code));
    }

    public virtual bool IsMaxed(ShopItemSO item)
    {
        return !item.IsConsumable && this.GetLevel(item.code) >= item.maxLevel;
    }

    // Tui chua loai tien nay: Vang va Exp nam trong Monies, Wand nhat duoc nam trong Items
    protected virtual InventoryCtrl GetWalletInventory(ItemCode currency)
    {
        if (!InventoryManager.HasInstance) return null;
        InventoryCtrl monies = InventoryManager.Instance.Monies();
        if (monies != null && monies.FindItem(currency) != null) return monies;
        InventoryCtrl items = InventoryManager.Instance.Items();
        if (items != null && items.FindItem(currency) != null) return items;
        return null;
    }

    protected virtual ItemInventory GetWallet(ItemCode currency)
    {
        InventoryCtrl inventory = this.GetWalletInventory(currency);
        return inventory == null ? null : inventory.FindItem(currency);
    }

    public virtual int GetMoney(ItemCode currency)
    {
        ItemInventory wallet = this.GetWallet(currency);
        return wallet == null ? 0 : wallet.itemCount;
    }

    public virtual bool IsShopTime()
    {
        if (!GameManager.HasInstance) return true;
        if (GameManager.Instance.IsGameOver) return false;
        return GameManager.Instance.State == GameState.Shop || this.canBuyDuringWave;
    }

    // reason: ly do khong mua duoc, de UI hien len
    public virtual bool CanBuy(ShopItemSO item, out string reason)
    {
        reason = "";
        if (item == null) { reason = "Mon hang loi"; return false; }
        if (!this.IsShopTime()) { reason = "Chi mua duoc giua cac dot quai"; return false; }
        if (!this.IsInRightShop(item)) { reason = "Phai vao " + item.SoldAt + " moi mua duoc"; return false; }
        if (this.IsMaxed(item)) { reason = item.maxLevel == 1 ? "Da mua roi" : "Da nang toi da"; return false; }
        if (!this.CanApply(item.code, out reason)) return false;
        int price = this.GetPrice(item);
        if (this.GetMoney(item.currency) < price) { reason = "Khong du " + item.CurrencyName(); return false; }
        return true;
    }

    public virtual bool Buy(ShopItemSO item, out string message)
    {
        if (!this.CanBuy(item, out message)) return false;

        int price = this.GetPrice(item);
        InventoryCtrl inventory = this.GetWalletInventory(item.currency);
        ItemInventory wallet = this.GetWallet(item.currency);
        // RemoveItem (khong dung Deduct) de het sach thi xoa luon khoi tui -> UI Inventory khong bi ket o so 0
        if (inventory == null || wallet == null || !inventory.RemoveItem(new ItemInventory(wallet.itemProfile, price)))
        {
            message = "Khong du " + item.CurrencyName();
            return false;
        }

        this.levels[item.code] = this.GetLevel(item.code) + 1;
        this.Apply(item.code);
        message = (item.SoldAt == ShopType.Gara ? "Da nang cap " : "Da mua ") + item.displayName + " (-" + price + " " + item.CurrencyName() + ")";
        Debug.Log("Shop: " + message, gameObject);
        this.OnBought?.Invoke(item);
        return true;
    }

    // Kiem tra truoc khi tru tien: mua xong co tac dung khong?
    protected virtual bool CanApply(ShopItemCode code, out string reason)
    {
        reason = "";
        switch (code)
        {
            case ShopItemCode.HouseMaxHP:
            case ShopItemCode.HouseRepair:
                if (!HouseCtrl.HasInstance || HouseCtrl.Instance.IsDestroyed) { reason = "Khong tim thay nha"; return false; }
                if (code == ShopItemCode.HouseRepair && this.IsFull(HouseCtrl.Instance.Receiver)) { reason = "Nha dang day mau"; return false; }
                return true;

            case ShopItemCode.HealthPack: // cat vao tui nen day mau hay dang chet van mua duoc
            case ShopItemCode.HealthPackLarge:
                if (!PlayerPotion.HasInstance || !PlayerPotion.Instance.CanAdd(this.GetPotionOf(code))) { reason = "Thieu ItemProfile " + this.GetPotionOf(code); return false; }
                return true;

            case ShopItemCode.Grenade:
            case ShopItemCode.StunGrenade:
                if (!PlayerGrenade.HasInstance || !PlayerGrenade.Instance.CanAdd(this.GetGrenadeOf(code))) { reason = "Thieu file cua " + this.GetGrenadeOf(code); return false; }
                return true;

            case ShopItemCode.GrenadeAim:
                if (!PlayerGrenade.HasInstance) { reason = "Thieu PlayerGrenade"; return false; }
                return true;

            case ShopItemCode.PlayerMaxHP:
                if (!PlayerCtrl.HasInstance || PlayerCtrl.Instance.DameReceiver == null) { reason = "Khong tim thay player"; return false; }
                if (PlayerCtrl.Instance.IsDead) { reason = "Dang chet, mua Hoi sinh truoc"; return false; }
                return true;

            case ShopItemCode.InstantRevive:
                if (!PlayerCtrl.HasInstance || !PlayerCtrl.Instance.IsDead) { reason = "Chi mua khi dang chet"; return false; }
                return true;

            case ShopItemCode.Stun:
                if (!PlayerUpgrades.HasInstance) { reason = "Thieu PlayerUpgrades"; return false; }
                if (PlayerUpgrades.Instance.StunLevel >= PlayerUpgrades.Instance.MaxStunLevel) { reason = "Da nang toi da"; return false; }
                return true;

            case ShopItemCode.WandDamage:
            case ShopItemCode.GunDamage:
            case ShopItemCode.Armor:
            case ShopItemCode.Power:
                if (!PlayerUpgrades.HasInstance) { reason = "Thieu PlayerUpgrades"; return false; }
                return true;

            case ShopItemCode.SwordNormal:
            case ShopItemCode.SwordFire:
            case ShopItemCode.SwordIce:
                if (!WeaponSwitcher.HasInstance || !WeaponSwitcher.Instance.CanAddSword(this.GetSwordOf(code))) { reason = "Thieu file cua kiem nay"; return false; }
                return true;

            case ShopItemCode.SwordNormalDamage:
            case ShopItemCode.SwordFireDamage:
            case ShopItemCode.SwordIceDamage:
                if (!PlayerUpgrades.HasInstance) { reason = "Thieu PlayerUpgrades"; return false; }
                if (!this.HasSword(this.GetSwordOf(code))) { reason = "Phai mua kiem nay truoc"; return false; }
                return true;

            case ShopItemCode.SwordSpeed:
                if (!PlayerUpgrades.HasInstance) { reason = "Thieu PlayerUpgrades"; return false; }
                if (!this.HasSword(ItemCode.SwordNormal) && !this.HasSword(ItemCode.SwordFire) && !this.HasSword(ItemCode.SwordIce)) { reason = "Phai mua kiem truoc"; return false; }
                return true;
        }
        reason = "Mon nay chua lam";
        return false;
    }

    // Mon shop nay noi ve cay kiem nao
    protected virtual ItemCode GetSwordOf(ShopItemCode code)
    {
        switch (code)
        {
            case ShopItemCode.SwordNormal:
            case ShopItemCode.SwordNormalDamage: return ItemCode.SwordNormal;
            case ShopItemCode.SwordFire:
            case ShopItemCode.SwordFireDamage: return ItemCode.SwordFire;
            case ShopItemCode.SwordIce:
            case ShopItemCode.SwordIceDamage: return ItemCode.SwordIce;
        }
        return ItemCode.NoName;
    }

    protected virtual ItemCode GetPotionOf(ShopItemCode code)
    {
        return code == ShopItemCode.HealthPackLarge ? ItemCode.HealthPotionLarge : ItemCode.HealthPotion;
    }

    protected virtual ItemCode GetGrenadeOf(ShopItemCode code)
    {
        return code == ShopItemCode.StunGrenade ? ItemCode.StunGrenade : ItemCode.Grenade;
    }

    protected virtual bool HasSword(ItemCode sword)
    {
        return WeaponSwitcher.HasInstance && WeaponSwitcher.Instance.HasWeapon(sword);
    }

    protected virtual bool IsFull(DameReceiver receiver)
    {
        return receiver == null || receiver.CurrentHP >= receiver.MaxMP;
    }

    // Mua xong: doi chi so that
    protected virtual void Apply(ShopItemCode code)
    {
        switch (code)
        {
            case ShopItemCode.HouseMaxHP:
                HouseDameReceiver house = HouseCtrl.Instance.Receiver;
                house.SetMaxHP(house.MaxMP + this.houseHpPerLevel, false); // false: khong hoi day
                house.Heal(this.houseHpPerLevel);                          // chi hoi phan vua them
                break;

            case ShopItemCode.HouseRepair:
                HouseCtrl.Instance.Receiver.Heal(this.houseRepairAmount);
                break;

            case ShopItemCode.HealthPack:
            case ShopItemCode.HealthPackLarge:
                PlayerPotion.Instance.Add(this.GetPotionOf(code), 1);
                break;

            case ShopItemCode.Grenade:
            case ShopItemCode.StunGrenade:
                PlayerGrenade.Instance.Add(this.GetGrenadeOf(code), 1);
                break;

            case ShopItemCode.GrenadeAim: break; // PlayerGrenade tu hoi GetLevel, khong can lam gi them

            case ShopItemCode.PlayerMaxHP:
                PlayerDameReceiver player = PlayerCtrl.Instance.DameReceiver;
                int bonus = PlayerUpgrades.HasInstance ? PlayerUpgrades.Instance.HpPerLevel : 20;
                player.SetMaxHP(player.MaxMP + bonus, false);
                player.Heal(bonus);
                if (PlayerUpgrades.HasInstance) PlayerUpgrades.Instance.UpgradePlayerHP();
                break;

            case ShopItemCode.InstantRevive:
                PlayerCtrl.Instance.DameReceiver.Respawn();
                break;

            case ShopItemCode.Stun: PlayerUpgrades.Instance.UpgradeStun(); break;
            case ShopItemCode.WandDamage: PlayerUpgrades.Instance.UpgradeWandDamage(); break;
            case ShopItemCode.GunDamage: PlayerUpgrades.Instance.UpgradeGunDamage(); break;
            case ShopItemCode.Armor: PlayerUpgrades.Instance.UpgradeArmor(); break;
            case ShopItemCode.Power: PlayerUpgrades.Instance.UpgradePower(); break;

            case ShopItemCode.SwordNormal:
            case ShopItemCode.SwordFire:
            case ShopItemCode.SwordIce: WeaponSwitcher.Instance.AddSword(this.GetSwordOf(code)); break;
            case ShopItemCode.SwordNormalDamage:
            case ShopItemCode.SwordFireDamage:
            case ShopItemCode.SwordIceDamage: PlayerUpgrades.Instance.UpgradeSwordDamage(this.GetSwordOf(code)); break;
            case ShopItemCode.SwordSpeed: PlayerUpgrades.Instance.UpgradeSwordSpeed(); break;
        }
    }
}
