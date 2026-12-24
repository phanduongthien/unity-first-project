using System.Collections.Generic;
using UnityEngine;

// 1 qua cau lua: bay thang -> cham player / tuong / dat thi no (dame 1 lan) -> de lai vung dot (dame moi nua giay) -> an di cho lan sau.
// BossSkillFireball tu tao bang code, khong can gan tay.
public class BossFireball : MonoBehaviour
{
    public struct Data
    {
        public GameObject ballEffect, explosionEffect, burnEffect;
        public float speed, blastRadius, burnTime, burnRadius, hitVolume;
        public int damage, burnDamage;
        public AudioClip hitClip;

        public BossFireball Launch(Vector3 from, Vector3 direction)
        {
            BossFireball ball = GetFree();
            ball.Begin(this, from, direction);
            return ball;
        }
    }

    protected const float maxFlyTime = 3f;
    protected const float burnTick = 0.5f;
    protected static readonly Color burnColor = new Color(1f, 0.45f, 0.05f, 0.95f);
    protected static float nextBurnTime = 0f; // chung cho moi vung dot: dung giua 2 vung chong nhau chi mat mau 1 lan
    protected static readonly List<BossFireball> pool = new List<BossFireball>();

    protected Data data;
    protected Vector3 direction;
    protected float timer;
    protected float tickTimer;
    protected bool isBurning;
    protected BossVfx ballVfx;
    protected AoeRing ring; // vien vung dot, thu nho dan khi lua sap tat

    protected static BossFireball GetFree()
    {
        pool.RemoveAll(b => b == null); // load lai scene thi may qua cu da bi xoa
        foreach (BossFireball old in pool) if (!old.gameObject.activeSelf) return old;
        BossFireball ball = new GameObject("BossFireball").AddComponent<BossFireball>();
        pool.Add(ball);
        return ball;
    }

    protected virtual void Begin(Data newData, Vector3 from, Vector3 dir)
    {
        this.data = newData;
        this.direction = dir.normalized;
        this.timer = 0f;
        this.isBurning = false;
        transform.position = from;
        gameObject.SetActive(true);
        if (this.ring != null) this.ring.Hide();
        this.ballVfx = BossVfx.Play(newData.ballEffect, from, maxFlyTime + 0.5f, 0f, 1f);
    }

    protected virtual void FixedUpdate()
    {
        this.timer += Time.fixedDeltaTime;
        if (this.isBurning) this.Burning();
        else this.Flying();
    }

    protected virtual void Flying()
    {
        float step = this.data.speed * Time.fixedDeltaTime;
        if (this.FindHit(step, out Vector3 hitPoint) || this.timer >= maxFlyTime)
        {
            this.Explode(hitPoint);
            return;
        }
        transform.position += this.direction * step;
        if (this.ballVfx != null) this.ballVfx.transform.position = transform.position;
    }

    // Vat dau tien tren duong bay. Bo qua trigger va quai (ke ca chinh con boss)
    protected virtual bool FindHit(float step, out Vector3 point)
    {
        point = transform.position;
        float nearest = Mathf.Infinity;
        foreach (RaycastHit hit in Physics.SphereCastAll(transform.position, 0.35f, this.direction, step, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= nearest) continue;
            if (hit.collider.GetComponentInParent<EnemyCtrl>() != null) continue;
            nearest = hit.distance;
            // distance = 0: da cham san tu dau, Unity khong cho hit.point dung
            point = hit.distance > 0f ? hit.point : transform.position;
        }
        return nearest < Mathf.Infinity;
    }

    protected virtual void Explode(Vector3 point)
    {
        if (this.ballVfx != null) this.ballVfx.Stop(0.1f);
        this.ballVfx = null;

        Vector3 ground = BossSkill.GroundPoint(point);
        BossSkill.HitPlayer(ground, this.data.blastRadius, this.data.damage);
        BossSound.Play(this.data.hitClip, point, this.data.hitVolume, 2f, 0.15f);
        BossVfx.Play(this.data.explosionEffect, ground, 1f, 1f, this.data.blastRadius * 0.6f);

        // 1 dam lua o giua + 4 dam xung quanh cho phu kin vung dot
        BossVfx.Play(this.data.burnEffect, ground, this.data.burnTime - 0.5f, 1.5f, 0.5f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * this.data.burnRadius * 0.6f;
            BossVfx.Play(this.data.burnEffect, ground + offset, this.data.burnTime - 0.5f, 1.5f, 0.4f);
        }
        if (this.ring == null) this.ring = AoeRing.Create("AoeRing_Lua", burnColor);
        this.ring.Show(ground, this.data.burnRadius);

        transform.position = ground;
        this.isBurning = true;
        this.timer = 0f;
        this.tickTimer = burnTick;
    }

    protected virtual void Burning()
    {
        if (this.timer >= this.data.burnTime)
        {
            this.ring.Hide();
            gameObject.SetActive(false);
            return;
        }
        this.ring.SetProgress(1f - this.timer / this.data.burnTime);
        this.tickTimer -= Time.fixedDeltaTime;
        if (this.tickTimer > 0f) return;
        this.tickTimer = burnTick;
        if (Time.time < nextBurnTime) return;
        if (BossSkill.HitPlayer(transform.position, this.data.burnRadius, this.data.burnDamage))
            nextBurnTime = Time.time + burnTick * 0.9f;
    }
}
