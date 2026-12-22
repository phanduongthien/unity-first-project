using UnityEngine;

// Boss it bi choang: thoi gian ngan hon, khong bi day lui, choang xong thi "lon" mot luc.
// Khong co cai nay thi player ban heavy lien tuc la boss dung yen toi chet.
public class BossStun : EnemyStun
{
    [SerializeField] protected float durationMul = 0.35f;
    [SerializeField] protected float immuneTime = 6f; // sau moi lan choang, mien choang bao lau
    protected float nextStunTime = 0f;

    protected override void ResetValue()
    {
        base.ResetValue();
        this.animTrigger = "";
        this.knockbackDistance = 0f;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        this.nextStunTime = 0f;
    }

    public override void Stun(float duration, Vector3 fromPoint)
    {
        if (this.enemyCtrl.IsBusy || Time.time < this.nextStunTime) return; // dang nhay/gam thi khong choang
        float realDuration = duration * this.durationMul;
        this.nextStunTime = Time.time + realDuration + this.immuneTime;
        base.Stun(realDuration, fromPoint);
        this.knockbackLeft = 0f;
    }
}
