using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MuzzleEffect : SaiMonoBehaviour
{
    [SerializeField] protected MuzzleCode muzzle;
    [SerializeField] protected EffectSpawner spawner;

    protected virtual void OnEnable()
    {
        this.SpawnMuzzle();
    }

    protected virtual void SpawnMuzzle()
    {
        if (this.muzzle == MuzzleCode.NoMuzzle) return;
        EffectSpawner effectSpawner = GameObject.FindAnyObjectByType<EffectSpawner>();
        EffectPrefabs effectPrefabs = GameObject.FindAnyObjectByType<EffectPrefabs>();
        EffectCtrl prefab = effectPrefabs.getByName(this.muzzle.ToString());
        if (prefab == null) return;
        EffectCtrl newEffect = effectSpawner.Spawn(prefab, transform.position);
        newEffect.gameObject.SetActive(true);
    }
}