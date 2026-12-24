using System.Collections.Generic;
using UnityEngine;

// Giu cac chi so nang cap. ShopManager goi cac ham Upgrade... khi mua.
// Script khac chi DOC he so (WandDamageMul, GunDamageMul, ArmorReduce...) de tinh dame / mau.
public class PlayerUpgrades : SaiSingleton<PlayerUpgrades>
{
    [Header("Choang (heavy attack) - Vang")]
    [SerializeField] protected int stunLevel = 1;
    [SerializeField] protected int maxStunLevel = 5;
    [SerializeField] protected float baseStunTime = 1f;      // level 1: choang 1 giay
    [SerializeField] protected float stunTimePerLevel = 0.5f; // moi level nang cap +0.5 giay

    [Header("Dame gay phep - Vang")]
    [SerializeField] protected int wandDamageLevel = 0;
    [SerializeField] protected float wandDamagePerLevel = 0.15f; // +15% moi lan mua

    [Header("Dame sung may thap - Vang")]
    [SerializeField] protected int gunDamageLevel = 0;
    [SerializeField] protected float gunDamagePerLevel = 0.2f;   // +20% moi lan mua

    [Header("Suc manh player - Exp")]
    [SerializeField] protected int powerLevel = 0;
    [SerializeField] protected float powerPerLevel = 0.1f;       // +10% moi dame cua player

    [Header("Mau player - Exp")]
    [SerializeField] protected int playerHpLevel = 0;
    [SerializeField] protected int hpPerLevel = 20;              // +20 mau toi da moi lan mua

    [Header("Giap - Exp")]
    [SerializeField] protected int armorLevel = 0;
    [SerializeField] protected float armorPerLevel = 0.05f;      // giam 5% dame moi lan mua
    [SerializeField] protected float maxArmor = 0.6f;            // giam toi da 60%

    [Header("Kiem - Vang")]
    [SerializeField] protected float swordDamagePerLevel = 0.2f; // +20% dame moi lan mua, tinh rieng tung cay
    [SerializeField] protected int swordSpeedLevel = 0;
    [SerializeField] protected float swordSpeedPerLevel = 0.1f;  // +10% toc do chem, chung cho ca 3 cay
    protected Dictionary<ItemCode, int> swordDamageLevels = new Dictionary<ItemCode, int>();

    public int StunLevel => stunLevel;
    public int MaxStunLevel => maxStunLevel;
    public float StunDuration => this.baseStunTime + this.stunTimePerLevel * (this.stunLevel - 1);

    public int HpPerLevel => hpPerLevel;
    public float WandDamageMul => 1f + this.wandDamagePerLevel * this.wandDamageLevel;
    public float PowerMul => 1f + this.powerPerLevel * this.powerLevel;
    public float PlayerDamageMul => this.WandDamageMul * this.PowerMul;   // dan cua player: gay x suc manh
    public float GunDamageMul => 1f + this.gunDamagePerLevel * this.gunDamageLevel;
    public float ArmorReduce => Mathf.Min(this.maxArmor, this.armorPerLevel * this.armorLevel);

    public float SwordSpeedMul => 1f + this.swordSpeedPerLevel * this.swordSpeedLevel;
    // extra: tinh them bao nhieu cap nua, ban nang cap dung de hien chi so sau khi nang
    public virtual float GetSwordDamageMul(ItemCode sword, int extra = 0)
    {
        this.swordDamageLevels.TryGetValue(sword, out int level); // chua nang lan nao thi level = 0
        return 1f + this.swordDamagePerLevel * (level + extra);
    }

    public virtual float GetStunDuration(int extra)
    {
        return this.StunDuration + this.stunTimePerLevel * extra;
    }

    // Chi so tinh theo phan tram: 1 = 100%
    public virtual float GetPercent(ShopItemCode code, int extra)
    {
        switch (code)
        {
            case ShopItemCode.WandDamage: return this.WandDamageMul + this.wandDamagePerLevel * extra;
            case ShopItemCode.GunDamage: return this.GunDamageMul + this.gunDamagePerLevel * extra;
            case ShopItemCode.Power: return this.PowerMul + this.powerPerLevel * extra;
            case ShopItemCode.SwordSpeed: return this.SwordSpeedMul + this.swordSpeedPerLevel * extra;
            case ShopItemCode.Armor: return Mathf.Min(this.maxArmor, this.armorPerLevel * (this.armorLevel + extra));
        }
        return 0f;
    }

    // So lan da nang bang Exp -> PlayerLevel hien thanh "cap" cua player
    public int ExpUpgradeCount => this.playerHpLevel + this.armorLevel + this.powerLevel;

    // Scene chua co PlayerUpgrades thi tu tao
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    protected static void AutoCreate()
    {
        if (FindAnyObjectByType<PlayerUpgrades>() != null) return;
        new GameObject("PlayerUpgrades").AddComponent<PlayerUpgrades>();
    }

    // Tra ve true neu nang cap duoc (chua toi max)
    public virtual bool UpgradeStun()
    {
        if (this.stunLevel >= this.maxStunLevel) return false;
        this.stunLevel++;
        Debug.Log("Nang cap choang len level " + this.stunLevel + ": " + this.StunDuration + " giay", gameObject);
        return true;
    }

    // So lan mua toi da cua cac mon duoi day nam trong file ShopItemSO (maxLevel)
    public virtual void UpgradeWandDamage() { this.wandDamageLevel++; }
    public virtual void UpgradeGunDamage() { this.gunDamageLevel++; }
    public virtual void UpgradePower() { this.powerLevel++; }
    public virtual void UpgradePlayerHP() { this.playerHpLevel++; }
    public virtual void UpgradeArmor() { this.armorLevel++; }
    public virtual void UpgradeSwordSpeed() { this.swordSpeedLevel++; }
    public virtual void UpgradeSwordDamage(ItemCode sword)
    {
        this.swordDamageLevels.TryGetValue(sword, out int level);
        this.swordDamageLevels[sword] = level + 1;
    }
}
