using System.Collections.Generic;
using UnityEngine;

// Giu cac "khuon" boss (object con). Level boss thu 1 ra con dau trong list, thu 2 ra con thu 2...
// Khuon bi an luc vao game, EnemySpawning sinh ban sao ra de danh (giong EnemyPrefabs).
public class BossManager : SaiSingleton<BossManager>
{
    [SerializeField] protected List<BossCtrl> bosses = new List<BossCtrl>();

    // Boss dang song tren map, UIBossHp doc bien nay
    protected BossCtrl currentBoss;
    public BossCtrl CurrentBoss => currentBoss;

    protected override void Awake()
    {
        base.Awake();
        foreach (BossCtrl boss in this.bosses) if (boss != null) boss.gameObject.SetActive(false);
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadBosses();
    }

    protected virtual void LoadBosses()
    {
        this.bosses.RemoveAll(boss => boss == null);
        if (this.bosses.Count > 0) return;
        foreach (Transform child in transform)
        {
            BossCtrl boss = child.GetComponent<BossCtrl>();
            if (boss != null) this.bosses.Add(boss);
        }
    }

    // bossIndex: 0 = level boss dau tien. Nhieu level boss hon so boss thi lay con cuoi
    public virtual BossCtrl GetBoss(int bossIndex)
    {
        if (this.bosses.Count == 0 || bossIndex < 0) return null;
        return this.bosses[Mathf.Min(bossIndex, this.bosses.Count - 1)];
    }

    public virtual void SetCurrentBoss(BossCtrl boss)
    {
        this.currentBoss = boss;
    }
}
