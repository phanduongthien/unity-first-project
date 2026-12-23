using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class EffectFlyAbstract : EffectCtrl
{
    [SerializeField]protected FlyToTarget flyToTarget;
    public FlyToTarget FlyToTarget => flyToTarget;
    protected override void LoadComponents()
    {
      base.LoadComponents();
        this.LoadFlyToTarget();
    }
    protected virtual void LoadFlyToTarget()
    {
        if (flyToTarget != null)
        {
            return;
        }
        this.flyToTarget = GetComponentInChildren<FlyToTarget>();
    }
}
