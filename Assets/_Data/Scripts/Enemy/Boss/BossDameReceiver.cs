using UnityEngine;

// Mau cua boss: khong giat minh moi lan trung dan, con nua mau thi noi gian, chet roi nhieu do.
public class BossDameReceiver : EnemyDameReceiver
{
    [Header("Boss")]
    [Range(0f, 1f)]
    [SerializeField] protected float enrageAt = 0.5f; // con bao nhieu phan mau thi noi gian
    [SerializeField] protected int goldDrop = 30;
    [SerializeField] protected int wandDrop = 5;
    [SerializeField] protected int wandEnergyDrop = 5;

    protected override void ResetValue()
    {
        base.ResetValue();
        this.expReward = 40;
    }

    // Co y KHONG goi base.onHurt(): sung may ban lien tuc se lam boss giat mai, khong danh duoc
    protected override void onHurt()
    {
        if (this.currentHP > this.maxHP * this.enrageAt) return;
        BossCtrl boss = this.enemyCtrl as BossCtrl;
        if (boss != null) boss.Enrage();
    }

    protected override void RewardOnDead()
    {
        if (ItemsDropManager.HasInstance)
        {
            ItemsDropManager.Instance.Drop(ItemCode.Gold, this.goldDrop, transform.position);
            ItemsDropManager.Instance.Drop(ItemCode.Wand, this.wandDrop, transform.position);
            ItemsDropManager.Instance.Drop(ItemCode.WandEnergy, this.wandEnergyDrop, transform.position);
        }
        this.AddPlayerExp();
    }
}
