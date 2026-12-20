using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Lop goc gui dame cho dan phep (light / heavy).
// Dame de kieu int vi DameReceiver.Deduct(int hp) nhan so nguyen (mau dang la int).
[RequireComponent(typeof(Rigidbody))]
public class DameEffectSender : SaiMonoBehaviour
{
    [Header("Light")]
    [SerializeField] protected int damageLightAttack = 4;
    [Header("Heavy: no 1 lan + vung dot")]
    [SerializeField] protected int damageHeavyAttack = 12;          // dame no, 1 lan
    [SerializeField] protected float heavyRadius = 2f;              // ban kinh no va vung dot
    [SerializeField] protected int damageHeavyAttackMaintain = 3;   // dame dot moi giay
    [SerializeField] protected float damageHeavyAttackMaintainTime = 3f; // vung dot ton tai bao lau
    [SerializeField] protected Rigidbody rigidbody;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadRigidBody();
    }
    protected virtual void LoadRigidBody()
    {
        if (rigidbody != null) return;
        this.rigidbody = GetComponent<Rigidbody>();
        this.rigidbody.useGravity = false;
    }

    public virtual void OnTriggerEnter(Collider collider)
    {
        DameReceiver dameReceiver = collider.GetComponent<DameReceiver>();
        if (dameReceiver != null)
        {
            this.OnHit(dameReceiver, collider);
            return;
        }
        // Khong co DameReceiver (vd: san Ground) nhung la vat ran dung yen -> dan van no/dinh vao
        if (this.IsEnvironment(collider)) this.OnHit(null, collider);
    }

    // Vat ran cua map (san, tuong...): khong phai trigger, khong tu di chuyen bang vat ly.
    // Bo qua Player va do roi (co Rigidbody dong), bo qua hieu ung khac (Fire1/Fire2...).
    protected virtual bool IsEnvironment(Collider collider)
    {
        if (collider.isTrigger) return false;
        Rigidbody rb = collider.attachedRigidbody;
        if (rb != null && !rb.isKinematic) return false;
        if (collider.GetComponentInParent<EffectCtrl>() != null) return false;
        return true;
    }

    // Lop con (EffectDameSender) override de chon light hay heavy
    protected virtual void OnHit(DameReceiver dameReceiver, Collider collider)
    {
        this.SendDameLight(dameReceiver);
    }

    public virtual void SendDameLight(DameReceiver dameReceiver)
    {
        if (dameReceiver == null) return; // trung san/tuong thi khong co mau de tru
        dameReceiver.Deduct(this.ScaleDamage(this.damageLightAttack));
    }
    public virtual void SendDameHeavy(DameReceiver dameReceiver)
    {
        dameReceiver.Deduct(this.ScaleDamage(this.damageHeavyAttack));
    }

    // He so nang cap tu shop. Lop con (EffectDameSender) chon he so cua gay hay cua sung may
    protected virtual float GetDamageMultiplier()
    {
        return 1f;
    }

    // Dame goc x he so, lam tron, it nhat 1
    protected virtual int ScaleDamage(int damage)
    {
        return Mathf.Max(1, Mathf.RoundToInt(damage * this.GetDamageMultiplier()));
    }

    // No: moi DameReceiver trong ban kinh heavyRadius bi dame heavy DUNG 1 LAN
    protected virtual void Explode(Vector3 center, DameReceiver mainTarget)
    {
        HashSet<DameReceiver> receivers = FindReceiversInRadius(center, this.heavyRadius);
        if (mainTarget != null) receivers.Add(mainTarget); // con bi ban trung chac chan dinh
        foreach (DameReceiver receiver in receivers)
        {
            this.SendDameHeavy(receiver);
            this.StunEnemy(receiver, center);
        }
    }

    // Quai trung vu no heavy -> lui lai + choang. Thoi gian choang lay tu PlayerUpgrades (nang cap trong shop)
    protected virtual void StunEnemy(DameReceiver receiver, Vector3 center)
    {
        EnemyDameReceiver enemyReceiver = receiver as EnemyDameReceiver;
        if (enemyReceiver == null || enemyReceiver.EnemyCtrl == null) return; // nha, player, tuong... thi bo qua
        EnemyStun stun = enemyReceiver.EnemyCtrl.EnemyStun;
        if (stun == null) return;
        float duration = PlayerUpgrades.HasInstance ? PlayerUpgrades.Instance.StunDuration : 1f;
        stun.Stun(duration, center);
    }

    // Dung chung cho no va vung dot. HashSet de 1 con quai co nhieu collider cung chi tinh 1 lan
    public static HashSet<DameReceiver> FindReceiversInRadius(Vector3 center, float radius)
    {
        HashSet<DameReceiver> receivers = new HashSet<DameReceiver>();
        Collider[] colliders = Physics.OverlapSphere(center, radius);
        foreach (Collider col in colliders)
        {
            DameReceiver receiver = col.GetComponent<DameReceiver>();
            if (receiver != null) receivers.Add(receiver);
        }
        return receivers;
    }
}
