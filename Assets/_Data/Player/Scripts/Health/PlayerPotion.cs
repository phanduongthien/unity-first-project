using System.Collections.Generic;
using UnityEngine;

// Binh mau nho va lon: mua trong shop thi nam trong tui do, bam H de uong.
// Mot phim H cho ca 2 loai: mat nhieu mau thi uong binh lon, mat it thi uong binh nho cho khoi phi.
// Hoi bao nhieu mau va model cam tay nam trong file ItemProfile cua tung binh.
// Uong toi luc dua binh len mieng moi tru 1 binh va hoi mau, nen bi chet giua chung thi khong mat binh.
// PlayerCtrl tu gan script nay vao Player.
public class PlayerPotion : SaiSingleton<PlayerPotion>
{
    [SerializeField] protected PlayerCtrl playerCtrl;

    [Header("Clip Drinking: 2.4s dua tay len, 4.3s uong, 5.4s ha tay xuong")]
    [SerializeField] protected float clipLength = 8.87f;
    [SerializeField] protected float clipStart = 2.4f;
    [SerializeField] protected float clipHeal = 4.3f;
    [SerializeField] protected float clipEnd = 5.4f;
    [SerializeField] protected float speed = 1.6f;        // phat nhanh hon clip goc, tong cong gan 2 giay

    protected AttackSword attack;
    protected bool isDrinking = false;
    public bool IsDrinking => isDrinking;
    protected bool isHealed = false;
    protected float clipTime = 0f;
    protected ItemCode drinking = ItemCode.NoName; // dang uong binh nao
    protected Dictionary<ItemCode, GameObject> bottles = new Dictionary<ItemCode, GameObject>();

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.playerCtrl == null) this.playerCtrl = GetComponentInParent<PlayerCtrl>();
        this.attack = GetComponent<AttackSword>();
    }

    protected virtual void Update()
    {
        if (this.isDrinking) this.Drinking();
        else if (InputHotkeys.HasInstance && InputHotkeys.Instance.IsHealDown()) this.TryDrink();
    }

    // ================= Tui do =================

    protected virtual ItemProfileSO GetProfile(ItemCode code)
    {
        return InventoryManager.HasInstance ? InventoryManager.Instance.GetProfileByCode(code) : null;
    }

    public virtual bool CanAdd(ItemCode code)
    {
        return this.GetProfile(code) != null && InventoryManager.Instance.Items() != null;
    }

    // Shop goi khi mua
    public virtual void Add(ItemCode code, int count)
    {
        if (this.CanAdd(code)) InventoryManager.Instance.Items().AddItem(new ItemInventory(this.GetProfile(code), count));
    }

    public virtual int GetCount(ItemCode code)
    {
        if (!this.CanAdd(code)) return 0;
        ItemInventory item = InventoryManager.Instance.Items().FindItem(code);
        return item == null ? 0 : item.itemCount;
    }

    // Binh nho du bu phan mau da mat thi uong binh nho, khong du thi uong binh lon. Chi con 1 loai thi uong loai do
    protected virtual ItemCode ChoosePotion(int lostHP)
    {
        bool hasSmall = this.GetCount(ItemCode.HealthPotion) > 0;
        bool hasLarge = this.GetCount(ItemCode.HealthPotionLarge) > 0;
        if (!hasSmall && !hasLarge) return ItemCode.NoName;
        if (!hasLarge) return ItemCode.HealthPotion;
        if (!hasSmall) return ItemCode.HealthPotionLarge;
        return lostHP > this.GetProfile(ItemCode.HealthPotion).healAmount ? ItemCode.HealthPotionLarge : ItemCode.HealthPotion;
    }

    // ================= Uong =================

    protected virtual void TryDrink()
    {
        PlayerDameReceiver health = this.playerCtrl.DameReceiver;
        if (health == null || health.IdDead) return;
        if (InputManager.HasInstance && InputManager.Instance.IsUIOpen()) return;
        if (this.attack != null && (this.attack.IsAttacking || this.attack.IsCharging || this.attack.IsExtra)) return; // chem, nem xong da
        if (health.CurrentHP >= health.MaxMP)
        {
            Debug.Log("Mau dang day, khong can uong", gameObject);
            return;
        }
        this.drinking = this.ChoosePotion(health.MaxMP - health.CurrentHP);
        if (this.drinking == ItemCode.NoName)
        {
            Debug.Log("Het binh mau, mua them trong shop (P)", gameObject);
            return;
        }

        // Chua chay menu Tools/Kiem/1 thi khong co dong tac, hoi mau luon
        if (this.attack == null || !this.attack.PlayExtra("Drink", this.clipLength, this.clipStart, this.speed, false))
        {
            this.Heal();
            return;
        }
        this.isDrinking = true;
        this.isHealed = false;
        this.clipTime = this.clipStart;
        this.ShowBottle(true);
    }

    protected virtual void Drinking()
    {
        // Chet thi PlayerCtrl da chuyen sang dong tac chet, o day chi don dep
        if (this.playerCtrl.IsDead)
        {
            this.isDrinking = false;
            this.ShowBottle(false);
            return;
        }
        this.clipTime += Time.deltaTime * this.speed;
        if (!this.isHealed && this.clipTime >= this.clipHeal)
        {
            this.isHealed = true;
            this.Heal();
        }
        if (this.clipTime < this.clipEnd) return;
        this.isDrinking = false;
        this.ShowBottle(false);
        this.attack.StopExtra(false);
    }

    protected virtual void Heal()
    {
        if (!this.CanAdd(this.drinking)) return;
        ItemProfileSO profile = this.GetProfile(this.drinking);
        if (!InventoryManager.Instance.Items().RemoveItem(new ItemInventory(profile, 1))) return;
        this.playerCtrl.DameReceiver.Heal(profile.healAmount);
        Debug.Log("Uong " + profile.itemName + ": +" + profile.healAmount + ", con " + this.GetCount(this.drinking) + " binh", gameObject);
    }

    // ================= Binh mau trong tay trai =================

    protected virtual void ShowBottle(bool show)
    {
        if (!this.bottles.TryGetValue(this.drinking, out GameObject bottle))
        {
            if (!show) return;
            bottle = HandItem.Create(this.GetProfile(this.drinking), this.playerCtrl.GetComponent<Animator>(), false);
            this.bottles[this.drinking] = bottle; // tao 1 lan, lan sau bat/tat lai
        }
        if (bottle != null) bottle.SetActive(show);
    }
}
