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

   
