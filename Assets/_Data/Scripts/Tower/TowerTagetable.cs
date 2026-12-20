using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(CapsuleCollider))]
public class TowerTagettable : SaiMonoBehaviour
{
    [SerializeField] protected CapsuleCollider capsuleCollider;
    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadCapsuleCollider();
    }
    protected virtual void LoadCapsuleCollider()
    {
        if (this.capsuleCollider == null)
        {
            this.capsuleCollider = GetComponent<CapsuleCollider>();
            this.capsuleCollider.radius = 0.5f;
        }
        // Luon la Trigger: collider nay chi de thap "thay" quai, khong duoc can duong/chan dan
        // (dat ngoai if, vi khi da keo collider vao roi thi code trong if khong chay nua)
        this.capsuleCollider.isTrigger = true;
    }
}
