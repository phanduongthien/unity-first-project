using System.Collections.Generic;
using UnityEngine;

// Phat 1 prefab hieu ung (Particle System) roi tu tat va cat di dung lai, khong Instantiate/Destroy lien tuc.
// Can cai nay vi prefab cua cac goi asset thuong bat Looping: khong ai tat thi chay mai.
public class BossVfx : MonoBehaviour
{
    protected static readonly Dictionary<GameObject, List<BossVfx>> pools = new Dictionary<GameObject, List<BossVfx>>();

    protected ParticleSystem[] particles;
    protected Vector3 prefabScale;
    protected float playTimer;
    protected float fadeTime;
    protected bool isStopping;

    // playTime: phun bao lau. fadeTime: cho cac hat con lai tan het bao lau roi moi an
    public static BossVfx Play(GameObject prefab, Vector3 position, float playTime, float fadeTime, float scale)
    {
        if (prefab == null) return null;
        if (!pools.TryGetValue(prefab, out List<BossVfx> pool)) pools[prefab] = pool = new List<BossVfx>();
        pool.RemoveAll(v => v == null);

        BossVfx vfx = pool.Find(v => !v.gameObject.activeSelf);
        // Hieu ung bi mat hat con (script khac xoa) thi bo, tao cai moi
        if (vfx != null && System.Array.Exists(vfx.particles, p => p == null))
        {
            pool.Remove(vfx);
            Destroy(vfx.gameObject);
            vfx = null;
        }
        if (vfx == null)
        {
            GameObject obj = Instantiate(prefab);
            vfx = obj.AddComponent<BossVfx>();
            vfx.particles = obj.GetComponentsInChildren<ParticleSystem>(true);
            // Vai prefab (duong chem bay...) dat Stop Action = Destroy: phat xong tu xoa, lan sau lay ra dung lai la loi
            foreach (ParticleSystem p in vfx.particles)
            {
                ParticleSystem.MainModule main = p.main;
                main.stopAction = ParticleSystemStopAction.None;
            }
            vfx.prefabScale = prefab.transform.localScale;
            pool.Add(vfx);
        }
        vfx.transform.position = position;
        vfx.transform.localScale = vfx.prefabScale * scale;
        vfx.playTimer = playTime;
        vfx.fadeTime = fadeTime;
        vfx.isStopping = false;
        vfx.gameObject.SetActive(true);
        foreach (ParticleSystem p in vfx.particles)
        {
            p.Clear(false);
            p.Play(false);
        }
        return vfx;
    }

    public virtual void Stop(float newFadeTime)
    {
        if (this.isStopping) return;
        this.isStopping = true;
        this.fadeTime = newFadeTime;
        foreach (ParticleSystem p in this.particles) if (p != null) p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    protected virtual void Update()
    {
        if (!this.isStopping)
        {
            this.playTimer -= Time.deltaTime;
            if (this.playTimer <= 0f) this.Stop(this.fadeTime);
            return;
        }
        this.fadeTime -= Time.deltaTime;
        if (this.fadeTime <= 0f) gameObject.SetActive(false);
    }
}
