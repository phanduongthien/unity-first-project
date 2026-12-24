using UnityEngine;

// Trang thai xau tren quai: chay (kiem lua) va cham (kiem bang).
// AttackSword tu gan script nay khi quai trung kiem lan dau, khong can gan tay.
public class EnemyStatus : SaiMonoBehaviour
{
    [SerializeField] protected EnemyCtrl enemyCtrl;
    [SerializeField] protected float burnInterval = 1f;  // moi bao nhieu giay dot 1 lan
    [SerializeField] protected Color burnColor = new Color(1f, 0.45f, 0.2f);
    [SerializeField] protected Color slowColor = new Color(0.45f, 0.75f, 1f);

    protected float burnTimer = 0f;
    protected float burnTickTimer = 0f;
    protected int burnDamage = 0;

    protected float slowTimer = 0f;
    protected float slowMul = 1f;
    protected float normalSpeed = 0f;   // toc do that cua quai khi khong bi cham
    protected float slowedSpeed = -1f;  // toc do minh vua ghi vao agent, -1 = dang khong lam cham

    protected Renderer[] renderers;
    protected MaterialPropertyBlock block;

    public bool IsBurning => this.burnTimer > 0f;
    public bool IsSlowed => this.slowTimer > 0f;

    public static EnemyStatus Get(EnemyCtrl enemy)
    {
        EnemyStatus status = enemy.GetComponent<EnemyStatus>();
        return status != null ? status : enemy.gameObject.AddComponent<EnemyStatus>();
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.enemyCtrl == null) this.enemyCtrl = GetComponentInParent<EnemyCtrl>();
    }

    public virtual void Burn(int damagePerTick, float duration)
    {
        if (!this.IsBurning)
        {
            this.burnTickTimer = this.burnInterval;
            this.burnDamage = 0;
        }
        this.burnDamage = Mathf.Max(this.burnDamage, damagePerTick); // chem tiep thi tinh lai gio, khong cong don dame
        this.burnTimer = Mathf.Max(this.burnTimer, duration);
        this.UpdateColor();
    }

    // mul: con lai bao nhieu phan toc do (0.5 = cham mot nua)
    public virtual void Slow(float mul, float duration)
    {
        this.slowMul = this.IsSlowed ? Mathf.Min(this.slowMul, mul) : mul;
        this.slowTimer = Mathf.Max(this.slowTimer, duration);
        this.ApplySlow();
        this.UpdateColor();
    }

    protected virtual void FixedUpdate()
    {
        if (!this.IsBurning && !this.IsSlowed) return;
        if (this.enemyCtrl.EnemyDameReceiver.IdDead)
        {
            this.ClearAll();
            return;
        }
        this.Burning();
        this.Slowing();
    }

    protected virtual void Burning()
    {
        if (!this.IsBurning) return;
        this.burnTimer -= Time.fixedDeltaTime;
        this.burnTickTimer -= Time.fixedDeltaTime;
        if (this.burnTickTimer <= 0.001f)
        {
            this.burnTickTimer += this.burnInterval;
            this.enemyCtrl.EnemyDameReceiver.Deduct(this.burnDamage);
        }
        if (this.burnTimer <= 0f) this.UpdateColor();
    }

    protected virtual void Slowing()
    {
        if (!this.IsSlowed) return;
        this.slowTimer -= Time.fixedDeltaTime;
        if (this.IsSlowed)
        {
            this.ApplySlow();
            return;
        }
        this.EndSlow();
        this.UpdateColor();
    }

    protected virtual void ApplySlow()
    {
        if (this.enemyCtrl.Agent == null) return;
        // Toc do khac so minh vua ghi -> co script khac moi doi (vd boss noi gian), lay so do lam toc do that
        if (!Mathf.Approximately(this.enemyCtrl.Agent.speed, this.slowedSpeed)) this.normalSpeed = this.enemyCtrl.Agent.speed;
        this.slowedSpeed = this.normalSpeed * this.slowMul;
        this.enemyCtrl.Agent.speed = this.slowedSpeed;
        // Boss tu dat animator.speed moi frame nen chi lam cham dong tac cua quai thuong
        if (this.enemyCtrl.Animator != null && !(this.enemyCtrl is BossCtrl)) this.enemyCtrl.Animator.speed = this.slowMul;
    }

    protected virtual void EndSlow()
    {
        this.slowTimer = 0f;
        if (this.slowedSpeed < 0f || this.enemyCtrl == null) return;
        if (this.enemyCtrl.Agent != null && Mathf.Approximately(this.enemyCtrl.Agent.speed, this.slowedSpeed))
            this.enemyCtrl.Agent.speed = this.normalSpeed;
        if (this.enemyCtrl.Animator != null && !(this.enemyCtrl is BossCtrl)) this.enemyCtrl.Animator.speed = 1f;
        this.slowedSpeed = -1f;
    }

    protected virtual void ClearAll()
    {
        this.burnTimer = 0f;
        this.EndSlow();
        this.UpdateColor();
    }

    // Quai ve pool: tra moi thu ve nhu cu, khong thi con quai sinh lai van cham
    protected virtual void OnDisable()
    {
        this.ClearAll();
    }

    // Nhuom mau quai de nhin la biet. PropertyBlock chi doi mau tren con nay, khong dung vao material chung
    protected virtual void UpdateColor()
    {
        if (this.enemyCtrl == null) return;
        if (this.renderers == null)
        {
            this.renderers = this.enemyCtrl.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            this.block = new MaterialPropertyBlock();
        }
        bool isColored = this.IsBurning || this.IsSlowed;
        if (isColored) this.block.SetColor("_BaseColor", this.IsSlowed ? this.slowColor : this.burnColor);
        foreach (Renderer r in this.renderers) if (r != null) r.SetPropertyBlock(isColored ? this.block : null);
    }
}
