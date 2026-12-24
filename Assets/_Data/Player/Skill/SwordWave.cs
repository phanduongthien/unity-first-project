using UnityEngine;

// Skill X: duong chem bay toi dich, trung (hoac bay het tam, dung tuong) thi mo ra vung chem gay dame lien tuc.
// La object rieng, nen player chem xong la di duoc ngay, vung chem van tu chay.
public class SwordWave : MonoBehaviour
{
    [System.Serializable]
    public class Config
    {
        [Header("Duong bay")]
        public float speed = 22f;
        public float range = 22f;
        public float hitRadius = 1.3f;
        public float aimAngle = 12f;     // dich lech tam ngam khong qua so do nay thi duong chem tu lai theo
        public float turnSpeed = 150f;   // lai nhanh co nao (do/giay)
        public float hitDamage = 1.2f;   // cac so dame deu nhan voi dame cua kiem
        [Header("Vung chem")]
        public float zoneRadius = 3f;
        public float zoneTime = 2f;
        public float tickTime = 0.4f;
        public float tickDamage = 0.5f;
    }

    protected AttackSword attack;
    protected SwordSO sword;
    protected Config config;
    protected BossVfx vfx;
    protected EnemyDameReceiver target;
    protected Vector3 direction;
    protected float flown = 0f;
    protected bool isZone = false;
    protected float zoneTimer = 0f;
    protected float tickTimer = 0f;
    protected int tickCount = 0;

    protected static readonly Quaternion upright = Quaternion.Euler(0f, 0f, 90f); // dung vet chem doc len, sat dat

    public static void Create(AttackSword attack, SwordSO sword, Config config, Vector3 position, Vector3 direction)
    {
        SwordWave wave = new GameObject("SwordWave").AddComponent<SwordWave>();
        wave.attack = attack;
        wave.sword = sword;
        wave.config = config;
        wave.transform.position = position;
        wave.direction = direction;
        wave.target = wave.FindTarget();
        wave.vfx = attack.SpawnVfx(sword, sword.waveVfx, wave.transform.position, Quaternion.LookRotation(direction) * upright, sword.vfxScale, 10f);
    }

    protected virtual void FixedUpdate()
    {
        if (this.attack == null) // player bi xoa (doi scene)
        {
            Destroy(gameObject);
            return;
        }
        if (this.isZone) this.Zone();
        else this.Fly();
    }

    // Con quai gan tam ngam nhat, tinh ca do cao
    protected virtual EnemyDameReceiver FindTarget()
    {
        EnemyDameReceiver best = null;
        float bestAngle = this.config.aimAngle;
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(transform.position, this.direction, this.config.range, 360f))
        {
            float angle = Vector3.Angle(this.direction, enemy.transform.position + Vector3.up - transform.position);
            if (angle >= bestAngle) continue;
            bestAngle = angle;
            best = enemy;
        }
        return best;
    }

    protected virtual void Fly()
    {
        float step = this.config.speed * Time.fixedDeltaTime;
        this.Aim();

        if (SwordSkills.HitWall(transform.position, this.direction, 0.2f, step, out float distance))
        {
            transform.position += this.direction * distance;
            this.OpenZone();
            return;
        }
        transform.position += this.direction * step;
        this.flown += step;
        // Bay thang theo tam ngam. Cam xuong dat thi mo vung chem ngay cho do
        if (this.direction.y < 0f && SwordSkills.FindGround(transform.position, 1f, 0.4f, out _))
        {
            this.OpenZone();
            return;
        }

        // Thanh ngang 1 frame co the lon hon con quai nen FindEnemies lay ca hinh cau, khong sot
        bool isHit = false;
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(transform.position - Vector3.up, this.direction, this.config.hitRadius, 360f))
        {
            this.attack.Hit(this.sword, enemy, this.config.hitDamage);
            isHit = true;
        }
        if (isHit || this.flown >= this.config.range) this.OpenZone();
    }

    protected virtual void Aim()
    {
        if (this.target == null || this.target.IdDead || !this.target.gameObject.activeInHierarchy) return;
        Vector3 toTarget = this.target.transform.position + Vector3.up - transform.position;
        if (toTarget.sqrMagnitude < 0.01f) return;
        this.direction = Vector3.RotateTowards(this.direction, toTarget.normalized, this.config.turnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
    }

    // Hinh anh di chuyen moi frame cho muot, vat ly thi 50 lan/giay
    protected virtual void Update()
    {
        if (this.vfx == null || this.isZone) return;
        this.vfx.transform.position = Vector3.MoveTowards(this.vfx.transform.position, transform.position + this.direction * 0.3f, this.config.speed * 1.2f * Time.deltaTime);
        this.vfx.transform.rotation = Quaternion.LookRotation(this.direction) * upright;
    }

    protected virtual void OpenZone()
    {
        this.isZone = true;
        this.zoneTimer = this.config.zoneTime;
        this.tickTimer = 0f;
        if (this.vfx != null) this.vfx.Stop(0.8f);
        // Gan dat thi vung chem nam tren dat, trung quai dang o tren cao thi vung chem o luon tren do
        if (SwordSkills.FindGround(transform.position, 1f, 2.5f, out Vector3 ground)) transform.position = ground;
        else transform.position -= Vector3.up;
        this.attack.SpawnVfx(this.sword, this.sword.impactVfx, transform.position + Vector3.up, Quaternion.identity, this.sword.vfxScale);
    }

    protected virtual void Zone()
    {
        this.zoneTimer -= Time.fixedDeltaTime;
        this.tickTimer -= Time.fixedDeltaTime;
        if (this.zoneTimer <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        if (this.tickTimer > 0f) return;
        this.tickTimer += this.config.tickTime;

        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(transform.position, Vector3.forward, this.config.zoneRadius, 360f))
            this.attack.Hit(this.sword, enemy, this.config.tickDamage);

        // Xen ke: 1 lan nhieu vet chem ca vung, 1 lan vai vet le o cho ngau nhien
        float scale = this.sword.vfxScale;
        if (this.tickCount % 2 == 0)
            this.attack.SpawnVfx(this.sword, this.sword.multiSlashVfx, transform.position + Vector3.up * 0.05f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), scale);
        for (int i = 0; i < 2; i++)
        {
            Vector2 offset = Random.insideUnitCircle * this.config.zoneRadius * 0.6f;
            this.attack.SpawnVfx(this.sword, this.sword.slashVfx, transform.position + new Vector3(offset.x, 1f, offset.y), SwordSkills.RandomSlash(), scale);
        }
        this.attack.PlaySlashSound(this.sword, transform.position);
        this.tickCount++;
    }

    protected virtual void OnDestroy()
    {
        if (this.vfx != null) this.vfx.Stop(0.5f);
    }
}
