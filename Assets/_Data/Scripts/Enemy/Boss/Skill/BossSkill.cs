using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Lop cha cua moi skill boss (set, cau lua...). Lo phan chung: hoi chieu, tam danh, animation, am thanh.
// Lop con chi viet SkillRoutine(). BossCtrl tu tim het skill gan tren nguoi boss.
public abstract class BossSkill : SaiMonoBehaviour
{
    [SerializeField] protected EnemyCtrl enemyCtrl;

    [Header("Khi nao thi dung")]
    [SerializeField] protected string animTrigger = "";
    [SerializeField] protected float cooldown = 12f;
    [SerializeField] protected float minRange = 4f;
    [SerializeField] protected float maxRange = 14f;
    [SerializeField] protected float castTime = 2.3f;   // dung tai cho bao lau (bang do dai clip)

    [Header("Dame")]
    [SerializeField] protected float damageMul = 0.8f;  // nhan voi dame danh thuong trong EnemyAttack

    [Header("Am thanh luc ra chieu")]
    [SerializeField] protected AudioClip castClip;
    [Range(0f, 1f)]
    [SerializeField] protected float castVolume = 0.7f;
    [SerializeField] protected float castClipStart = 0f; // bo qua doan im lang o dau file

    protected bool isCasting = false;
    public bool IsCasting => isCasting;
    protected float cooldownTimer = 0f;
    protected float cooldownMul = 1f;

    protected int Damage => Mathf.RoundToInt(this.enemyCtrl.EnemyAttack.Damage * this.damageMul);

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.enemyCtrl == null) this.enemyCtrl = GetComponentInParent<EnemyCtrl>();
    }

    protected virtual void OnEnable()
    {
        this.isCasting = false;
        this.cooldownMul = 1f;
        this.cooldownTimer = Random.Range(0.3f, 0.6f) * this.cooldown; // vua ra san thi chua tung chieu ngay
        BossSound.Preload(this.castClip);
    }

    // Boss chet / ve pool giua chung: Unity tu dung coroutine, minh don phan con lai
    protected virtual void OnDisable()
    {
        this.EndCast();
    }

    protected virtual void FixedUpdate()
    {
        if (!this.isCasting && this.cooldownTimer > 0f) this.cooldownTimer -= Time.fixedDeltaTime;
    }

    // Boss noi gian: 0.6 = hoi chieu nhanh hon 40%
    public virtual void SetCooldownMul(float mul)
    {
        this.cooldownMul = mul;
        this.cooldownTimer *= mul;
    }

    public virtual bool CanCast(Vector3 playerPos, float distance)
    {
        if (this.isCasting || this.cooldownTimer > 0f) return false;
        if (distance < this.minRange || distance > this.maxRange) return false;
        return this.enemyCtrl.HasAnimParam(this.animTrigger); // chua chay menu Tools/Boss/3 thi chua co
    }

    public virtual void Cast()
    {
        this.isCasting = true;
        this.cooldownTimer = this.cooldown * this.cooldownMul;

        NavMeshAgent agent = this.enemyCtrl.Agent;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        this.enemyCtrl.PlayTrigger(this.animTrigger);
        BossSound.Play(this.castClip, transform.position, this.castVolume, this.castTime, this.castClipStart);
        StartCoroutine(this.CastRoutine());
    }

    protected virtual IEnumerator CastRoutine()
    {
        yield return this.SkillRoutine();
        this.EndCast();
    }

    // Lop con viet dien bien cua chieu o day. Boss chet thi phai tu dung (hoi IsDead moi nhip)
    protected abstract IEnumerator SkillRoutine();

    protected virtual void EndCast()
    {
        this.isCasting = false;
    }

    protected virtual bool IsDead()
    {
        return this.enemyCtrl.EnemyDameReceiver.IdDead;
    }

    protected static PlayerDameReceiver GetAlivePlayer()
    {
        if (!PlayerCtrl.HasInstance) return null;
        PlayerDameReceiver player = PlayerCtrl.Instance.DameReceiver;
        return player == null || player.IdDead ? null : player;
    }

    protected virtual void LookAt(Vector3 point)
    {
        Vector3 dir = point - this.enemyCtrl.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion look = Quaternion.LookRotation(dir);
        this.enemyCtrl.transform.rotation = Quaternion.RotateTowards(this.enemyCtrl.transform.rotation, look, 240f * Time.fixedDeltaTime);
    }

    // Player co the dang nhay tren khong -> lay diem mat dat ngay duoi chan
    public static Vector3 GroundPoint(Vector3 point)
    {
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return hit.position;
        return point;
    }

    // Tru mau player neu dung trong vong tron (do theo XZ, lech cao hon 3m thi khong trung)
    public static bool HitPlayer(Vector3 center, float radius, int damage)
    {
        PlayerDameReceiver player = GetAlivePlayer();
        if (player == null) return false;
        Vector3 offset = player.transform.position - center;
        if (Mathf.Abs(offset.y) > 3f) return false;
        offset.y = 0f;
        if (offset.magnitude > radius) return false;
        player.TakeEnemyHit(damage);
        return true;
    }
}
