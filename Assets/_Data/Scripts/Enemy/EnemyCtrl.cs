using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
public abstract class EnemyCtrl : PoolObj
{
    [SerializeField] protected Transform model;
    [SerializeField]protected NavMeshAgent agent;
    [SerializeField] protected Animator animator;
   public Animator Animator => animator;
    public NavMeshAgent Agent => agent;
    [SerializeField] protected TowerTagettable towerTagettable;
    public TowerTagettable TowerTagettable => towerTagettable;
    [SerializeField] protected DameReceiver enemyDameReceiver;
    public DameReceiver EnemyDameReceiver=>enemyDameReceiver;
    [SerializeField] protected EnemyAttack enemyAttack;
    public EnemyAttack EnemyAttack => enemyAttack;
    [SerializeField] protected EnemyStun enemyStun;
    public EnemyStun EnemyStun => enemyStun;
    [SerializeField] protected EnemyAttackJump enemyAttackJump;
    public EnemyAttackJump EnemyAttackJump => enemyAttackJump;

    // EnemySpawning nhan 2 so nay vao mau va dame. Quai thuong = 1, boss override
    public virtual float HpMultiplier => 1f;
    public virtual float DamageMultiplier => 1f;

    // Boss mat mau cang nhieu thi 3 so nay cang lon. Quai thuong luon = 1
    public virtual float AttackSpeed => 1f;   // toc do ra don: animation, luc gay dame, vong bao truoc
    public virtual float CooldownSpeed => 1f; // toc do hoi chieu
    public virtual float RageDamage => 1f;    // nhan vao dame

    // Dang ban lam don dac biet (nhay dap, gam...) -> EnemyMoving dung dieu khien
    public virtual bool IsBusy => this.enemyAttackJump != null && this.enemyAttackJump.IsJumping;

    // Boss override de tung skill. EnemyMoving goi khi dang duoi player, tra ve true = da bat dau ra chieu
    public virtual bool TryUseSkill(Vector3 playerPos, float distance)
    {
        return false;
    }

    protected HashSet<string> animParams; // nho san ten cac parameter, khoi hoi Animator moi frame

    public virtual bool HasAnimParam(string paramName)
    {
        if (this.animator == null || string.IsNullOrEmpty(paramName)) return false;
        if (this.animParams == null)
        {
            if (!this.animator.isInitialized) return false; // Animator chua san sang, lan sau hoi lai
            this.animParams = new HashSet<string>();
            foreach (AnimatorControllerParameter p in this.animator.parameters) this.animParams.Add(p.name);
        }
        return this.animParams.Contains(paramName);
    }

    // SetTrigger ma khong bao loi khi Animator chua co Trigger do
    public virtual bool PlayTrigger(string triggerName)
    {
        if (!this.HasAnimParam(triggerName)) return false;
        this.animator.SetTrigger(triggerName);
        return true;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadNavMeshAgent();
        this.LoadModel();
        this.LoadTowerTagettable();
        this.LoadAnimator();
        this.LoadEnemyDameReceiver();
        this.LoadEnemyAttack();
        this.LoadEnemyStun();
        this.LoadEnemyAttackJump();
    }
    // Tu gan don nhay dap. Animator chua co Trigger "isJump" thi quai khong nhay, choi nhu cu
    protected virtual void LoadEnemyAttackJump()
    {
        if (this.enemyAttackJump != null) return;
        this.enemyAttackJump = GetComponentInChildren<EnemyAttackJump>();
        if (this.enemyAttackJump == null) this.enemyAttackJump = gameObject.AddComponent<EnemyAttackJump>();
    }
    protected virtual void LoadEnemyStun()
    {
        if (this.enemyStun != null) return;
        this.enemyStun = GetComponentInChildren<EnemyStun>();
        if (this.enemyStun == null) this.enemyStun = gameObject.AddComponent<EnemyStun>();
    }
    // Quai nao chua co EnemyAttack thi tu gan vao, khoi phai keo tay cho tung con
    protected virtual void LoadEnemyAttack()
    {
        if (this.enemyAttack != null) return;
        this.enemyAttack = GetComponentInChildren<EnemyAttack>();
        if (this.enemyAttack == null) this.enemyAttack = gameObject.AddComponent<EnemyAttack>();
    }
    protected virtual void LoadEnemyDameReceiver()
    {
        if (this.enemyDameReceiver != null)
        {
            return;
        }
        this.enemyDameReceiver = GetComponentInChildren<DameReceiver>();
        Debug.Log(transform.name + " LoadEnemyDameReceiver", gameObject);
    }
    protected virtual void LoadNavMeshAgent()
    {
        if (agent != null)
        {
            return;
        }
        this.agent=GetComponent<NavMeshAgent>();
        this.agent.speed = 20f;
        this.agent.angularSpeed = 200f;
        this.agent.acceleration = 150f;
        Debug.Log(transform.name + " LoadNavMeshAgent", gameObject);
    }
    protected virtual void LoadModel()
    {
        if (model != null)
        {
            return;
        }
        this.model = transform.Find("Model");
        this.model.localPosition = new Vector3(0f,0f,0f);
        Debug.Log(transform.name + " LoadNavMeshAgent", gameObject);
    }
    protected virtual void LoadTowerTagettable()
    {
        if (this.towerTagettable != null)
        {
            return;
        }
        this.towerTagettable = transform.GetComponentInChildren<TowerTagettable>();
        if (this.towerTagettable == null)
        {
            Debug.LogError(transform.name + " không tìm thấy TowerTagettable", gameObject);
            return;
        }
        this.towerTagettable.transform.localPosition = new Vector3(0, 1.1f, 0);
        Debug.Log(transform.name + " LoadTowerTagettable", gameObject);
    }
    protected virtual void LoadAnimator()
    {
        if (this.animator != null)
        {
            return;
        }
        this.animator = this.model.GetComponent<Animator>();
        Debug.Log(transform.name + " LoadAnimator", gameObject);
    }
}

   
