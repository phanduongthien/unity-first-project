using UnityEngine;
using UnityEngine.AI;

// Skill kiem keo quai di, nhac len troi, dap xuong. Tu gan vao quai khi can.
// Quai dung NavMeshAgent nen khong day bang Rigidbody duoc:
// - di ngang: agent.Move (luon nam tren NavMesh, khong xuyen tuong)
// - len cao: agent.baseOffset (nang than quai len, agent van tinh la dang dung tren dat)
public class EnemyLift : SaiMonoBehaviour
{
    [SerializeField] protected EnemyCtrl enemyCtrl;
    [SerializeField] protected float gravity = 22f;
    [SerializeField] protected float landStun = 0.6f; // roi xuong dat con choang them bao lau

    protected float normalOffset = 0f; // baseOffset cua quai luc binh thuong
    protected float height = 0f;       // dang cao hon mat dat bao nhieu met
    protected float speedY = 0f;
    protected bool isActive = false;

    protected float carryTimer = 0f;   // con duoc skill keo hay khong
    protected Vector3 carryPoint;
    protected float carryHeight;
    protected float carrySpeed;
    protected float raiseSpeed;

    // Boss khong bi nhac, tra ve null
    public static EnemyLift Get(EnemyCtrl enemy)
    {
        if (enemy == null || enemy is BossCtrl || enemy.Agent == null) return null;
        EnemyLift lift = enemy.GetComponent<EnemyLift>();
        return lift != null ? lift : enemy.gameObject.AddComponent<EnemyLift>();
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.enemyCtrl == null) this.enemyCtrl = GetComponentInParent<EnemyCtrl>();
    }

    protected virtual void Begin()
    {
        if (this.isActive) return;
        this.enemyCtrl.EnemyStun.Hold(0.3f); // huy don nhay truoc, de baseOffset ve muc binh thuong roi moi nho
        this.normalOffset = this.enemyCtrl.Agent.baseOffset;
        this.height = 0f;
        this.speedY = 0f;
        this.isActive = true;
    }

    // Goi lien tuc moi FixedUpdate de keo quai ve point va nhac len cao height met. Ngung goi thi quai roi xuong
    public virtual void Carry(Vector3 point, float newHeight, float moveSpeed, float upSpeed)
    {
        if (this.enemyCtrl.EnemyDameReceiver.IdDead) return;
        this.Begin();
        this.carryTimer = 0.1f;
        this.carryPoint = point;
        this.carryHeight = newHeight;
        this.carrySpeed = moveSpeed;
        this.raiseSpeed = upSpeed;
        this.speedY = 0f;
    }

    // Hat tung len cao bao nhieu met roi tu roi
    public virtual void Launch(float topHeight)
    {
        this.Begin();
        this.carryTimer = 0f;
        this.speedY = Mathf.Sqrt(2f * this.gravity * Mathf.Max(0f, topHeight - this.height));
    }

    // Dap thang xuong dat
    public virtual void Slam(float speed)
    {
        if (!this.isActive) return;
        this.carryTimer = 0f;
        this.speedY = -speed;
    }

    protected virtual void FixedUpdate()
    {
        if (!this.isActive) return;
        float dt = Time.fixedDeltaTime;
        this.enemyCtrl.EnemyStun.Hold(0.3f);

        // Quai chet tren troi thi khong keo nua, cho xac roi xuong
        if (this.carryTimer > 0f && !this.enemyCtrl.EnemyDameReceiver.IdDead)
        {
            this.carryTimer -= dt;
            this.MoveTo(this.carryPoint, this.carrySpeed * dt);
            this.height = Mathf.MoveTowards(this.height, this.carryHeight, this.raiseSpeed * dt);
            this.ApplyHeight();
            return;
        }

        this.speedY -= this.gravity * dt;
        this.height += this.speedY * dt;
        if (this.height > 0f)
        {
            this.ApplyHeight();
            return;
        }
        this.enemyCtrl.EnemyStun.Hold(this.landStun);
        this.End();
    }

    protected virtual void MoveTo(Vector3 point, float maxStep)
    {
        NavMeshAgent agent = this.enemyCtrl.Agent;
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
        Vector3 step = point - agent.nextPosition;
        step.y = 0f;
        agent.Move(Vector3.ClampMagnitude(step, maxStep));
    }

    protected virtual void ApplyHeight()
    {
        // baseOffset bi nhan voi scale cua quai
        float scale = Mathf.Max(0.01f, Mathf.Abs(this.enemyCtrl.Agent.transform.lossyScale.y));
        this.enemyCtrl.Agent.baseOffset = this.normalOffset + this.height / scale;
    }

    protected virtual void End()
    {
        if (!this.isActive) return;
        this.isActive = false;
        this.carryTimer = 0f;
        this.height = 0f;
        this.speedY = 0f;
        if (this.enemyCtrl != null && this.enemyCtrl.Agent != null) this.enemyCtrl.Agent.baseOffset = this.normalOffset;
    }

    // Ve pool giua chung: tra lai do cao, khong thi con sinh lai se lo lung tren troi
    protected virtual void OnDisable()
    {
        this.End();
    }
}
