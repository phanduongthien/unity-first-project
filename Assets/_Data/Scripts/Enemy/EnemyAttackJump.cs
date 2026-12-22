using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Don nhay dap (AOE): gong -> nhay toi cho player DANG dung luc bat dau gong -> dap xuong gay dame quanh diem dap.
// Diem dap bi khoa tu luc gong, nen player chay ra khoi vong tron la ne duoc.
// EnemyCtrl tu gan script nay cho moi con quai. Animator phai co Trigger "isJump" thi quai moi nhay.
public class EnemyAttackJump : SaiMonoBehaviour
{
    [SerializeField] protected EnemyCtrl enemyCtrl;

    [Header("Khi nao thi nhay")]
    [SerializeField] protected int minLevel = 2;          // tu level may quai moi biet nhay
    [Range(0f, 1f)]
    [SerializeField] protected float jumpChance = 0.35f;  // moi lan hoi chieu xong, ti le chiu nhay
    [SerializeField] protected float cooldown = 10f;
    [SerializeField] protected float minRange = 4f;       // player gan qua thi danh thuong
    [SerializeField] protected float maxRange = 8f;
    [SerializeField] protected bool canJumpHouse = false; // boss: nhay dap ca nha

    [Header("Dame")]
    [SerializeField] protected float radius = 2.5f;       // ban kinh vong dap
    [SerializeField] protected float damageMul = 1.5f;    // nhan voi dame danh thuong trong EnemyAttack

    [Header("Thoi gian (khop voi clip Jump Attack: 0.5s nhac chan, 1.6s cham dat)")]
    [SerializeField] protected float windupTime = 0.5f;
    [SerializeField] protected float airTime = 1.1f;
    [SerializeField] protected float recoverTime = 1.2f;
    [SerializeField] protected float extraHeight = 0f;    // clip khong tu nhay len (vd DemonBoss) thi cho so > 0

    [Header("Hinh anh")]
    [SerializeField] protected string animTrigger = "isJump";
    [SerializeField] protected string landEffect = "Hit1"; // ten hieu ung trong EffectPrefabs, de trong = khong co
    [SerializeField] protected Color ringColor = new Color(1f, 0.15f, 0.1f, 0.9f);

    protected bool isJumping = false;
    public bool IsJumping => isJumping;
    protected float cooldownTimer = 0f;
    protected float cooldownMul = 1f;
    protected float baseOffset = 0f;
    protected AoeRing ring;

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

    protected override void Awake()
    {
        base.Awake();
        if (this.enemyCtrl != null && this.enemyCtrl.Agent != null) this.baseOffset = this.enemyCtrl.Agent.baseOffset;
    }

    protected virtual void OnEnable()
    {
        this.isJumping = false;
        this.cooldownMul = 1f;
        // Moi con bat dau lech nhau 1 chut, khong thi ca bay nhay cung luc
        this.cooldownTimer = Random.Range(0.3f, 1f) * this.cooldown;
    }

    // Ve pool giua luc dang nhay: Unity tu dung coroutine, minh phai tra moi thu ve cho cu
    protected virtual void OnDisable()
    {
        this.EndJump();
    }

    protected virtual void OnDestroy()
    {
        if (this.ring != null) Destroy(this.ring.gameObject);
    }

    protected virtual void FixedUpdate()
    {
        if (!this.isJumping && this.cooldownTimer > 0f) this.cooldownTimer -= Time.fixedDeltaTime;
    }

    // Boss noi gian goi ham nay: 0.6 = hoi chieu nhanh hon 40%
    public virtual void SetCooldownMul(float mul)
    {
        this.cooldownMul = mul;
        this.cooldownTimer *= mul;
    }

    // EnemyMoving goi khi dang duoi player. Tra ve true = da bat dau nhay
    public virtual bool TryJumpPlayer(Vector3 playerPos, float distance)
    {
        if (distance < this.minRange || distance > this.maxRange) return false;
        return this.TryJump(playerPos);
    }

    // EnemyMoving goi khi da dung sat nha
    public virtual bool TryJumpHouse(Vector3 housePoint)
    {
        if (!this.canJumpHouse) return false;
        return this.TryJump(housePoint);
    }

    protected virtual bool TryJump(Vector3 targetPos)
    {
        if (this.isJumping || this.cooldownTimer > 0f) return false;
        int level = GameManager.HasInstance ? GameManager.Instance.Level : 1;
        if (level < this.minLevel) return false;
        if (!this.enemyCtrl.HasAnimParam(this.animTrigger)) return false; // chua co animation nhay

        this.cooldownTimer = this.cooldown * this.cooldownMul;
        if (Random.value > this.jumpChance) return false; // khong trung thi doi het hoi chieu moi thu lai

        StartCoroutine(this.JumpRoutine(this.GetLandPosition(targetPos)));
        return true;
    }

    // Diem dap phai nam tren NavMesh va khong bi tuong chan, khong thi quai dap xuong se ket
    protected virtual Vector3 GetLandPosition(Vector3 targetPos)
    {
        NavMeshAgent agent = this.enemyCtrl.Agent;
        Vector3 from = agent.nextPosition;
        if (!NavMesh.SamplePosition(targetPos, out NavMeshHit near, 4f, agent.areaMask)) return from;
        if (NavMesh.Raycast(from, near.position, out NavMeshHit wall, agent.areaMask)) return wall.position;
        return near.position;
    }

    protected virtual IEnumerator JumpRoutine(Vector3 landPos)
    {
        this.isJumping = true;
        NavMeshAgent agent = this.enemyCtrl.Agent;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        this.LookAt(landPos);
        this.enemyCtrl.PlayTrigger(this.animTrigger);
        this.ShowRing(landPos);

        // 1. Gong: dung yen, vong tron hien ra
        float total = this.windupTime + this.airTime;
        float timer = 0f;
        while (timer < this.windupTime)
        {
            yield return new WaitForFixedUpdate();
            if (this.IsInterrupted()) yield break;
            timer += Time.fixedDeltaTime;
            this.ring.SetProgress(timer / total);
        }

        // 2. Bay: agent.Move giu quai luon o tren NavMesh, baseOffset nhac nguoi len khoi mat dat
        Vector3 startPos = agent.nextPosition;
        float air = 0f;
        while (air < this.airTime)
        {
            yield return new WaitForFixedUpdate();
            if (this.IsInterrupted()) yield break;
            air += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(air / this.airTime);
            Vector3 step = Vector3.Lerp(startPos, landPos, t) - agent.nextPosition;
            step.y = 0f;
            agent.Move(step);
            agent.baseOffset = this.baseOffset + Mathf.Sin(t * Mathf.PI) * this.extraHeight;
            this.ring.SetProgress((this.windupTime + air) / total);
        }
        agent.baseOffset = this.baseOffset;

        // 3. Dap xuong
        this.ring.Hide();
        this.SpawnLandEffect(landPos);
        this.DealDamage(landPos);

        // 4. Nghi: luc nay player phan cong duoc
        float rest = 0f;
        while (rest < this.recoverTime)
        {
            yield return new WaitForFixedUpdate();
            if (this.IsInterrupted()) yield break;
            rest += Time.fixedDeltaTime;
        }
        this.EndJump();
    }

    // Chet giua chung thi thoi, khong gay dame nua
    protected virtual bool IsInterrupted()
    {
        if (!this.enemyCtrl.EnemyDameReceiver.IdDead) return false;
        this.EndJump();
        return true;
    }

    // Bi choang (heavy attack) -> huy don nhay
    public virtual void Cancel()
    {
        if (!this.isJumping) return;
        StopAllCoroutines();
        this.EndJump();
    }

    protected virtual void EndJump()
    {
        if (this.isJumping && this.enemyCtrl != null && this.enemyCtrl.Agent != null)
            this.enemyCtrl.Agent.baseOffset = this.baseOffset;
        this.isJumping = false;
        if (this.ring != null) this.ring.Hide();
    }

    protected virtual void DealDamage(Vector3 center)
    {
        int damage = Mathf.RoundToInt(this.enemyCtrl.EnemyAttack.Damage * this.damageMul);

        if (PlayerCtrl.HasInstance)
        {
            PlayerDameReceiver player = PlayerCtrl.Instance.DameReceiver;
            if (player != null && !player.IdDead && this.IsInRadius(center, player.transform.position))
                player.TakeEnemyHit(damage);
        }

        if (HouseCtrl.HasInstance && this.canJumpHouse)
        {
            HouseCtrl house = HouseCtrl.Instance;
            if (!house.IsDestroyed && this.IsInRadius(center, house.ClosestPoint(center)))
                house.Receiver.TakeEnemyHit(damage);
        }
    }

    // Do theo mat phang XZ, nhung cao hon 3m (dung tren tuong) thi khong trung
    protected virtual bool IsInRadius(Vector3 center, Vector3 point)
    {
        Vector3 offset = point - center;
        if (Mathf.Abs(offset.y) > 3f) return false;
        offset.y = 0f;
        return offset.magnitude <= this.radius;
    }

    protected virtual void LookAt(Vector3 point)
    {
        Vector3 dir = point - this.enemyCtrl.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) this.enemyCtrl.transform.rotation = Quaternion.LookRotation(dir);
    }

    protected virtual void ShowRing(Vector3 center)
    {
        if (this.ring == null) this.ring = AoeRing.Create("AoeRing_" + this.enemyCtrl.name, this.ringColor);
        this.ring.Show(center, this.radius);
    }

    protected virtual void SpawnLandEffect(Vector3 position)
    {
        if (string.IsNullOrEmpty(this.landEffect) || !EffectSpawnerCtrl.HasInstance) return;
        EffectCtrl prefab = EffectSpawnerCtrl.Instance.Prefabs.getByName(this.landEffect);
        if (prefab == null) return;
        EffectCtrl effect = EffectSpawnerCtrl.Instance.Spawner.Spawn(prefab, position + Vector3.up * 0.1f);
        effect.transform.rotation = Quaternion.identity;
        effect.gameObject.SetActive(true);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, this.radius);
    }
}
