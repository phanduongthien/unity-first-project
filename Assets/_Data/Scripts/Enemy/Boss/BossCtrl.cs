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

    [Header("Cang mat mau cang manh (so luc gan het mau, day mau = 1)")]
    [SerializeField] protected float maxAttackSpeed = 1.6f;   // ra don, gay dame nhanh hon
    [SerializeField] protected float maxCooldownSpeed = 2.2f; // hoi chieu nhanh hon
    [SerializeField] protected float maxRageDamage = 1.8f;    // dame to hon

    // 0 = day mau, 1 = het mau. Tang deu theo tung chut mau mat di
    public virtual float LostHp => 1f - Mathf.Clamp01((float)this.enemyDameReceiver.CurrentHP / Mathf.Max(1, this.enemyDameReceiver.MaxMP));
    public override float AttackSpeed => Mathf.Lerp(1f, this.maxAttackSpeed, this.LostHp);
    public override float CooldownSpeed => Mathf.Lerp(1f, this.maxCooldownSpeed, this.LostHp);
    public override float RageDamage => Mathf.Lerp(1f, this.maxRageDamage, this.LostHp);

    [Header("Skill")]
    [SerializeField] protected float skillGap = 2.5f; // nghi it nhat bao lau giua 2 don lon, de player kip danh lai
    protected BossSkill[] skills = new BossSkill[0];
    protected float skillGapTimer = 0f;

    protected float roarTimer = 0f;
    protected bool needRoar = false;
    protected bool isEnraged = false;
    public bool IsEnraged => isEnraged;

    // Dang nhay dap hoac dang ra skill
    protected virtual bool IsUsingSkill
    {
        get
        {
            if (base.IsBusy) return true;
            foreach (BossSkill skill in this.skills) if (skill.IsCasting) return true;
            return false;
        }
    }

    // Dang gam, nhay hoac ra skill: EnemyMoving khong duoc dieu khien
    public override bool IsBusy => this.IsUsingSkill || this.needRoar || this.roarTimer > 0f;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.skills = GetComponentsInChildren<BossSkill>(true);
    }

    // Trong nhung skill dang dung duoc, boc ngau nhien 1 cai
    public override bool TryUseSkill(Vector3 playerPos, float distance)
    {
        if (this.skillGapTimer > 0f) return false;
        BossSkill chosen = null;
        int count = 0;
        foreach (BossSkill skill in this.skills)
        {
            if (!skill.CanCast(playerPos, distance)) continue;
            count++;
            if (Random.Range(0, count) == 0) chosen = skill;
        }
        if (chosen == null) return false;
        chosen.Cast();
        return true;
    }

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
        this.skillGapTimer = this.skillGap;
    }

    protected virtual void Update()
    {
        bool isDead = this.enemyDameReceiver.IdDead;
        if (this.animator != null) this.animator.speed = isDead ? 1f : this.AttackSpeed; // animation phai khop voi luc gay dame
        if (isDead) return;
        if (this.IsUsingSkill) this.skillGapTimer = this.skillGap;
        else if (this.skillGapTimer > 0f) this.skillGapTimer -= Time.deltaTime * this.CooldownSpeed;

        // Chi bat dau gam khi khong nhay, khong ra skill do
        if (this.needRoar && !this.IsUsingSkill)
        {
            this.needRoar = false;
            this.roarTimer = this.roarTime;
            this.PlayTrigger(this.roarTrigger);
            return;
        }
        if (this.roarTimer > 0f) this.roarTimer -= Time.deltaTime * this.AttackSpeed;
    }

    // BossDameReceiver goi khi con nua mau
    public virtual void Enrage()
    {
        if (this.isEnraged) return;
        this.isEnraged = true;
        this.needRoar = true;
        if (this.agent != null) this.agent.speed = this.moveSpeed * this.enrageSpeedMul;
        Debug.Log(transform.name + ": noi gian!", gameObject);
    }
}
