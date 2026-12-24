using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(SphereCollider))]
public class EffectDameSender : DameEffectSender
{
    [SerializeField] protected SphereCollider sphereCollider;
    [SerializeField] protected EffectCtrl effectCtrl;
    [SerializeField] protected EffectSpawner effectSpawner;
    [SerializeField] protected EffectPrefabs effectPrefabs;
    protected bool isHit = false; // chan trung 2 collider cung 1 frame -> no 2 lan

    protected virtual void OnEnable()
    {
        this.isHit = false; // dan lay lai tu pool thi duoc trung lai
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadSphereCollider();
        this.LoadEffectCtrl();
        this.LoadEffectSpawner();
        this.LoadEffectPrefabs();
    }
    protected virtual void LoadEffectCtrl()
    {
        if (effectCtrl != null) return;
        this.effectCtrl = GetComponentInParent<EffectCtrl>();
    }
    protected virtual void LoadEffectSpawner()
    {
        if (this.effectSpawner != null) return;
        this.effectSpawner = GameObject.FindAnyObjectByType<EffectSpawner>();
    }
    protected virtual void LoadEffectPrefabs()
    {
        if (this.effectPrefabs != null) return;
        this.effectPrefabs = GameObject.FindAnyObjectByType<EffectPrefabs>();
    }
    protected virtual void LoadSphereCollider()
    {
        if (sphereCollider != null) return;
        this.sphereCollider = GetComponent<SphereCollider>();
        this.sphereCollider.radius = 0.05f;
        this.sphereCollider.isTrigger = true;
    }

    protected virtual bool IsHeavy()
    {
        return this.effectCtrl.GetName() == "ProjectTie3";
    }

    // ProjectTie1 = dan sung may cua thap -> he so sung may. Con lai la dan cua player -> gay x suc manh
    protected override float GetDamageMultiplier()
    {
        if (!PlayerUpgrades.HasInstance) return 1f;
        if (this.effectCtrl.GetName() == "ProjectTie1") return PlayerUpgrades.Instance.GunDamageMul;
        return PlayerUpgrades.Instance.PlayerDamageMul;
    }

    // dameReceiver = null khi dan trung san/vat ran khong co mau (xem DameEffectSender.IsEnvironment)
    protected override void OnHit(DameReceiver dameReceiver, Collider collider)
    {
        if (this.isHit) return;
        this.isHit = true;

        Vector3 hitPoint = this.GetHitPoint(collider);
        if (this.IsHeavy())
        {
            this.Explode(hitPoint, dameReceiver);   // no 1 lan, ban kinh 2
            EffectCtrl hit = this.SpawnHit(hitPoint);
            this.StartBurn(hit, hitPoint);          // vung dot 3 giay
        }
        else
        {
            this.SendDameLight(dameReceiver);       // LightAttack + sung may cua thap
            this.SpawnHit(hitPoint);
        }
        this.effectCtrl.Despawn.DoDespawn(); // despawn SAU khi da lay vi tri
    }

    // Diem dan cham vao be mat collider (ban vao dau thi ra o dau).
    // Dan bay nhanh nen luc trigger no da lot vao trong collider,
    // vi vay ban 1 tia nguoc ve phia sau roi ban toi de tim diem vao.
    protected virtual Vector3 GetHitPoint(Collider collider)
    {
        Vector3 dir = transform.forward;
        Vector3 start = transform.position - dir * 2f;
        if (collider.Raycast(new Ray(start, dir), out RaycastHit hitInfo, 4f))
        {
            return hitInfo.point;
        }
        // ClosestPoint chi chay voi Box/Sphere/Capsule va Mesh co tick Convex. Vach hang, nha la Mesh thuong
        // nen Unity bao warning va tra ve sai diem: dung hop bao quanh thay the
        if (collider is MeshCollider mesh && !mesh.convex) return collider.ClosestPointOnBounds(transform.position);
        return collider.ClosestPoint(transform.position);
    }

    protected virtual void StartBurn(EffectCtrl hit, Vector3 center)
    {
        if (hit == null) return;
        BurnZone burnZone = hit.GetComponent<BurnZone>();
        if (burnZone == null) burnZone = hit.gameObject.AddComponent<BurnZone>(); // tu gan, khoi lam tay
        burnZone.StartBurn(this.ScaleDamage(this.damageHeavyAttackMaintain), this.heavyRadius, this.damageHeavyAttackMaintainTime);

        // Hit3 phai song it nhat bang thoi gian dot roi moi ve pool
        if (hit.Despawn is EffectDespawn effectDespawn)
        {
            effectDespawn.SetTimeLife(this.damageHeavyAttackMaintainTime);
        }
    }

    // Moi loai dan -> mot hieu ung trung dich
    protected virtual string GetHitName()
    {
        switch (this.effectCtrl.GetName())
        {
            case "ProjectTie1": return "Hit1"; // sung may (thap)
            case "ProjectTie2": return "Hit2"; // LightAttack
            case "ProjectTie3": return "Hit3"; // HeavyAttack
        }
        return "";
    }

    protected virtual EffectCtrl SpawnHit(Vector3 hitPoint)
    {
        string hitName = this.GetHitName();
        if (hitName == "") return null;
        if (this.effectPrefabs == null || this.effectSpawner == null) return null;

        EffectCtrl hitPrefab = this.effectPrefabs.getByName(hitName);
        if (hitPrefab == null)
        {
            Debug.LogWarning("Khong co prefab ten '" + hitName + "' trong EffectPrefabs (nho gan HitCtrl)", gameObject);
            return null;
        }
        EffectCtrl newHit = this.effectSpawner.Spawn(hitPrefab, hitPoint);
        if (this.IsHeavy()) newHit.transform.rotation = Quaternion.identity; // vong dot nam phang
        else newHit.transform.forward = -transform.forward; // quay mat ve phia vien dan bay toi
        newHit.gameObject.SetActive(true);
        return newHit;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        // Chon vien dan trong Scene se thay vong tron ban kinh no/dot
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, this.heavyRadius);
    }
}
