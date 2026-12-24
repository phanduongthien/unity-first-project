using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Nem cau lua lien tiep. throwTimes = nhung giay tay vung toi trong clip, phai khop voi animation.
// ballsPerThrow > 1: moi lan nem ra nhieu qua xoe hinh quat (boss cuoi).
public class BossSkillFireball : BossSkill
{
    [Header("Cau lua")]
    [SerializeField] protected GameObject ballEffect;
    [SerializeField] protected GameObject explosionEffect;
    [SerializeField] protected GameObject burnEffect;
    [SerializeField] protected Transform hand;          // de trong: model Humanoid tu tim tay phai, model khac thi bay ra tu truoc nguc
    [SerializeField] protected float[] throwTimes = { 0.6f, 1.3f, 2.2f };
    [SerializeField] protected int ballsPerThrow = 1;
    [SerializeField] protected float spreadAngle = 18f;
    [SerializeField] protected float ballSpeed = 15f;
    [SerializeField] protected float explosionRadius = 2.5f; // no: dame 1 lan

    [Header("Vung dot sau khi no")]
    [SerializeField] protected float burnDuration = 4f;
    [SerializeField] protected float burnAreaRadius = 2.5f;
    [SerializeField] protected float burnTickMul = 0.25f; // dame moi nua giay, nhan voi dame cau lua

    [Header("Am thanh luc no")]
    [SerializeField] protected AudioClip hitClip;
    [Range(0f, 1f)]
    [SerializeField] protected float hitVolume = 1f;

    protected override void ResetValue()
    {
        base.ResetValue();
        this.animTrigger = "isFireball";
        this.damageMul = 1f;
        this.castTime = 3.6f;
        this.minRange = 5f;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        BossSound.Preload(this.hitClip);
    }

    // Co tuong chan giua thi khong nem, vi cau lua se no vao tuong
    public override bool CanCast(Vector3 playerPos, float distance)
    {
        if (!base.CanCast(playerPos, distance)) return false;
        NavMeshAgent agent = this.enemyCtrl.Agent;
        return !NavMesh.Raycast(agent.nextPosition, GroundPoint(playerPos), out _, agent.areaMask);
    }

    protected override IEnumerator SkillRoutine()
    {
        int thrown = 0;
        for (float timer = 0f; timer < this.castTime; timer += this.StepTime)
        {
            yield return new WaitForFixedUpdate();
            if (this.IsDead()) yield break;

            PlayerDameReceiver player = GetAlivePlayer();
            if (player == null)
            {
                thrown = this.throwTimes.Length; // player chet: thoi nem
                continue;
            }
            if (thrown >= this.throwTimes.Length) continue;

            this.LookAt(player.transform.position);
            if (timer < this.throwTimes[thrown]) continue;
            this.Throw(player.transform.position);
            thrown++;
        }
    }

    protected virtual void Throw(Vector3 playerPos)
    {
        if (this.ballEffect == null) return;
        Vector3 from = this.GetThrowPoint();
        Vector3 dir = playerPos + Vector3.up * 0.8f - from;

        for (int i = 0; i < this.ballsPerThrow; i++)
        {
            float angle = (i - (this.ballsPerThrow - 1) * 0.5f) * this.spreadAngle;
            new BossFireball.Data
            {
                ballEffect = this.ballEffect, explosionEffect = this.explosionEffect, burnEffect = this.burnEffect,
                speed = this.ballSpeed * this.enemyCtrl.AttackSpeed,
                damage = this.Damage, blastRadius = this.explosionRadius,
                burnTime = this.burnDuration, burnRadius = this.burnAreaRadius,
                burnDamage = Mathf.Max(1, Mathf.RoundToInt(this.Damage * this.burnTickMul)),
                hitClip = this.hitClip, hitVolume = this.hitVolume,
            }.Launch(from, Quaternion.AngleAxis(angle, Vector3.up) * dir);
        }
    }

    protected virtual Vector3 GetThrowPoint()
    {
        Animator animator = this.enemyCtrl.Animator;
        if (this.hand == null && animator != null && animator.isHuman) this.hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (this.hand != null) return this.hand.position;
        Transform boss = this.enemyCtrl.transform;
        return boss.position + Vector3.up * 2f + boss.forward * 1.5f;
    }
}
