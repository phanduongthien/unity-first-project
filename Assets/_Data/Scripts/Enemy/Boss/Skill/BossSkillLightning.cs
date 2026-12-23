using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Goi set: gio tay len troi, set danh lien tiep xuong cho player dang dung.
// Moi tia co vong tron bao truoc warnTime giay -> cu chay lien tuc la ne duoc.
public class BossSkillLightning : BossSkill
{
    [Header("Set")]
    [SerializeField] protected GameObject strikeEffect;
    [SerializeField] protected int strikeCount = 4;
    [SerializeField] protected float firstRingTime = 0.2f; // luc hien vong dau tien (tinh tu dau clip)
    [SerializeField] protected float interval = 0.45f;     // cach nhau giua 2 tia
    [SerializeField] protected float warnTime = 1f;        // vong hien bao lau thi set danh
    [SerializeField] protected float radius = 2f;
    [SerializeField] protected float scatter = 1.2f;       // tia thu 2 tro di lech ngau nhien quanh player
    [SerializeField] protected float effectHeight = 8f;    // tia set trong hieu ung dai 8m, ban tu tren xuong
    [SerializeField] protected Color ringColor = new Color(0.35f, 0.7f, 1f, 0.95f);

    protected readonly List<AoeRing> rings = new List<AoeRing>(); // moi tia 1 vong, dung lai cho lan sau
    protected readonly List<Vector3> points = new List<Vector3>();

    protected override void ResetValue()
    {
        base.ResetValue();
        this.animTrigger = "isLightning";
        this.minRange = 3f;
    }

    protected override IEnumerator SkillRoutine()
    {
        this.points.Clear();
        int struck = 0;
        float lastStrike = this.firstRingTime + this.interval * (this.strikeCount - 1) + this.warnTime;
        float duration = Mathf.Max(this.castTime, lastStrike + 0.1f);

        for (float timer = 0f; timer < duration; timer += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            if (this.IsDead()) yield break;

            PlayerDameReceiver player = GetAlivePlayer();
            if (player != null) this.LookAt(player.transform.position);

            // Toi gio thi dat them vong moi
            int index = this.points.Count;
            if (player != null && index < this.strikeCount && timer >= this.firstRingTime + this.interval * index)
                this.AddRing(index, player.transform.position);

            for (int i = struck; i < this.points.Count; i++)
            {
                float progress = (timer - this.firstRingTime - this.interval * i) / this.warnTime;
                if (progress < 1f)
                {
                    this.rings[i].SetProgress(progress);
                    continue;
                }
                this.Strike(i);
                struck = i + 1;
            }
        }
    }

    protected virtual void AddRing(int index, Vector3 playerPos)
    {
        if (index > 0)
        {
            Vector2 random = Random.insideUnitCircle * this.scatter;
            playerPos += new Vector3(random.x, 0f, random.y);
        }
        Vector3 point = GroundPoint(playerPos);
        this.points.Add(point);
        if (this.rings.Count <= index) this.rings.Add(AoeRing.Create("AoeRing_Set", this.ringColor));
        this.rings[index].Show(point, this.radius);
    }

    protected virtual void Strike(int index)
    {
        Vector3 point = this.points[index];
        this.rings[index].Hide();
        BossVfx.Play(this.strikeEffect, point + Vector3.up * this.effectHeight, 0.3f, 1.2f, 1f);
        HitPlayer(point, this.radius, this.Damage);
    }

    protected override void EndCast()
    {
        base.EndCast();
        foreach (AoeRing ring in this.rings) if (ring != null) ring.Hide();
    }

    protected virtual void OnDestroy()
    {
        foreach (AoeRing ring in this.rings) if (ring != null) Destroy(ring.gameObject);
    }
}
