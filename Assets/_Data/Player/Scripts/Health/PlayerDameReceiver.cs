using UnityEngine;

// Mau cua player. Gan vao object Player (cung cho voi PlayerCtrl).
// Dan/phep cua chinh player goi Deduct -> khong mat mau. Chi quai danh (TakeEnemyHit) moi tru mau.
// Chet -> cho hoi sinh: 15 giay o level 1, moi level +5 giay, toi da 60 giay.
public class PlayerDameReceiver : DameReceiver
{
    [SerializeField] protected PlayerCtrl playerCtrl;

    [Header("Hoi sinh")]
    [SerializeField] protected float baseRespawnTime = 15f;
    [SerializeField] protected float respawnTimePerLevel = 5f;
    [SerializeField] protected float maxRespawnTime = 60f;
    [SerializeField] protected Transform respawnPoint;   // de trong thi hoi sinh o cho dung luc bat dau game

    protected Vector3 startPosition;
    protected Quaternion startRotation;
    protected float respawnTimer = 0f;
    public float RespawnTimer => respawnTimer;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadPlayerCtrl();
    }

    protected virtual void LoadPlayerCtrl()
    {
        if (this.playerCtrl != null) return;
        this.playerCtrl = GetComponentInParent<PlayerCtrl>();
    }

    protected override void ResetValue()
    {
        base.ResetValue();
        this.maxHP = 100;
        this.currentHP = 100;
    }

    protected override void Start()
    {
        base.Start();
        this.startPosition = this.playerCtrl.transform.position;
        this.startRotation = this.playerCtrl.transform.rotation;
    }

    protected virtual void Update()
    {
        if (!this.isDead) return;
        this.respawnTimer -= Time.deltaTime;
        if (this.respawnTimer <= 0f) this.Respawn();
    }

    // Chan dan/phep cua chinh minh
    public override int Deduct(int hp)
    {
        return this.currentHP;
    }

    // Quai goi ham nay khi danh trung player
    // Giap (mua bang Exp trong shop) giam bot dame, it nhat van mat 1 mau
    public virtual int TakeEnemyHit(int hp)
    {
        // Dang tung ulti kiem (chuot phai) thi bat tu. Luc con dang gong thi van an dame
        if (this.IsInUlti()) return this.currentHP;
        float armor = PlayerUpgrades.HasInstance ? PlayerUpgrades.Instance.ArmorReduce : 0f;
        int damage = Mathf.Max(1, Mathf.RoundToInt(hp * (1f - armor)));
        return base.Deduct(damage);
    }

    protected AttackSword attackSword;
    protected virtual bool IsInUlti()
    {
        // PlayerCtrl gan AttackSword vao luc chay nen tim khi can, tim thay roi thi giu lai
        if (this.attackSword == null) this.attackSword = this.playerCtrl.GetComponent<AttackSword>();
        return this.attackSword != null && this.attackSword.IsUlti;
    }

    public virtual float GetRespawnTime(int level)
    {
        return Mathf.Min(this.maxRespawnTime, this.baseRespawnTime + this.respawnTimePerLevel * (level - 1));
    }

    protected override void onDead()
    {
        base.onDead();
        int level = GameManager.HasInstance ? GameManager.Instance.Level : 1;
        this.respawnTimer = this.GetRespawnTime(level);
        Debug.Log("Player chet, hoi sinh sau " + this.respawnTimer + " giay", gameObject);
        this.playerCtrl.SetAlive(false);
    }

    // Shop "Hoi sinh tuc thi" (giai doan 4) cung goi ham nay
    public virtual void Respawn()
    {
        Vector3 pos = this.respawnPoint != null ? this.respawnPoint.position : this.startPosition;
        Quaternion rot = this.respawnPoint != null ? this.respawnPoint.rotation : this.startRotation;
        this.playerCtrl.Teleport(pos, rot);
        this.respawnTimer = 0f;
        this.OnReborn();
        this.playerCtrl.SetAlive(true);
        Debug.Log("Player hoi sinh", gameObject);
    }
}
