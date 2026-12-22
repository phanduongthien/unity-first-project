using UnityEngine;

// Boss = quai thuong + trau hon, danh dau hon, biet gam (luc xuat hien) va noi gian (con nua mau).
// Dung lai het EnemyMoving, EnemyAttack, EnemyAttackJump cua quai thuong.
public class BossCtrl : EnemyCtrl
{
    [Header("Boss")]
    [SerializeField] protected string bossName = "Boss";
    public string BossName => bossName;
    [SerializeField] protected float hpMultiplier = 15f;    // nhan voi mau quai thuong cung level
    [SerializeField] protected float damageMultiplier = 3f; // nhan voi dame quai thuong cung level
    public override float HpMultiplier => hpMultiplier;
    public override float DamageMultiplier => damageMultiplier;

    [Header("Gam va noi gian")]
    [SerializeField] protected string roarTrigger = "isRoar";
    [SerializeField] protected float roarTime = 2.5f;        // dung gam bao lau
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float enrageSpeedMul = 1.3f;    // noi gian: chay nhanh hon
    [SerializeField] protected float enrageCooldownMul = 0.6f; // noi gian: nhay dap lien tuc hon

    protected float roarTimer = 0f;
    protected bool needRoar = false;
    protected bool isEnraged = false;
    public bool IsEnraged => isEnraged;

    // Dang gam hoac dang nhay: EnemyMoving khong duoc dieu khien
    public override bool IsBusy => base.IsBusy || this.needRoar || this.roarTimer > 0f;

    // Pool so sanh theo ten nay -> moi boss mot ten rieng
    public override string GetName()
    {
        return "boss_" + this.bossName;
    }

    protected override void LoadEnemyStun()
    {
        if (this.enemyStun != null) return;
        this.enemyStun = GetComponentInChildren<EnemyStun>();
        if (this.enemyStun == null) this.enemyStun = gameObject.AddComponent<BossStun>();
    }

    protected virtual void OnEnable()
    {
        this.isEnraged = false;
        if (this.agent != null) this.agent.speed = this.moveSpeed;
        this.needRoar = true; // Animator chua san sang trong OnEnable, doi toi Update dau tien
        this.roarTimer = 0f;
    }

    protected virtual void Update()
    {
        if (this.enemyDameReceiver.IdDead) return;
        // Chi bat dau gam khi khong nhay do
        if (this.needRoar && !base.IsBusy)
        {
            this.needRoar = false;
            this.roarTimer = this.roarTime;
            this.PlayTrigger(this.roarTrigger);
            return;
        }
        if (this.roarTimer > 0f) this.roarTimer -= Time.deltaTime;
    }

    // BossDameReceiver goi khi con nua mau
    public virtual void Enrage()
    {
        if (this.isEnraged) return;
        this.isEnraged = true;
        this.needRoar = true;
        if (this.agent != null) this.agent.speed = this.moveSpeed * this.enrageSpeedMul;
        if (this.enemyAttackJump != null) this.enemyAttackJump.SetCooldownMul(this.enrageCooldownMul);
        Debug.Log(transform.name + ": noi gian!", gameObject);
    }
}
