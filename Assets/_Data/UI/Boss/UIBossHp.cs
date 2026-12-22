using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Thanh mau boss tren dau man hinh. Object con "ShowHide" chua Slider + chu ten boss.
// Tu hien khi co boss dang song, tu an khi boss chet.
public class UIBossHp : SliderHp
{
    [SerializeField] protected Transform showHide;
    [SerializeField] protected TextMeshProUGUI textName;
    protected BossCtrl shownBoss;

    protected override void Start()
    {
        base.Start();
        this.SetShow(false);
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.showHide == null) this.showHide = transform.Find("ShowHide");
        if (this.textName == null) this.textName = GetComponentInChildren<TextMeshProUGUI>(true);
    }

    // Slider nam trong ShowHide (co the dang tat) nen phai tim trong object con
    protected override void LoadSlider()
    {
        if (this.slider != null) return;
        this.slider = GetComponentInChildren<Slider>(true);
    }

    protected virtual BossCtrl GetBoss()
    {
        if (!BossManager.HasInstance) return null;
        BossCtrl boss = BossManager.Instance.CurrentBoss;
        if (boss == null || !boss.gameObject.activeInHierarchy || boss.EnemyDameReceiver.IdDead) return null;
        return boss;
    }

    protected override void UpdateSlider()
    {
        BossCtrl boss = this.GetBoss();
        if (boss != this.shownBoss)
        {
            this.shownBoss = boss;
            this.SetShow(boss != null);
            if (boss != null && this.textName != null) this.textName.text = boss.BossName;
        }
        if (boss != null) base.UpdateSlider();
    }

    protected override float GetValue()
    {
        DameReceiver receiver = this.shownBoss.EnemyDameReceiver;
        return (float)receiver.CurrentHP / (float)receiver.MaxMP;
    }

    protected virtual void SetShow(bool show)
    {
        if (this.showHide != null) this.showHide.gameObject.SetActive(show);
    }
}
