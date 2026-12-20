using UnityEngine;

public class ItemDropDespawn : Despawn<ItemDropCtrl>
{
    // Khong cong do o day: DoDespawn cung chay khi het gio nam dat.
    // Cong do nam o ItemDropCtrl.PickUp() (chi chay khi nguoi choi cham vao).

    [Header("Thoi gian nam tren dat")]
    [SerializeField] protected float baseTimeLife = 16f;     // level 1: nam 16 giay
    [SerializeField] protected float timeLifePerLevel = 0.75f; // moi level bot 0.75 giay
    [SerializeField] protected float minTimeLife = 4f;       // it nhat van nam 4 giay

    // Moi lan lay ra tu pool (SetActive true) thi dat lai dong ho theo level hien tai.
    // Truoc day dong ho khong dat lai khi nhat som, nen lan rot sau do bien mat som hon.
    protected virtual void OnEnable()
    {
        int level = GameManager.HasInstance ? GameManager.Instance.Level : 1;
        this.SetTimeLife(this.GetTimeLife(level));
    }

    public virtual float GetTimeLife(int level)
    {
        return Mathf.Max(this.minTimeLife, this.baseTimeLife - this.timeLifePerLevel * (level - 1));
    }
}
