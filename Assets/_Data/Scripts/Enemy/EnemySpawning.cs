using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Sinh quai theo dot (level).
// Moi level: so quai = baseCount + countPerLevel x level (L1: 9, L2: 12, L3: 15...).
// Giet het dot -> mo shop shopTime giay (hoac bam Danh tiep) -> len level -> dot moi dong hon, trau hon, danh dau hon.
public class EnemySpawning : EnemyManagerAbstract
{
    [SerializeField] protected float spawnSpeed = 0.5f;   // bao nhieu giay sinh 1 con
    [SerializeField] protected int maxSpawn = 70;         // toi da bao nhieu con CUNG LUC tren map
    [SerializeField] protected float spawnSpeedPerLevel = 0.1f;//level sau toc do spawn nhanh hon
    [Header("Cho sinh quai (toa do the gioi)")]
    [SerializeField] protected bool useSpawnPosition = true;   // tat di thi sinh tai vi tri object EnemySpawning
    [SerializeField] protected Vector3 spawnPosition = new Vector3(-7.5f, 0f, -86.2f);

    [SerializeField] protected Transform spawnPoint;           // co keo object vao day thi quai sinh tai object do (vd CuaHang/ChoRaQuai)
    [SerializeField] protected Vector2 spawnSpread = new Vector2(3f, 2f); // sinh lech ngang, lech doc toi da bao nhieu met cho khoi chong len nhau

    [Header("Dot quai theo level")]
    [SerializeField] protected int baseCount = 25;
    [SerializeField] protected int countPerLevel = 20;
    // Thoi gian mo shop sau khi xong level L = baseShopTime - shopTimePerLevel x (L - 1), it nhat minShopTime
    // (Doi ten bien moi de Unity lay so moi, khong giu so cu da luu trong scene)
    [SerializeField] protected float baseShopTime = 60f;
    [SerializeField] protected float shopTimePerLevel = 3f;
    [SerializeField] protected float minShopTime = 15f;

    [Header("Quai manh dan theo level")]
    [SerializeField] protected int baseHP = 25;
    [SerializeField] protected float hpPerLevel = 0.30f;      // +30% mau moi level
    [SerializeField] protected int baseDamage = 4;
    [SerializeField] protected float damagePerLevel = 0.2f;  // +20% dame moi level

    [Header("Dang chay (chi de xem)")]
    [SerializeField] protected int toSpawn = 0;           // con bao nhieu con chua sinh trong dot nay
    [SerializeField] protected bool bossPending = false;  // level boss: boss chua ra
    [SerializeField] protected bool isWaveRunning = false;
    [SerializeField] protected bool isShopTime = false;
    [SerializeField] protected float shopTimeLeft = 0f;

    public int ToSpawn => toSpawn;
    public int AliveCount => spawnEnemies.Count;
    public int RemainingEnemies => toSpawn + spawnEnemies.Count + (bossPending ? 1 : 0);
    public bool IsWaveRunning => isWaveRunning;
    public float ShopTimeLeft => shopTimeLeft;
    public int CurrentLevel => GameManager.HasInstance ? GameManager.Instance.Level : 1;

    protected List<EnemyCtrl> spawnEnemies = new List<EnemyCtrl>();

    protected override void Start()
    {
        base.Start();
        this.StartWave();
        Invoke(nameof(this.Spawning), this.spawnSpeed);
    }

    protected virtual void FixedUpdate()
    {
        this.RemoveDeadOne();
    }

    // Dem nguoc thoi gian shop, het gio thi tu danh tiep
    protected virtual void Update()
    {
        if (!this.isShopTime) return;
        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return;
        this.shopTimeLeft -= Time.deltaTime;
        if (this.shopTimeLeft <= 0f) this.StartNextWaveNow();
    }

    // Nut "Danh tiep" trong shop goi ham nay
    public virtual void StartNextWaveNow()
    {
        if (this.isWaveRunning) return;
        this.isShopTime = false;
        this.shopTimeLeft = 0f;
        this.StartWave();
    }

    public virtual int GetEnemyCount(int level)
    {
        return this.baseCount + this.countPerLevel * level;
    }

    // Level cang cao sinh cang nhanh: L1 = spawnSpeed, moi level bot spawnSpeedPerLevel giay (nhanh nhat 0.1 giay)
    public virtual float GetSpawnDelay(int level)
    {
        return Mathf.Max(0.1f, this.spawnSpeed - this.spawnSpeedPerLevel * (level - 1));
    }

    public virtual float GetShopTime(int clearedLevel)
    {
        return Mathf.Max(this.minShopTime, this.baseShopTime - this.shopTimePerLevel * (clearedLevel - 1));
    }

    public virtual Vector3 GetSpawnPosition()
    {
        if (this.spawnPoint != null) return this.spawnPoint.position;
        return this.useSpawnPosition ? this.spawnPosition : transform.position;
    }

    // Co cua hang thi rai quai ra quanh cho sinh, khong co thi giu nhu cu
    protected virtual Vector3 GetRandomSpawnPosition()
    {
        if (this.spawnPoint == null) return this.GetSpawnPosition();
        Vector3 offset = new Vector3(
            Random.Range(-this.spawnSpread.x, this.spawnSpread.x), 0f,
            Random.Range(-this.spawnSpread.y, this.spawnSpread.y));
        return this.spawnPoint.position + this.spawnPoint.rotation * offset;
    }

    // Ve qua cau do o cho sinh quai trong cua so Scene
    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(this.GetSpawnPosition(), 1.5f);
    }

    public virtual void StartWave()
    {
        int level = this.CurrentLevel;
        this.toSpawn = this.GetEnemyCount(level);
        this.isWaveRunning = true;

        if (GameManager.HasInstance)
        {
            bool isBoss = GameManager.Instance.IsBossLevel(level);
            this.bossPending = isBoss && this.GetBossPrefab(level) != null;
            if (isBoss && !this.bossPending) Debug.LogWarning("Level " + level + " la level boss nhung BossManager chua co boss nao", gameObject);
            GameManager.Instance.SetState(isBoss ? GameState.BossWave : GameState.Wave);
        }
        Debug.Log("Bat dau level " + level + ": " + this.toSpawn + " quai", gameObject);
    }

    protected virtual void Spawning()
    {
        Invoke(nameof(this.Spawning), this.GetSpawnDelay(this.CurrentLevel));
        this.RemoveDeadOne();

        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return;
        if (!this.isWaveRunning) return;

        // Level boss: boss ra dau tien
        if (this.bossPending)
        {
            this.SpawnBoss();
            return;
        }

        if (this.toSpawn <= 0)
        {
            // Da sinh du, cho giet het con cuoi cung
            if (this.spawnEnemies.Count == 0) this.WaveCleared();
            return;
        }

        if (this.spawnEnemies.Count >= this.maxSpawn) return;

        EnemyCtrl prefabs = this.enemyManagerCtrl.EnemyPrefabs.GetRandom();
        this.SpawnOne(prefabs);
        this.toSpawn--;
    }

    protected virtual EnemyCtrl SpawnOne(EnemyCtrl prefab)
    {
        EnemyCtrl newEnemy = this.enemyManagerCtrl.EnemySpawner.Spawn(prefab, this.GetRandomSpawnPosition());
        newEnemy.gameObject.SetActive(true);
        this.ApplyLevel(newEnemy, this.CurrentLevel);
        this.spawnEnemies.Add(newEnemy);
        return newEnemy;
    }

    protected virtual BossCtrl GetBossPrefab(int level)
    {
        if (!BossManager.HasInstance || !GameManager.HasInstance) return null;
        return BossManager.Instance.GetBoss(GameManager.Instance.GetBossIndex(level));
    }

    protected virtual void SpawnBoss()
    {
        this.bossPending = false;
        BossCtrl prefab = this.GetBossPrefab(this.CurrentLevel);
        if (prefab == null) return;
        BossCtrl boss = this.SpawnOne(prefab) as BossCtrl;
        BossManager.Instance.SetCurrentBoss(boss); // UIBossHp thay bien nay thi tu hien thanh mau
        Debug.Log("BOSS ra san: " + boss.BossName + ", mau " + boss.EnemyDameReceiver.MaxMP, boss.gameObject);
    }

    protected virtual void WaveCleared()
    {
        this.isWaveRunning = false;
        float shopTime = this.GetShopTime(this.CurrentLevel); // tinh theo level VUA danh xong, truoc khi NextLevel
        Debug.Log("Xong level " + this.CurrentLevel + ", mo shop " + shopTime + " giay", gameObject);
        if (GameManager.HasInstance)
        {
            GameManager.Instance.NextLevel();
            GameManager.Instance.SetState(GameState.Shop); // UIShop nghe su kien nay de tu mo
        }
        this.shopTimeLeft = shopTime;
        this.isShopTime = true;
    }

    // Quai lay tu pool co the con mau cua level truoc -> dat lai theo level hien tai
    protected virtual void ApplyLevel(EnemyCtrl enemy, int level)
    {
        int hp = Mathf.RoundToInt(this.baseHP * (1f + this.hpPerLevel * (level - 1)) * enemy.HpMultiplier);
        enemy.EnemyDameReceiver.SetMaxHP(hp);

        int damage = Mathf.RoundToInt(this.baseDamage * (1f + this.damagePerLevel * (level - 1)) * enemy.DamageMultiplier);
        if (enemy.EnemyAttack != null) enemy.EnemyAttack.SetDamage(damage);
    }

    protected virtual void RemoveDeadOne()
    {
        // Xoa khoi list: quai da chet HOAC da bi despawn (tat di, ve pool)
        this.spawnEnemies.RemoveAll(enemy =>
            enemy == null
            || !enemy.gameObject.activeInHierarchy
            || enemy.EnemyDameReceiver.IsDead());
    }
}
