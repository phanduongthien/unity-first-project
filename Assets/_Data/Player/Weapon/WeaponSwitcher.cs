using System.Collections.Generic;
using UnityEngine;

// Doi vu khi bang phim so. Phim 1 = vu khi dau tien trong tui do, phim 2 = vu khi thu hai...
// Muon doi thu tu: mo tui (Tab), bam vu khi nay roi bam vu khi kia de doi cho.
// PlayerCtrl tu gan script nay vao Player, khoi keo tay.
public class WeaponSwitcher : SaiSingleton<WeaponSwitcher>
{
    [SerializeField] protected PlayerCtrl playerCtrl;
    protected AttackSword attackSword;
    protected readonly Dictionary<ItemCode, SwordSO> swordData = new Dictionary<ItemCode, SwordSO>();
    protected readonly Dictionary<ItemCode, SwordCtrl> swords = new Dictionary<ItemCode, SwordCtrl>();

    [SerializeField] protected ItemCode current = ItemCode.WeaponWand;
    public ItemCode Current => current;

    // null = dang cam gay
    public SwordCtrl CurrentSword => this.swords.TryGetValue(this.current, out SwordCtrl sword) ? sword : null;
    public bool IsHoldingSword => this.CurrentSword != null;

    public static bool IsWeapon(ItemCode code)
    {
        return code == ItemCode.WeaponWand || code == ItemCode.SwordNormal || code == ItemCode.SwordFire || code == ItemCode.SwordIce;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.playerCtrl == null) this.playerCtrl = GetComponentInParent<PlayerCtrl>();
        this.attackSword = GetComponent<AttackSword>();
        this.swordData.Clear();
        foreach (SwordSO data in Resources.LoadAll<SwordSO>("Swords")) this.swordData[data.itemCode] = data;
    }

    protected override void Start()
    {
        base.Start();
        this.AddToBag(ItemCode.WeaponWand); // gay co san tu dau game
    }

    // LateUpdate: chac chan InputHotkeys.Update da doc phim cua frame nay
    protected virtual void LateUpdate()
    {
        if (!InputHotkeys.HasInstance) return;
        int slot = InputHotkeys.Instance.WeaponSlot;
        if (slot < 0) return;
        List<ItemInventory> weapons = this.GetWeapons();
        if (slot < weapons.Count) this.Equip(weapons[slot].itemProfile.itemCode);
    }

    protected virtual InventoryCtrl GetBag()
    {
        return InventoryManager.HasInstance ? InventoryManager.Instance.Items() : null;
    }

    // Cac vu khi dang co, dung thu tu trong tui
    public virtual List<ItemInventory> GetWeapons()
    {
        List<ItemInventory> weapons = new List<ItemInventory>();
        InventoryCtrl bag = this.GetBag();
        if (bag == null) return weapons;
        foreach (ItemInventory item in bag.Items)
            if (item.itemProfile != null && IsWeapon(item.itemProfile.itemCode)) weapons.Add(item);
        return weapons;
    }

    // Vu khi nay bam phim so may. 0 = khong co trong tui
    public virtual int GetSlotNumber(ItemCode code)
    {
        List<ItemInventory> weapons = this.GetWeapons();
        for (int i = 0; i < weapons.Count; i++) if (weapons[i].itemProfile.itemCode == code) return i + 1;
        return 0;
    }

    public virtual bool HasWeapon(ItemCode code)
    {
        InventoryCtrl bag = this.GetBag();
        return bag != null && bag.FindItem(code) != null;
    }

    protected virtual bool AddToBag(ItemCode code)
    {
        InventoryCtrl bag = this.GetBag();
        if (bag == null) return false;
        if (bag.FindItem(code) != null) return true;
        ItemProfileSO profile = InventoryManager.Instance.GetProfileByCode(code);
        if (profile == null)
        {
            Debug.LogWarning("Thieu ItemProfile cua " + code + " trong Resources/ItemProfile", gameObject);
            return false;
        }
        bag.AddItem(new ItemInventory(profile, 1));
        return true;
    }

    // Shop hoi truoc khi tru tien
    public virtual bool CanAddSword(ItemCode code)
    {
        return this.swordData.ContainsKey(code) && this.GetBag() != null && InventoryManager.Instance.GetProfileByCode(code) != null;
    }

    // Shop goi khi mua kiem: bo vao tui roi cam len luon
    public virtual void AddSword(ItemCode code)
    {
        if (this.AddToBag(code)) this.Equip(code);
    }

    // Doi cho 2 vu khi trong tui -> doi luon phim so
    public virtual void Swap(ItemInventory a, ItemInventory b)
    {
        InventoryCtrl bag = this.GetBag();
        if (bag == null) return;
        int indexA = bag.Items.IndexOf(a);
        int indexB = bag.Items.IndexOf(b);
        if (indexA < 0 || indexB < 0) return;
        bag.Items[indexA] = b;
        bag.Items[indexB] = a;
    }

    public virtual bool Equip(ItemCode code)
    {
        // Dang cam luu dan ma bam phim so: cat luu dan, cam lai vu khi
        if (PlayerGrenade.HasInstance && !PlayerGrenade.Instance.PutAway()) return false;
        if (code == this.current) return true;
        if (this.playerCtrl.IsDead || !this.HasWeapon(code)) return false;
        if (this.attackSword != null && this.attackSword.IsAttacking) return false; // dang chem do thi chua doi

        WeaponAbstract weapon = this.GetWeaponObject(code);
        if (weapon == null) return false;
        if (this.attackSword != null) this.attackSword.CancelCharge();
        this.current = code;
        this.playerCtrl.Weapons.Equip(weapon);
        return true;
    }

    protected virtual WeaponAbstract GetWeaponObject(ItemCode code)
    {
        if (code == ItemCode.WeaponWand) return this.playerCtrl.Weapons.Wand;
        if (this.swords.TryGetValue(code, out SwordCtrl sword) && sword != null) return sword;
        if (!this.swordData.TryGetValue(code, out SwordSO data))
        {
            Debug.LogWarning("Khong co SwordSO nao cho " + code + " trong Resources/Swords", gameObject);
            return null;
        }
        sword = SwordCtrl.Create(data, this.playerCtrl.Weapons.transform, this.playerCtrl.GetComponent<Animator>());
        if (sword != null) this.swords[code] = sword;
        return sword;
    }
}
