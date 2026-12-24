using UnityEngine;

// Don danh cua quai: danh nha va danh player. Don nhay dap AOE nam o EnemyAttackJump.
public class EnemyAttack : SaiMonoBehaviour
{
    [SerializeField] protected int damage = 4;
    // Da nhan them phan boss mat mau. Nhay dap va skill cung lay dame tu day
    public int Damage => this.enemyCtrl == null ? this.damage : Mathf.RoundToInt(this.damage * this.enemyCtrl.RageDamage);
    [SerializeField] protected float attackDelay = 1.5f;   // bao nhieu giay danh 1 cai
    [SerializeField] protected float attackRange = 2f;     // dung cach tuong nha bao xa thi danh
    public float AttackRange => attackRange;

    [Header("Animation")]
    [SerializeField] protected EnemyCtrl enemyCtrl;
    [SerializeField] protected string animTrigger = "isAttack"; // Animator chua co Trigger nay thi bo qua
    [SerializeField] protected float hitTime = 0.5f;            // clip danh chay bao lau thi tay cham muc tieu

    protected float nextSwingTime = 0f;  // toi luc nay moi duoc vung tay tiep
    protected float hitAt = 0f;          // luc tay cham muc tieu
    protected float lastAttackTime = 0f;
    protected bool isSwinging = false;   // da vung tay, dang cho toi luc trung

    protected virtual void OnEnable()
    {
        this.nextSwingTime = 0f;
        this.isSwinging = false;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadEnemyCtrl();
    }

    protected virtual void LoadEnemyCtrl()
    {
        if (this.enemyCtrl != null) return;
        this.enemyCtrl = GetComponentInParent<EnemyCtrl>();
    }

    // Vua cham muc tieu la vung tay ngay, hitTime giay sau thi trung. Xong phai cho du attackDelay moi vung tiep.
    // Tra ve true dung luc don danh trung.
    protected virtual bool AttackTiming()
    {
        // Vua dung danh mot luc (player chay ra, bi choang...) -> cu vung do dang bi hut.
        // nextSwingTime van giu, nen player chay ra chay vao khong lam quai danh nhanh hon attackDelay
        if (Time.time - this.lastAttackTime > 0.3f) this.isSwinging = false;
        this.lastAttackTime = Time.time;

        if (!this.isSwinging)
        {
            if (Time.time < this.nextSwingTime) return false;
            float speed = this.enemyCtrl != null ? this.enemyCtrl.AttackSpeed : 1f;
            this.isSwinging = true;
            this.hitAt = Time.time + this.hitTime / speed;
            this.nextSwingTime = Time.time + this.attackDelay / speed;
            if (this.enemyCtrl != null) this.enemyCtrl.PlayTrigger(this.animTrigger);
        }
        if (Time.time < this.hitAt) return false;
        this.isSwinging = false;
        return true;
    }

    // EnemyMoving goi moi FixedUpdate khi quai dang dung sat nha
    public virtual void AttackHouse(HouseCtrl house)
    {
        if (house == null || house.IsDestroyed) return;
        if (!this.AttackTiming()) return;
        house.Receiver.TakeEnemyHit(this.Damage);
    }

    // EnemyMoving goi moi FixedUpdate khi quai dang dung sat player
    public virtual void AttackPlayer(PlayerDameReceiver player)
    {
        if (player == null || player.IdDead) return;
        if (!this.AttackTiming()) return;
        player.TakeEnemyHit(this.Damage);
    }

    // WaveManager se dung de tang dame theo level
    public virtual void SetDamage(int newDamage)
    {
        this.damage = Mathf.Max(0, newDamage);
    }
}
