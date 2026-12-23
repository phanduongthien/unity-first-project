using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gan script nay vao Hit1, Hit2, Hit3 trong EffectPrefabs.
// Co EffectCtrl thi EffectPrefabs moi nhan ra no -> tu an luc Play va getByName tim duoc.
public class HitCtrl : EffectCtrl
{
    [SerializeField] protected float timeLife = 2f; // hieu ung no ton tai bao lau roi ve pool

    // Hit1, Hit2, Hit3 dung chung script nen lay ten theo GameObject.
    // Ban sao "Hit2_5" -> bo "_5" di de pool nhan ra la cung loai.
    public override string GetName()
    {
        string objName = gameObject.name;
        int index = objName.LastIndexOf('_');
        if (index > 0 && int.TryParse(objName.Substring(index + 1), out _))
        {
            return objName.Substring(0, index);
        }
        return objName;
    }

    protected override void LoadDespawn()
    {
        base.LoadDespawn();
        if (this.despawn != null) return;
        // Chua co object con "Despawn" thi tu tao, do phai lam tay cho tung Hit
        GameObject despawnObj = new GameObject("Despawn");
        despawnObj.transform.SetParent(transform, false);
        EffectDespawn effectDespawn = despawnObj.AddComponent<EffectDespawn>();
        effectDespawn.SetTimeLife(this.timeLife);
        this.despawn = effectDespawn;
    }
}
