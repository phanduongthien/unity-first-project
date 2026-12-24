using UnityEngine;

// Quai bi heavy attack trung: lui lai mot doan + dung yen (choang) trong vai giay.
// EnemyCtrl tu gan script nay cho moi con quai.
public class EnemyStun : SaiMonoBehaviour
{
    [SerializeField] protected EnemyCtrl enemyCtrl;
    [SerializeField] protected float knockbackDistance = 1f;  // lui bao xa (bang do dai clip GetUltHit)
    [SerializeField] protected float knockbackTime = 0.3f;      // lui trong bao lau
    [SerializeField] protected string animTrigger = "isUltHit"; // ten Trigger trong Animator

    protected float stunTimer = 0f;
    protected float knockbackLeft = 0f;
    protected Vector3 knockbackDir = Vector3.zero;
    protected bool hasTrigger = false;

    public bool IsStunned => this.stunTimer > 0f;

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

    protected override void Start()
    {
        base.Start();
        this.hasTrigger = this.HasAnimatorParam(this.animTrigger);
        if (!this.hasTrigger && this.animTrigger != "") Debug.LogWarning(transform.name + ": Animator chua co Trigger '" + this.animTrigger + "'", gameObject);
    }

    protected virtual void OnEnable()
    {
        this.stunTimer = 0f;
        this.knockbackLeft = 0f;
    }

    // fromPoint: tam vu no -> quai bi day ra xa diem nay
    public virtual void Stun(float duration, Vector3 fromPoint)
    {
        if (this.enemyCtrl.EnemyDameReceiver.IsDead()) return;

        // Dang nhay dap ma bi choang -> huy don nhay
        if (this.enemyCtrl.EnemyAttackJump != null) this.enemyCtrl.EnemyAttackJump.Cancel();

        this.stunTimer = Mathf.Max(this.stunTimer, duration);

        Vector3 dir = this.enemyCtrl.transform.position - fromPoint;
        dir.y = 0;
        if (dir.sqrMagnitude < 0.01f) dir = -this.enemyCtrl.transform.forward; // no ngay chan -> lui ve sau
        this.knockbackDir = dir.normalized;
        this.knockbackLeft = this.knockbackDistance;

        // Quay mat ve phia vu no cho dung kieu "bi danh bat lui"
        this.enemyCtrl.transform.rotation = Quaternion.LookRotation(-this.knockbackDir);

        if (this.hasTrigger && this.enemyCtrl.Animator != null) this.enemyCtrl.Animator.SetTrigger(this.animTrigger);
    }

    // Giu yen quai ma khong day lui, khong doi huong (skill C, V cua kiem dang keo quai di)
    public virtual void Hold(float duration)
    {
        if (this.enemyCtrl.EnemyDameReceiver.IdDead) return;
        if (this.enemyCtrl.EnemyAttackJump != null) this.enemyCtrl.EnemyAttackJump.Cancel();
        this.stunTimer = Mathf.Max(this.stunTimer, duration);
        this.knockbackLeft = 0f;
    }

    protected virtual void FixedUpdate()
    {
        if (this.stunTimer > 0f) this.stunTimer -= Time.fixedDeltaTime;
        this.Knockback();
    }

    protected virtual void Knockback()
    {
        if (this.knockbackLeft <= 0f) return;
        UnityEngine.AI.NavMeshAgent agent = this.enemyCtrl.Agent;
        if (agent == null || !agent.isOnNavMesh) return;

        float step = this.knockbackDistance / this.knockbackTime * Time.fixedDeltaTime;
        step = Mathf.Min(step, this.knockbackLeft);
        agent.Move(this.knockbackDir * step); // Move van chay khi agent dang isStopped
        this.knockbackLeft -= step;
    }

    protected virtual bool HasAnimatorParam(string paramName)
    {
        Animator animator = this.enemyCtrl != null ? this.enemyCtrl.Animator : null;
        if (animator == null) return false;
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == paramName) return true;
        return false;
    }
}
