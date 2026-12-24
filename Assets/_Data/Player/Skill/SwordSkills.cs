using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// 4 skill khi cam kiem. PlayerCtrl tu gan script nay vao Player.
// Z: luot, giu du lau thi luot xa va de lai vet chem. X: duong chem bay -> vung chem.
// C: luot toi, keo ca nhom quai len troi roi lao cheo xuong phia truoc. V: luot zic zac gom quai, cuoi duong no set lua + hat tung.
public class SwordSkills : SaiMonoBehaviour
{
    [System.Serializable]
    public class Skill
    {
        public string name;
        public float cooldown;
        [HideInInspector] public float timer; // con bao nhieu giay moi dung lai duoc
        [HideInInspector] public float used;  // lan vua roi phai cho bao lau (Z luot ngan thi cho it hon)
        public Skill(string name, float cooldown)
        {
            this.name = name;
            this.cooldown = cooldown;
        }
    }
    public const int dash = 0, wave = 1, lift = 2, storm = 3;

    [SerializeField] protected PlayerCtrl playerCtrl;
    [SerializeField] protected AttackSword attack;

    [Header("Hoi chieu: Z, X, C, V")]
    [SerializeField] protected Skill[] skills = { new Skill("Luot chem", 4f), new Skill("Chem bay", 6f), new Skill("Keo dap", 9f), new Skill("Zic zac", 14f) };

    [Header("Z - luot. Cac so dame deu nhan voi dame cua kiem")]
    [SerializeField] protected float holdTime = 0.6f;       // giu bao lau thi thanh luot dai
    [SerializeField] protected float shortCooldown = 2f;
    [SerializeField] protected float shortDistance = 4f;
    [SerializeField] protected float shortDamage = 0.6f;
    [SerializeField] protected float longDistance = 9f;
    [SerializeField] protected float longDamage = 0.9f;     // moi vet chem
    [SerializeField] protected int maxMarkHits = 3;         // 1 con quai an toi da may vet
    [SerializeField] protected float markGap = 1.5f;        // bao nhieu met 1 vet
    [SerializeField] protected float markRadius = 1.9f;
    [SerializeField] protected float dashSpeed = 24f;

    [Header("X - chem bay")]
    [SerializeField] protected SwordWave.Config waveConfig = new SwordWave.Config();

    [Header("C - keo len troi roi dap")]
    [SerializeField] protected float liftRange = 9f;        // tim dich trong tam nay
    [SerializeField] protected float grabRadius = 4f;
    [SerializeField] protected float liftHeight = 4.5f;     // quai bi keo len cao bao nhieu met
    [SerializeField] protected float clipJump = 1.2f;       // clip c-combo tu nhay san 1.2m, player chi can bay them phan con lai
    [SerializeField] protected float riseDuration = 0.2f;   // bay len mat bao nhieu giay
    [SerializeField] protected float hangDuration = 0.12f;  // dung tren khong bao nhieu giay roi dap luon
    [SerializeField] protected float diveDuration = 0.2f;   // lao xuong mat bao nhieu giay
    [SerializeField] protected float diveDistance = 5f;     // dap xuong cach cho cu bao nhieu met ve phia truoc
    [SerializeField] protected float grabDamage = 0.5f;
    [SerializeField] protected float slamRadius = 5f;
    [SerializeField] protected float slamDamage = 3f;

    [Header("V - zic zac")]
    [SerializeField] protected float stormLength = 16f;     // tien len bao xa
    [SerializeField] protected float stormWidth = 3.5f;       // lang sang moi ben bao xa
    [SerializeField] protected int stormTurns = 6;
    [SerializeField] protected float stormSpeed = 42f;
    [SerializeField] protected float gatherRadius = 3.5f;
    [SerializeField] protected float stormDamage = 0.8f;    // luot qua
    [SerializeField] protected float blastRadius = 6f;
    [SerializeField] protected float blastDamage = 4f;
    [SerializeField] protected float launchHeight = 3.5f;

    protected Rigidbody body;
    protected Collider bodyCollider;
    protected bool isRunning = false;
    protected bool isGhost = false;       // dang luot: di xuyen qua quai
    protected Vector3 planned;            // cho player phai dung o buoc vat ly toi
    protected Quaternion facing;          // than nguoi chi xoay ngang
    protected Vector3 aim;                // huong camera, co ca len xuong
    protected bool isHolding = false;
    protected float holdTimer = 0f;

    public int Count => this.skills.Length;
    public Skill GetSkill(int index) => this.skills[index];
    public float HoldPercent => this.isHolding ? Mathf.Clamp01(this.holdTimer / this.holdTime) : 0f;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.playerCtrl == null) this.playerCtrl = GetComponentInParent<PlayerCtrl>();
        if (this.attack == null) this.attack = GetComponent<AttackSword>();
        if (this.body == null) this.body = GetComponent<Rigidbody>();
        if (this.bodyCollider == null) this.bodyCollider = GetComponent<Collider>();
    }

    protected override void Start()
    {
        base.Start();
        UISwordSkills.Create(this);
    }

    protected virtual void Update()
    {
        foreach (Skill skill in this.skills) if (skill.timer > 0f) skill.timer -= Time.deltaTime;

        if (this.playerCtrl.IsDead || this.attack.Sword == null)
        {
            this.Cancel();
            return;
        }
        if (this.isRunning || !InputHotkeys.HasInstance || !InputManager.HasInstance) return;
        if (InputManager.Instance.IsUIOpen())
        {
            this.isHolding = false;
            return;
        }
        this.HoldDash();
        if (this.isHolding) return;
        if (this.IsPressed(wave)) this.Run(wave, this.WaveRoutine());
        else if (this.IsPressed(lift)) this.Run(lift, this.LiftRoutine());
        else if (this.IsPressed(storm)) this.Run(storm, this.StormRoutine());
    }

    protected virtual bool IsPressed(int index)
    {
        return InputHotkeys.Instance.IsSkillDown(index) && this.CanUse(index);
    }

    protected virtual bool CanUse(int index)
    {
        return this.skills[index].timer <= 0f && this.attack.CanUseSkill; // dang nhay van dung duoc
    }

    // Z: bam xuong thi dem gio, tha ra moi luot
    protected virtual void HoldDash()
    {
        if (!this.isHolding)
        {
            if (!this.IsPressed(dash)) return;
            this.isHolding = true;
            this.holdTimer = 0f;
        }
        if (InputHotkeys.Instance.IsSkillHeld(dash))
        {
            this.holdTimer += Time.deltaTime;
            return;
        }
        this.isHolding = false;
        if (!this.CanUse(dash)) return;
        bool isLong = this.holdTimer >= this.holdTime;
        this.Run(dash, this.DashRoutine(isLong));
        if (!isLong) this.skills[dash].timer = this.skills[dash].used = this.shortCooldown;
    }

    // ================= Chay 1 skill =================

    protected virtual void Run(int index, IEnumerator routine)
    {
        this.skills[index].timer = this.skills[index].used = this.skills[index].cooldown;
        this.isRunning = true;
        this.planned = this.body.position;
        this.facing = this.attack.GetCameraRotation(); // skill luon ra theo huong camera
        this.aim = this.GetDashDirection();
        this.attack.BeginSkill();
        StartCoroutine(this.RunRoutine(routine));
    }

    // Tu chay tung buoc cua skill (thay vi dua cho Unity) de bat duoc loi:
    // skill co loi giua chung thi van mo khoa, player khong bi dung hinh mai
    protected virtual IEnumerator RunRoutine(IEnumerator routine)
    {
        Stack<IEnumerator> stack = new Stack<IEnumerator>(); // skill goi buoc con (Dash, Wait) thi xep chong len
        stack.Push(routine);
        while (stack.Count > 0)
        {
            bool hasNext;
            try
            {
                hasNext = stack.Peek().MoveNext();
            }
            catch (Exception e)
            {
                Debug.LogException(e, gameObject);
                break;
            }
            if (!hasNext)
            {
                stack.Pop();
                continue;
            }
            object step = stack.Peek().Current;
            if (step is IEnumerator child) stack.Push(child);
            else yield return step;
        }
        this.Finish();
    }

    protected virtual void Finish()
    {
        if (!this.isRunning) return;
        this.isRunning = false;
        this.SetGhost(false);
        if (this.body != null && !this.body.isKinematic) this.body.velocity = Vector3.zero;
        if (this.attack != null) this.attack.EndSkill();
    }

    // Chet hoac bi tat giua chung: tra lai collider, mo khoa di chuyen. Quai dang bi keo se tu roi xuong
    protected virtual void Cancel()
    {
        this.isHolding = false;
        if (!this.isRunning) return;
        StopAllCoroutines();
        this.Finish();
    }

    protected virtual void OnDisable()
    {
        this.Cancel();
    }

    protected virtual void SetGhost(bool ghost)
    {
        if (this.isGhost == ghost || this.bodyCollider == null) return;
        this.isGhost = ghost;
        this.bodyCollider.isTrigger = ghost; // trigger khong bi quai chan, tuong thi HitWall tu kiem tra
    }

    // Skill chi doi "planned" va "facing", con day Rigidbody thi lam o mot cho nay
    protected virtual void FixedUpdate()
    {
        if (!this.isRunning || this.body.isKinematic) return;
        this.playerCtrl.ThirdPersonController.isJumping = false; // bam Space giua skill thi bo qua
        transform.rotation = this.facing;
        Vector3 velocity = (this.planned - this.body.position) / Time.fixedDeltaTime;
        this.body.velocity = Vector3.ClampMagnitude(velocity, 60f);
    }

    protected Vector3 Forward => this.facing * Vector3.forward;

    // ================= Luot =================

    // Dung duoi dat ma nhin ngang hoac nhin xuong thi luot sat dat. Nhin len, hoac dang o tren khong, thi luot dung huong camera
    protected virtual Vector3 GetDashDirection()
    {
        if (Camera.main == null) return this.Forward;
        Vector3 direction = Camera.main.transform.forward;
        bool isOnGround = FindGround(this.body.position, 0.5f, 0.3f, out _);
        return isOnGround && direction.y < Mathf.Sin(5f * Mathf.Deg2Rad) ? this.Forward : direction;
    }

    // Diem ma tam ngam giua man hinh dang chi vao. Camera nam sau lung player nen phai bo qua vat o giua camera va player
    public virtual Vector3 GetAimPoint(Vector3 from)
    {
        if (Camera.main == null) return from + this.Forward * 60f;
        Transform cam = Camera.main.transform;
        float minDistance = Vector3.Dot(from - cam.position, cam.forward) + 0.5f;
        float best = 100f;
        foreach (RaycastHit hit in Physics.RaycastAll(cam.position, cam.forward, 100f, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit.distance < minDistance || hit.distance >= best) continue;
            if (hit.collider.GetComponent<EnemyDameReceiver>() == null && !IsSolid(hit.collider)) continue;
            best = hit.distance;
        }
        return cam.position + cam.forward * best;
    }

    // Luot thang 1 doan, bay len troi cung duoc. Gap tuong hoac ra khoi ban do thi dung. onStep goi sau moi buoc
    protected virtual IEnumerator Dash(Vector3 direction, float distance, float speed, Action onStep)
    {
        this.SetGhost(true);
        float left = distance;
        while (left > 0.01f)
        {
            float step = Mathf.Min(left, speed * Time.fixedDeltaTime);
            left -= step;
            bool isBlocked = HitWall(this.planned + Vector3.up * 0.9f, direction, 0.25f, step + 0.3f, out float free);
            if (isBlocked) step = Mathf.Min(step, Mathf.Max(0f, free - 0.3f));
            Vector3 next = this.planned + direction * step;
            if (!FindGround(next, 1.2f, 60f, out Vector3 ground)) isBlocked = true; // phia duoi khong co gi, luot tiep la roi khoi ban do
            else
            {
                bool isWalking = direction.y == 0f && next.y - ground.y < 0.6f; // luot sat dat thi bam theo doc
                this.planned = isWalking || next.y < ground.y ? ground : next;
                // Lao xuong cham dat thi luot tiep tren mat dat, khong dung lai
                if (direction.y < 0f && next.y <= ground.y)
                {
                    Vector3 flat = new Vector3(direction.x, 0f, direction.z);
                    if (flat.sqrMagnitude < 0.01f) isBlocked = true; // nhin thang xuong chan
                    else direction = flat.normalized;
                }
            }
            if (onStep != null) onStep();
            yield return new WaitForFixedUpdate();
            if (isBlocked) break;
        }
        yield return new WaitForFixedUpdate(); // cho than nguoi toi dung cho da tinh
    }

    protected virtual IEnumerator Wait(float time)
    {
        for (float t = 0f; t < time; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
    }

    // ================= Z =================

    protected virtual IEnumerator DashRoutine(bool isLong)
    {
        SwordSO sword = this.attack.Sword;
        Dictionary<EnemyDameReceiver, int> hits = new Dictionary<EnemyDameReceiver, int>();
        float distance = isLong ? this.longDistance : this.shortDistance;
        float damage = isLong ? this.longDamage : this.shortDamage;
        int maxHits = isLong ? this.maxMarkHits : 1;
        float gap = isLong ? this.markGap : this.shortDistance * 0.45f;
        Vector3 lastMark = this.planned;
        this.attack.PlaySkillState("Slash2", 1.13f, 0.3f, 0.9f);

        yield return this.Dash(this.aim, distance, this.dashSpeed, () =>
        {
            if (Vector3.Distance(this.planned, lastMark) < gap) return;
            lastMark = this.planned;
            this.Mark(sword, lastMark, damage, maxHits, hits);
        });
        this.SetGhost(false);
        yield return this.Wait(isLong ? 0.25f : 0.12f);
    }

    // 1 vet chem de lai tren duong luot
    protected virtual void Mark(SwordSO sword, Vector3 position, float damage, int maxHits, Dictionary<EnemyDameReceiver, int> hits)
    {
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(position, this.Forward, this.markRadius, 360f))
        {
            hits.TryGetValue(enemy, out int count);
            if (count >= maxHits) continue;
            hits[enemy] = count + 1;
            this.attack.Hit(sword, enemy, damage);
        }
        this.attack.SpawnVfx(sword, sword.slashVfx, position + Vector3.up * 1.1f, RandomSlash(), sword.vfxScale);
        this.attack.PlaySlashSound(sword, position);
    }

    // ================= X =================

    protected virtual IEnumerator WaveRoutine()
    {
        SwordSO sword = this.attack.Sword;
        this.attack.PlaySkillState("UltiHalf", 2.17f, 0.5f, 1.2f);
        yield return this.Wait(0.2f); // giay 0.72 cua clip: kiem vung toi truoc mat
        this.facing = this.attack.GetCameraRotation();
        Vector3 chest = this.planned + Vector3.up * 1.1f;
        Vector3 direction = (this.GetAimPoint(chest) - chest).normalized;
        Vector3 position = chest + direction * 1.2f;
        this.attack.SpawnVfx(sword, sword.slashVfx, this.planned + this.facing * new Vector3(0.19f, 1.17f, 0.45f),
            this.facing * Quaternion.Euler(23.8f, 25.7f, -56f), sword.vfxScale);
        this.attack.PlaySlashSound(sword, position);
        SwordWave.Create(this.attack, sword, this.waveConfig, position, direction);
        yield return this.Wait(0.35f);
    }

    // ================= C =================

    protected virtual IEnumerator LiftRoutine()
    {
        SwordSO sword = this.attack.Sword;
        // Clip "c-combo": 0 - 0.5s chay da, 0.6s chem hat len, 1s o tren cao, 1.6s dap xuong
        const float clipLength = 2.67f, riseTime = 0.6f, peakTime = 1.05f, slamStart = 1.35f, slamTime = 1.6f, endTime = 2f;
        bool hasClip = this.attack.HasState("SkillC");

        // 1. Luot toi con gan nhat trong tam nhin, khong co ai thi luot toi truoc 1 doan
        float distance = 4f;
        Vector3 direction = this.aim;
        EnemyDameReceiver target = FindNearest(this.attack, this.planned, this.Forward, this.liftRange, 100f);
        if (target != null)
        {
            Vector3 toTarget = target.transform.position - this.planned;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f) this.facing = Quaternion.LookRotation(toTarget);
            // Dung cach dich 1.6m. Dang o tren cao thi lao cheo xuong ngang cho dich dung
            Vector3 path = target.transform.position - this.Forward * Mathf.Min(1.6f, toTarget.magnitude) - this.planned;
            if (Mathf.Abs(path.y) < 0.6f) path.y = 0f;
            distance = path.magnitude;
            direction = distance > 0.01f ? path / distance : this.Forward;
        }
        float dashTime = Mathf.Max(0.12f, distance / this.dashSpeed);
        if (hasClip) this.attack.PlaySkillState("SkillC", clipLength, 0.1f, 0.4f / dashTime);
        yield return this.Dash(direction, distance, this.dashSpeed, null);
        this.SetGhost(false);

        // 2. Tom ca nhom truoc mat
        const float hitSpeed = 1.2f;
        if (hasClip) this.attack.PlaySkillState("SkillC", clipLength, 0.5f, hitSpeed);
        else this.attack.PlaySkillState("UltiFull", 2f, 0.33f, hitSpeed); // chua chay menu Tools/Kiem/1 lai: dung tam clip ulti
        yield return this.Wait((riseTime - 0.5f) / hitSpeed);
        if (!FindGround(this.planned, 0.5f, 60f, out Vector3 floor)) floor = this.planned;
        Vector3 center = floor + this.Forward * 1.6f;
        if (FindGround(center, 1.5f, 3f, out Vector3 centerGround)) center = centerGround;
        List<EnemyLift> group = new List<EnemyLift>();
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(center, this.Forward, this.grabRadius, 360f))
        {
            EnemyLift enemyLift = EnemyLift.Get(enemy.EnemyCtrl);
            this.attack.Hit(sword, enemy, this.grabDamage);
            if (enemyLift != null && !enemy.IdDead) group.Add(enemyLift);
        }
        this.attack.SpawnVfx(sword, sword.slashVfx, center + Vector3.up * 1.2f, this.facing * Quaternion.Euler(0f, 90f, 90f), sword.vfxScale * 1.4f);
        this.attack.PlaySlashSound(sword, center);

        // 3. Player bay len cung ca nhom. Bay nhanh luc dau, cham dan khi toi dinh
        float bottom = this.planned.y - floor.y; // dang o tren khong thi bay len tiep tu cho do
        float top = Mathf.Max(bottom, this.liftHeight - (hasClip ? this.clipJump : 0f));
        if (HitWall(this.planned + Vector3.up * 1.4f, Vector3.up, 0.3f, top - bottom + 0.6f, out float roof)) top = bottom + Mathf.Clamp(roof - 0.6f, 0f, top - bottom); // co mai nha
        // Moi doan phat clip nhanh cham khac nhau cho vua khop voi thoi gian bay
        this.attack.SetSkillSpeed((peakTime - riseTime) / this.riseDuration);
        for (float t = 0f; t < this.riseDuration; t += Time.fixedDeltaTime)
        {
            float rise = Mathf.Clamp01((t + Time.fixedDeltaTime) / this.riseDuration);
            this.planned = floor + Vector3.up * Mathf.Lerp(bottom, top, 1f - (1f - rise) * (1f - rise));
            this.CarryAll(group, center, 0.7f, this.liftHeight, 25f, this.liftHeight / this.riseDuration);
            yield return new WaitForFixedUpdate();
        }
        this.attack.SetSkillSpeed((slamStart - peakTime) / Mathf.Max(0.02f, this.hangDuration));
        for (float t = 0f; t < this.hangDuration; t += Time.fixedDeltaTime)
        {
            this.CarryAll(group, center, 0.7f, this.liftHeight, 25f, this.liftHeight / this.riseDuration);
            yield return new WaitForFixedUpdate();
        }

        // 4. Lao cheo xuong phia truoc theo huong camera, loi ca nhom quai theo
        this.facing = this.attack.GetCameraRotation();
        Vector3 from = this.planned;
        Vector3 land = this.FindLanding(from, floor);
        this.SetGhost(true); // lao xuyen qua quai, khong bi quai chan giua duong
        this.attack.SetSkillSpeed((slamTime - slamStart) / this.diveDuration);
        this.attack.PlaySlashSound(sword, from);
        for (float t = 0f; t < this.diveDuration; t += Time.fixedDeltaTime)
        {
            float fall = Mathf.Clamp01((t + Time.fixedDeltaTime) / this.diveDuration);
            Vector3 next = Vector3.Lerp(from, land, fall);
            next.y = Mathf.Lerp(from.y, land.y, fall * fall); // cang xuong cang nhanh
            this.planned = next;
            center = next + this.Forward * 1.6f;
            this.CarryAll(group, center, 0.7f, this.liftHeight * (1f - fall * fall), 60f, 100f);
            yield return new WaitForFixedUpdate();
        }
        foreach (EnemyLift enemyLift in group) if (enemyLift != null) enemyLift.Slam(20f);
        this.planned = land;
        this.SetGhost(false);
        center = land + this.Forward * 1.6f;
        if (FindGround(center, 1.5f, 3f, out centerGround)) center = centerGround;
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(center, this.Forward, this.slamRadius, 360f))
            this.attack.Hit(sword, enemy, this.slamDamage);
        this.attack.SpawnVfx(sword, sword.multiSlashVfx, center + Vector3.up * 0.05f, this.facing, sword.vfxScale * 1.5f);
        this.attack.SpawnVfx(sword, sword.multiImpactVfx, center + Vector3.up * 0.6f, this.facing, sword.vfxScale * 1.4f);
        this.attack.PlaySlashSound(sword, center);
        BossSound.Play(sword.explosionSound, center, sword.soundVolume * 0.6f, 1f, sword.explosionSoundStart);
        this.attack.SetSkillSpeed(1.6f); // dung day nhanh de noi don tiep
        yield return this.Wait((endTime - slamTime) / 1.6f);
    }

    // Cho dap xuong o phia truoc. Vuong tuong, dap len noc tuong hoac ra khoi ban do thi lui dan ve cho cu
    protected virtual Vector3 FindLanding(Vector3 from, Vector3 floor)
    {
        for (float distance = this.diveDistance; distance > 0.4f; distance -= 0.5f)
        {
            if (!FindGround(from + this.Forward * distance, 0.5f, 60f, out Vector3 ground)) continue;
            if (Mathf.Abs(ground.y - floor.y) > 1.5f) continue;
            Vector3 path = ground - from;
            if (HitWall(from + Vector3.up * 0.9f, path.normalized, 0.25f, path.magnitude + 0.3f, out _)) continue;
            return ground;
        }
        return floor;
    }

    // Keo ca nhom ve quanh 1 diem, xep vong tron cho khoi chong len nhau
    protected virtual void CarryAll(List<EnemyLift> group, Vector3 center, float ring, float height, float moveSpeed, float upSpeed)
    {
        for (int i = 0; i < group.Count; i++)
        {
            if (group[i] == null || !group[i].isActiveAndEnabled) continue;
            Vector3 offset = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (i == 0 ? 0f : ring);
            group[i].Carry(center + offset, height, moveSpeed, upSpeed);
        }
    }

    // ================= V =================

    protected virtual IEnumerator StormRoutine()
    {
        SwordSO sword = this.attack.Sword;
        Quaternion main = this.facing;
        Quaternion path = Quaternion.LookRotation(this.aim); // zic zac nam tren mat phang nghieng theo camera
        bool isFlat = this.aim.y == 0f;
        Vector3 start = this.planned;
        HashSet<EnemyDameReceiver> hits = new HashSet<EnemyDameReceiver>();
        List<EnemyLift> group = new List<EnemyLift>();

        // 1. Zic zac: trai, phai, trai... diem cuoi quay ve giua
        for (int i = 1; i <= this.stormTurns; i++)
        {
            float side = i == this.stormTurns ? 0f : (i % 2 == 1 ? -this.stormWidth : this.stormWidth);
            Vector3 corner = start + path * new Vector3(side, 0f, this.stormLength * i / this.stormTurns);
            Vector3 direction = corner - this.planned;
            // Dang cham dat ma diem toi nam duoi dat (camera nhin xuong) thi luot ngang toi do
            bool isOnGround = direction.y < 0f && FindGround(this.planned, 0.5f, 0.3f, out _);
            if (isFlat || isOnGround) direction.y = 0f;
            float distance = direction.magnitude;
            if (distance < 0.1f) continue;
            direction /= distance;
            Vector3 look = new Vector3(direction.x, 0f, direction.z);
            if (look.sqrMagnitude > 0.01f) this.facing = Quaternion.LookRotation(look);
            if (i % 2 == 1) this.attack.PlaySkillState("Slash1", 1.27f, 0.5f, 1.4f);
            else this.attack.PlaySkillState("Slash2", 1.13f, 0.3f, 1.4f);

            yield return this.Dash(direction, distance, this.stormSpeed, () => this.Gather(sword, main, hits, group));
            this.attack.SpawnVfx(sword, sword.slashVfx, this.planned + Vector3.up * 1.1f, RandomSlash(), sword.vfxScale * 1.2f);
            this.attack.PlaySlashSound(sword, this.planned);
        }
        this.facing = main;
        this.SetGhost(false);

        // 2. Dam kiem xuong dat. Doan cuoi clip c-combo la dang dap tu tren xuong
        // Dang o tren khong thi lao xuong dat truoc roi moi no
        Vector3 from = this.planned;
        if (!FindGround(this.planned, 0.5f, 60f, out Vector3 floor)) floor = this.planned;
        float stabTime = Mathf.Max(0.3f, (from.y - floor.y) / 40f);
        Vector3 center = floor + this.Forward * 1.5f;
        if (!this.attack.PlaySkillState("SkillC", 2.67f, 1.3f, 1f)) this.attack.PlaySkillState("UltiFull", 2f, 1.1f, 1f);
        for (float t = 0f; t < stabTime; t += Time.fixedDeltaTime)
        {
            float fall = Mathf.Clamp01(t / stabTime);
            this.planned = Vector3.Lerp(from, floor, fall * fall);
            this.CarryAll(group, center, 0.9f, 0f, 30f, 10f); // giu quai dung yen trong tam no
            yield return new WaitForFixedUpdate();
        }

        this.planned = floor;

        // 3. No set lua + hat tung
        this.Blast(sword, center);
        yield return this.Wait(0.5f);
    }

    // Quai nam gan duong luot thi an dame 1 lan roi bi keo theo truoc mat player
    protected virtual void Gather(SwordSO sword, Quaternion main, HashSet<EnemyDameReceiver> hits, List<EnemyLift> group)
    {
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(this.planned, this.Forward, this.gatherRadius, 360f))
        {
            if (!hits.Add(enemy)) continue;
            this.attack.Hit(sword, enemy, this.stormDamage);
            EnemyLift enemyLift = EnemyLift.Get(enemy.EnemyCtrl);
            if (enemyLift != null && !enemy.IdDead) group.Add(enemyLift);
        }
        // Player bay cao bao nhieu thi quai bi keo len theo bay nhieu
        float height = FindGround(this.planned, 0.5f, 60f, out Vector3 ground) ? Mathf.Clamp(this.planned.y - ground.y, 0.3f, 10f) : 0.3f;
        this.CarryAll(group, this.planned + main * Vector3.forward * 1.5f, 0.9f, height, this.stormSpeed * 1.3f, 30f);
    }

    protected virtual void Blast(SwordSO sword, Vector3 center)
    {
        foreach (EnemyDameReceiver enemy in this.attack.FindEnemies(center, this.Forward, this.blastRadius, 360f))
        {
            EnemyLift enemyLift = EnemyLift.Get(enemy.EnemyCtrl);
            if (enemyLift != null) enemyLift.Launch(this.launchHeight * Random.Range(0.85f, 1.15f));
            this.attack.Hit(sword, enemy, this.blastDamage);
        }
        // No va set giu mau that cua no nen goi thang BossVfx, khong nhuom theo kiem
        BossVfx.Play(sword.explosionVfx, center, 1f, 2f, 2f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = i == 0 ? Vector3.zero : this.facing * Quaternion.Euler(0f, i == 1 ? 60f : -60f, 0f) * Vector3.forward * 2.8f;
            BossVfx.Play(sword.lightningVfx, center + offset, 0.3f, 1.2f, 1f);
        }
        this.attack.SpawnVfx(sword, sword.multiSlashVfx, center + Vector3.up * 0.05f, this.facing, sword.vfxScale * 1.4f);
        this.attack.SpawnVfx(sword, sword.slashVfx, center + Vector3.up * 1.5f, this.facing * Quaternion.Euler(0f, 90f, 90f), sword.vfxScale * 1.8f); // vet chem hat len
        BossSound.Play(sword.explosionSound, center, sword.soundVolume, 1.5f, sword.explosionSoundStart);
        BossSound.Play(sword.lightningSound, center, sword.soundVolume, 1.5f, 0f);
    }

    // ================= Ham dung chung (SwordWave cung goi) =================

    public static EnemyDameReceiver FindNearest(AttackSword attack, Vector3 position, Vector3 forward, float range, float angle)
    {
        EnemyDameReceiver nearest = null;
        float best = Mathf.Infinity;
        foreach (EnemyDameReceiver enemy in attack.FindEnemies(position, forward, range, angle))
        {
            float distance = (enemy.transform.position - position).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            nearest = enemy;
        }
        return nearest;
    }

    public static Quaternion RandomSlash()
    {
        return Quaternion.Euler(Random.Range(-60f, 60f), Random.Range(0f, 360f), Random.Range(-60f, 60f));
    }

    // Tuong, nha, dat... Khong tinh quai, player, do roi va cac trigger
    public static bool IsSolid(Collider col)
    {
        if (col.isTrigger) return false;
        if (col.attachedRigidbody != null && !col.attachedRigidbody.isKinematic) return false;
        return col.GetComponentInParent<EnemyCtrl>() == null && col.GetComponentInParent<PlayerCtrl>() == null;
    }

    public static bool HitWall(Vector3 from, Vector3 direction, float radius, float distance, out float free)
    {
        free = distance;
        bool isHit = false;
        foreach (RaycastHit hit in Physics.SphereCastAll(from, radius, direction, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.normal.y > 0.6f && hit.distance > 0f) continue; // mat doc di len duoc, khong phai tuong
            if (!IsSolid(hit.collider)) continue;
            isHit = true;
            free = Mathf.Min(free, hit.distance);
        }
        return isHit;
    }

    // Do tu tren xuong: bat dau cao hon point "up" met, tim toi thap hon point "down" met
    public static bool FindGround(Vector3 point, float up, float down, out Vector3 ground)
    {
        ground = point;
        float best = Mathf.Infinity;
        foreach (RaycastHit hit in Physics.RaycastAll(point + Vector3.up * up, Vector3.down, up + down, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= best || !IsSolid(hit.collider)) continue;
            best = hit.distance;
            ground = hit.point;
        }
        return best < Mathf.Infinity;
    }
}
