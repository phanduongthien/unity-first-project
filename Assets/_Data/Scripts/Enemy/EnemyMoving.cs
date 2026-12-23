using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyMoving : SaiMonoBehaviour
{
    [SerializeField] protected Transform target;
    [SerializeField] protected EnemyCtrl enemyCtrl;
    [SerializeField] protected int pathIndex = 0;
    [SerializeField] protected Path enemyPath;
    [SerializeField] protected Point currentPoint;
    [SerializeField] protected string pathName = "path_1";
    [SerializeField] protected bool randomPath = true; // moi lan sinh ra chon ngau nhien 1 duong trong PathsManager
    [SerializeField] protected float pointDistance = Mathf.Infinity;
    [SerializeField] protected float stopDistance = 1f;
    [SerializeField] protected bool isFinish = false;
    [SerializeField] protected bool canMove = true;
    [SerializeField] protected bool isMoving = false;

    [Header("Duoi player")]
    [SerializeField] protected float detectRange = 10f;   // player lai gan hon so met nay thi quai duoi
    [SerializeField] protected float loseTime = 6.5f;     // player ra ngoai tam bao nhieu giay thi quai bo, di tiep tu point gan nhat
    [SerializeField] protected bool isChasing = false;
    protected float lostTimer = 0f;
    public bool IsChasing => isChasing;

    protected virtual void OnEnable()
    {
        this.OnReborn();
    }

    protected override void Start()
    {
        base.Start();
        this.LoadEnemyPath();
    }

    protected virtual void FixedUpdate()
    {
        this.Moving();
        this.CheckMoving();
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadEnemyCtrl();
    }

    protected virtual void LoadEnemyCtrl()
    {
        if (this.enemyCtrl != null) return;
        this.enemyCtrl = transform.GetComponentInParent<EnemyCtrl>();
      //  Debug.Log(transform.name + ": LoadEnemyCtrl", gameObject);
    }

    protected virtual void LoadEnemyPath()
    {
        if (this.enemyPath != null) return;
        if (PathsManager.Instance == null) return;

        // Chon ngau nhien 1 duong (path_0, path_1...) cho bat ngo
        if (this.randomPath && PathsManager.Instance.GetPathsCount() > 0)
        {
            int randomIndex = Random.Range(0, PathsManager.Instance.GetPathsCount());
            this.enemyPath = PathsManager.Instance.GetPath(randomIndex);
            if (this.enemyPath != null) return;
        }

        // Ưu tiên tìm theo tên, không thấy thì lấy theo index
        this.enemyPath = PathsManager.Instance.GetPath(this.pathName);
        if (this.enemyPath == null) this.enemyPath = PathsManager.Instance.GetPath(this.pathIndex);

        if (this.enemyPath == null)
        {
            Debug.LogError(transform.name + ": Không tìm thấy path " + this.pathName, gameObject);
            return;
        }
       // Debug.Log(transform.name + ": LoadEnemyPath " + this.enemyPath.name, gameObject);
    }

    protected virtual void Moving()
    {
        NavMeshAgent agent = this.enemyCtrl.Agent;
        if (agent == null || !agent.isOnNavMesh) return;

        if (!this.canMove || this.enemyCtrl.EnemyDameReceiver.IsDead())
        {
            agent.isStopped = true;
            return;
        }

        // Dang nhay dap / dang gam: de EnemyAttackJump, BossCtrl tu lo
        if (this.enemyCtrl.IsBusy)
        {
            agent.isStopped = true;
            return;
        }

        // Dang bi choang: dung yen, khong duoi, khong danh (EnemyStun tu day lui)
        if (this.enemyCtrl.EnemyStun != null && this.enemyCtrl.EnemyStun.IsStunned)
        {
            agent.isStopped = true;
            return;
        }

        // Duoi player truoc, khong duoi thi moi di duong / danh nha
        if (this.ChasePlayer(agent)) return;

        this.FindNextPoint();

        if (this.isFinish)
        {
            // Quai da di het duong -> di toi nha va danh nha
            this.GoAttackHouse(agent);
            return;
        }

        if (this.target == null)
        {
            agent.isStopped = true;
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(this.target.position);
    }

    protected virtual void GoAttackHouse(NavMeshAgent agent)
    {
        // Scene chua co nha -> giu cach cu: cat quai vao pool
        if (!HouseCtrl.HasInstance)
        {
            agent.isStopped = true;
            this.enemyCtrl.Despawn.DoDespawn();
            return;
        }

        HouseCtrl house = HouseCtrl.Instance;
        if (house.IsDestroyed)
        {
            agent.isStopped = true;
            return;
        }

        // Diem gan nhat tren tuong nha (khong phai tam nha) de quai dung sat tuong ma danh
        Vector3 enemyPos = this.enemyCtrl.transform.position;
        Vector3 hitPoint = house.ClosestPoint(enemyPos);
        Vector3 toHouse = hitPoint - enemyPos;
        toHouse.y = 0;

        EnemyAttack attack = this.enemyCtrl.EnemyAttack;
        float range = attack != null ? attack.AttackRange : 2f;

        // Ve duong do trong cua so Scene: quai dang nham vao diem nao tren nha
        Debug.DrawLine(enemyPos + Vector3.up, hitPoint, Color.red);

        if (toHouse.magnitude > range)
        {
            // Diem tren tuong nha co the nam ngoai NavMesh -> lay diem NavMesh gan no nhat
            Vector3 destination = hitPoint;
            if (NavMesh.SamplePosition(hitPoint, out NavMeshHit navHit, range + 3f, NavMesh.AllAreas))
                destination = navHit.position;

            agent.isStopped = false;
            agent.SetDestination(destination);

            // Da di toi diem gan nhat co the ma van hoi xa (nha nam ngoai NavMesh) -> van cho danh
            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f;
            if (!arrived || toHouse.magnitude > range + 3f) return;
        }

        // Da toi sat nha: dung lai, quay mat vao nha, danh
        agent.isStopped = true;
        if (toHouse.sqrMagnitude > 0.001f)
            this.enemyCtrl.transform.rotation = Quaternion.LookRotation(toHouse);
        EnemyAttackJump jump = this.enemyCtrl.EnemyAttackJump;
        if (jump != null && jump.TryJumpHouse(hitPoint)) return;
        if (attack != null) attack.AttackHouse(house);
    }

    protected virtual PlayerDameReceiver GetAlivePlayer()
    {
        if (!PlayerCtrl.HasInstance) return null;
        PlayerDameReceiver player = PlayerCtrl.Instance.DameReceiver;
        if (player == null || player.IdDead) return null;
        return player;
    }

    // Tra ve true neu frame nay quai dang lo duoi/danh player
    protected virtual bool ChasePlayer(NavMeshAgent agent)
    {
        PlayerDameReceiver player = this.GetAlivePlayer();
        if (player == null)
        {
            this.StopChase();
            return false;
        }

        Vector3 enemyPos = this.enemyCtrl.transform.position;
        Vector3 playerPos = player.transform.position;
        Vector3 toPlayer = playerPos - enemyPos;
        toPlayer.y = 0;
        float distance = toPlayer.magnitude;

        if (!this.isChasing)
        {
            if (distance > this.detectRange) return false;
            this.isChasing = true;
            this.lostTimer = 0f;
        }

        // Player chay ra ngoai tam: dem gio, du loseTime thi bo cuoc
        if (distance > this.detectRange)
        {
            this.lostTimer += Time.fixedDeltaTime;
            if (this.lostTimer >= this.loseTime)
            {
                this.StopChase();
                return false;
            }
        }
        else this.lostTimer = 0f;

        // Boss: thu tung skill (set, cau lua). Quai thuong luon tra ve false
        if (this.enemyCtrl.TryUseSkill(playerPos, distance)) return true;

        // Player o tam vua phai: thu nhay dap
        EnemyAttackJump jump = this.enemyCtrl.EnemyAttackJump;
        if (jump != null && jump.TryJumpPlayer(playerPos, distance)) return true;

        EnemyAttack attack = this.enemyCtrl.EnemyAttack;
        float range = attack != null ? attack.AttackRange : 2f;

        if (distance > range)
        {
            agent.isStopped = false;
            agent.SetDestination(playerPos);
            return true;
        }

        agent.isStopped = true;
        if (toPlayer.sqrMagnitude > 0.001f)
            this.enemyCtrl.transform.rotation = Quaternion.LookRotation(toPlayer);
        if (attack != null) attack.AttackPlayer(player);
        return true;
    }

    // Bo duoi (player chet hoac chay thoat): di tiep tu cho gan nhat, khong quay lai point cu
    protected virtual void StopChase()
    {
        if (!this.isChasing) return; // ham nay bi goi moi frame khi player chet, chi xu ly 1 lan
        this.isChasing = false;
        this.lostTimer = 0f;
        this.RejoinPath();
    }

    // Tim point gan nhat tinh tu point dang di do tro ve sau (khong bao gio lui ve point da qua).
    // Neu nha con gan hon moi point -> di danh nha luon
    protected virtual void RejoinPath()
    {
        if (this.isFinish) return; // da het duong roi thi cu di danh nha
        if (this.enemyPath == null) this.LoadEnemyPath();
        if (this.enemyPath == null) return;

        NavMeshAgent agent = this.enemyCtrl.Agent;
        Point nearest = null;
        float nearestDistance = Mathf.Infinity;

        Point point = this.currentPoint != null ? this.currentPoint : this.enemyPath.GetPoint(0);
        while (point != null)
        {
            float distance = this.GetWalkDistance(agent, point.transform.position, 3f);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = point;
            }
            point = point.NextPoint;
        }

        if (HouseCtrl.HasInstance && !HouseCtrl.Instance.IsDestroyed)
        {
            Vector3 housePoint = HouseCtrl.Instance.ClosestPoint(this.enemyCtrl.transform.position);
            float range = this.enemyCtrl.EnemyAttack != null ? this.enemyCtrl.EnemyAttack.AttackRange : 2f;
            float houseDistance = this.GetWalkDistance(agent, housePoint, range + 3f);
            if (houseDistance < nearestDistance)
            {
                this.isFinish = true;
                return;
            }
        }

        // Khong tim duoc duong toi point nao thi giu nguyen point cu
        if (nearest != null) this.currentPoint = nearest;
    }

    // Quang duong phai di bo (vong qua tuong), khong phai duong chim bay.
    // Khong toi duoc thi tra ve vo cuc
    protected virtual float GetWalkDistance(NavMeshAgent agent, Vector3 position, float sampleRange)
    {
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, sampleRange, NavMesh.AllAreas)) return Mathf.Infinity;

        NavMeshPath walkPath = new NavMeshPath();
        if (!agent.CalculatePath(hit.position, walkPath)) return Mathf.Infinity;
        if (walkPath.status != NavMeshPathStatus.PathComplete) return Mathf.Infinity;

        Vector3[] corners = walkPath.corners;
        float distance = 0f;
        for (int i = 1; i < corners.Length; i++)
            distance += Vector3.Distance(corners[i - 1], corners[i]);
        return distance;
    }

    protected virtual void FindNextPoint()
    {
        if (this.isFinish) return; // da het duong thi khong quay lai point dau
        if (this.enemyPath == null) this.LoadEnemyPath();
        if (this.enemyPath == null) return;

        if (this.currentPoint == null) this.currentPoint = this.enemyPath.GetPoint(0);
        if (this.currentPoint == null) return;

        // Đo khoảng cách theo mặt phẳng XZ để chênh lệch độ cao không làm kẹt enemy
        Vector3 enemyPos = this.enemyCtrl.transform.position;
        Vector3 pointPos = this.currentPoint.transform.position;
        enemyPos.y = 0;
        pointPos.y = 0;
        this.pointDistance = Vector3.Distance(enemyPos, pointPos);

        if (this.pointDistance < this.stopDistance)
        {
            this.currentPoint = this.currentPoint.NextPoint;
            if (this.currentPoint == null) this.isFinish = true;
        }

        this.target = this.currentPoint != null ? this.currentPoint.transform : null;
    }

    protected virtual void CheckMoving()
    {
        if (this.enemyCtrl.Animator == null) return;
        this.isMoving = !this.enemyCtrl.IsBusy && this.enemyCtrl.Agent.velocity.magnitude > 0.1f;
        this.enemyCtrl.Animator.SetBool("isMoving", this.isMoving);
    }

    protected virtual void OnReborn()
    {
        if (this.randomPath) this.enemyPath = null; // sinh lai tu pool -> chon duong moi
        this.isFinish = false;
        this.isChasing = false;
        this.lostTimer = 0f;
        this.currentPoint = null;
        this.target = null;
        this.pointDistance = Mathf.Infinity;
    }
}
