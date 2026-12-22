using UnityEngine;

// Don danh cua quai: danh nha va danh player. Don nhay dap AOE nam o EnemyAttackJump.
public class EnemyAttack : SaiMonoBehaviour
{
    [SerializeField] protected int damage = 4;
    public int Damage => damage;
    [SerializeField] protected float attackDelay = 1.5f;   // bao nhieu giay danh 1 cai
    [SerializeField] protected float attackRange = 2f;     // dung cach tuong nha bao xa thi danh
    public float AttackRange => attackRange;

    [Header("Animation")]
    [SerializeField] protected EnemyCtrl enemyCtrl;
    [SerializeField] protected string animTrigger = "isAttack"; // Animator chua co Trigger nay thi bo qua
    [SerializeField] protected float hitTime = 0.5f;            // clip danh chay bao lau thi tay cham muc tieu

    protected float attackTimer = 0f;
    protected float lastAttackTime = 0f;
    protected bool isSwinging = false; // da vung tay, dang cho toi luc trung

    protected virtual void OnEnable()
    {
        this.attackTimer = 0f;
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

    // Dem gio + vung tay truoc hitTime giay. Tra ve true dung luc don danh trung
    protected virtual bool AttackTiming()
    {
        // Vua dung danh mot luc (player chay ra, bi choang...) -> bat dau lai tu dau
        if (Time.time - this.lastAttackTime > 0.3f)
        {
            this.attackTimer = 0f;
            this.isSwinging = false;
        }
        this.lastAttackTime = Time.time;

        this.attackTimer += Time.fixedDeltaTime;
        if (!this.isSwinging && this.attackTimer >= this.attackDelay - this.hitTime)
        {
            this.isSwinging = true;
            if (this.enemyCtrl != null) this.enemyCtrl.PlayTrigger(this.animTrigger);
        }
        if (this.attackTimer < this.attackDelay) return false;
        this.attackTimer = 0f;
        this.isSwinging = false;
        return true;
    }

    // EnemyMoving goi moi FixedUpdate khi quai dang dung sat nha
    public virtual void AttackHouse(HouseCtrl house)
    {
        if (house == null || house.IsDestroyed) return;
        if (!this.AttackTiming()) return;
        house.Receiver.TakeEnemyHit(this.damage);
    }

    // EnemyMoving goi moi FixedUpdate khi quai dang dung sat player
    public virtual void AttackPlayer(PlayerDameReceiver player)
    {
        if (player == null || player.IdDead) return;
        if (!this.AttackTiming()) return;
        player.TakeEnemyHit(this.damage);
    }

    // WaveManager se dung de tang dame theo level
    public virtual void SetDamage(int newDamage)
    {
        this.damage = Mathf.Max(0, newDamage);
    }
}
