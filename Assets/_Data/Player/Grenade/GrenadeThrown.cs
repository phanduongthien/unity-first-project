using UnityEngine;

// 1 qua luu dan dang bay. Tu tinh duong bay (khong dung Rigidbody) nen luon roi dung cho tam ngam.
// Het gio (tinh tu luc rut chot) moi no. Cham dat, tuong thi nay lai, trung quai thi roi xuong chan no.
public class GrenadeThrown : MonoBehaviour
{
    protected const float bounce = 0.35f;   // nay lai con bao nhieu phan toc do
    protected const float size = 0.06f;
    protected const float lightTime = 0.35f;

    protected GrenadeSO data;
    protected AttackSword attack;
    protected Transform model;
    protected Vector3 velocity;
    protected Vector3 position;       // cho dang dung o buoc vat ly nay
    protected Vector3 oldPosition;    // o buoc truoc, Update noi giua 2 cho nay cho muot
    protected float fuse;             // con bao nhieu giay thi no
    public float FuseLeft => Mathf.Max(0f, this.fuse);
    protected bool isEnemyHit = false;
    protected bool isResting = false;
    protected bool isExploded = false;
    public bool IsExploded => isExploded;
    protected Light flash;
    protected float lightTimer = 0f;

    public static GrenadeThrown Create(GrenadeSO data, ItemProfileSO profile, AttackSword attack, Vector3 from, Vector3 velocity, float fuse)
    {
        GrenadeThrown grenade = NewObject(data, attack, from);
        grenade.velocity = velocity;
        grenade.fuse = fuse;
        if (profile.handModel == null) return grenade;
        grenade.model = HandItem.CreateModel(profile, out Bounds bounds).transform;
        grenade.model.SetParent(grenade.transform, false);
        grenade.model.localPosition = -bounds.center; // xoay quanh giua qua, khong quanh day
        return grenade;
    }

    // Giu lau qua: no ngay tai cho
    public static void ExplodeAt(GrenadeSO data, AttackSword attack, Vector3 position)
    {
        NewObject(data, attack, position).Explode();
    }

    protected static GrenadeThrown NewObject(GrenadeSO data, AttackSword attack, Vector3 position)
    {
        GrenadeThrown grenade = new GameObject("Grenade_" + data.itemCode).AddComponent<GrenadeThrown>();
        grenade.data = data;
        grenade.attack = attack;
        grenade.position = grenade.oldPosition = position;
        grenade.transform.position = position;
        return grenade;
    }

    protected virtual void FixedUpdate()
    {
        if (this.isExploded) return;
        if (this.attack == null) // player bi xoa (doi scene)
        {
            Destroy(gameObject);
            return;
        }
        this.fuse -= Time.fixedDeltaTime;
        this.oldPosition = this.position;
        if (!this.isResting)
        {
            this.Fly();
            this.HitEnemy();
        }
        if (this.fuse <= 0f) this.Explode();
    }

    // Trung quai thi mat da, roi xuong gan do chu khong bay xuyen qua
    protected virtual void HitEnemy()
    {
        if (this.isEnemyHit) return;
        // FindEnemies do quanh diem cao hon 1m nen phai tru lai 1m
        if (this.attack.FindEnemies(this.position - Vector3.up, Vector3.forward, 0.35f, 360f).Count == 0) return;
        this.isEnemyHit = true;
        this.velocity = new Vector3(this.velocity.x * 0.15f, Mathf.Min(0f, this.velocity.y), this.velocity.z * 0.15f);
    }

    protected virtual void Fly()
    {
        // Cong them nua gia toc de duong bay khop voi cong thuc tinh van toc nem va tia ngam
        Vector3 move = this.velocity * Time.fixedDeltaTime + Physics.gravity * (0.5f * Time.fixedDeltaTime * Time.fixedDeltaTime);
        this.velocity += Physics.gravity * Time.fixedDeltaTime;
        float step = move.magnitude;
        if (step < 0.0001f) return;
        Vector3 direction = move / step;
        if (!FindHit(this.position, direction, step, false, out float distance, out Vector3 normal))
        {
            this.position += move;
            return;
        }
        this.position += direction * Mathf.Max(0f, distance - 0.01f);
        this.velocity = Vector3.Reflect(this.velocity, normal) * bounce;
        if (normal.y > 0.6f && this.velocity.magnitude < 1f) this.isResting = true;
    }

    protected static readonly RaycastHit[] hits = new RaycastHit[32]; // dung lai, tia ngam do moi frame nen khong tao rac

    // Vat can dau tien tren doan duong nay. hitEnemy: tinh ca quai la vat can (tia ngam can)
    public static bool FindHit(Vector3 from, Vector3 direction, float step, bool hitEnemy, out float distance, out Vector3 normal)
    {
        distance = Mathf.Infinity;
        normal = Vector3.up;
        QueryTriggerInteraction trigger = hitEnemy ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;
        int count = Physics.SphereCastNonAlloc(from, size, direction, hits, step, ~0, trigger);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.distance >= distance) continue;
            if (!SwordSkills.IsSolid(hit.collider) && !(hitEnemy && hit.collider.GetComponent<EnemyDameReceiver>() != null)) continue;
            distance = hit.distance;
            normal = hit.distance > 0f ? hit.normal : -direction; // dinh san vao tuong thi Unity khong cho normal dung
        }
        return distance < Mathf.Infinity;
    }

    protected virtual void Update()
    {
        if (this.isExploded)
        {
            this.lightTimer -= Time.deltaTime;
            this.flash.intensity = Mathf.Clamp01(this.lightTimer / lightTime) * 12f;
            if (this.lightTimer <= 0f) Destroy(gameObject);
            return;
        }
        transform.position = Vector3.Lerp(this.oldPosition, this.position, (Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        if (!this.isResting) transform.Rotate(Vector3.Cross(Vector3.up, this.velocity), 500f * Time.deltaTime, Space.World);
    }

    protected virtual void Explode()
    {
        this.isExploded = true;
        if (this.model != null) this.model.gameObject.SetActive(false);
        transform.position = this.position;

        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(this.position - Vector3.up, Vector3.forward, this.data.radius, 360f))
            this.Hit(enemy);

        Vector3 ground = SwordSkills.FindGround(this.position, 0.5f, 3f, out Vector3 found) ? found : this.position;
        BossVfx.Play(this.data.vfx, ground + Vector3.up * this.data.vfxHeight, this.data.vfxTime, 1.5f, this.data.vfxScale);
        BossSound.Play(this.data.sound, this.position, this.data.soundVolume, this.data.soundTime, this.data.soundStart);

        // Chop sang 1 cai
        this.flash = new GameObject("Flash").AddComponent<Light>();
        this.flash.transform.SetParent(transform, false);
        this.flash.transform.position = this.position + Vector3.up;
        this.flash.type = LightType.Point;
        this.flash.color = this.data.lightColor;
        this.flash.range = this.data.radius * 2.5f;
        this.flash.intensity = 12f;
        this.lightTimer = lightTime;
    }

    protected virtual void Hit(EnemyDameReceiver enemy)
    {
        // Cang xa tam no cang it dame, ra toi mep con mot nua
        float far = Mathf.Clamp01(Vector3.Distance(enemy.transform.position + Vector3.up, this.position) / this.data.radius);
        float power = PlayerUpgrades.HasInstance ? PlayerUpgrades.Instance.PowerMul : 1f;
        int damage = Mathf.RoundToInt(this.data.damage * Mathf.Lerp(1f, 0.5f, far) * power);
        if (damage > 0) enemy.Deduct(damage);
        if (this.data.stunTime <= 0f || enemy.IdDead || enemy.EnemyCtrl == null || enemy.EnemyCtrl.EnemyStun == null) return;
        enemy.EnemyCtrl.EnemyStun.Stun(this.data.stunTime, this.position); // boss tu giam thoi gian choang (BossStun)
    }
}
