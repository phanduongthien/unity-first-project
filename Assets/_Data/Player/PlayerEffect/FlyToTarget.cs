using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlyToTarget : SaiMonoBehaviour
{
    protected Transform target;
    [SerializeField] protected float speed = 50f; 
   protected void Update()
    {
        this.Flying();
    }
    public virtual void SetTarget(Transform target)
    {
        this.target = target;
        transform.parent.LookAt(target);
    }
    public virtual void Flying()
    {
        if (this.target == null) return;
        // Di chuyen object cha (vien dan), khong phai object con FlyToTarget
        transform.parent.Translate(speed * Time.deltaTime * Vector3.forward);
    }
}
