using System.Collections.Generic;
using UnityEngine;

// Danh kiem. Chuot trai = chem (bam lien tiep: chem 1 -> chem 2 -> combo 3 nhat).
// Giu chuot phai = gong ulti: tha luc duoc nua thanh -> ulti nua, day thanh -> ulti day.
// Skill Z X C V nam o SwordSkills, muon cac ham gay dame / hieu ung o day.
// Dame khong dua vao luoi kiem cham quai, ma tim moi con quai trong hinh quat truoc mat dung luc kiem vung toi.
// PlayerCtrl tu gan script nay vao Player.
public class AttackSword : SaiMonoBehaviour
{
    // 1 luc ra don trong clip: gay dame + hien vet chem
    protected class Strike
    {
        public float time;            // giay thu may cua clip
        public Vector3 vfxPosition;   // so voi player
        public Vector3 vfxRotation;
        public Strike(float time, Vector3 vfxPosition, Vector3 vfxRotation)
        {
            this.time = time;
            this.vfxPosition = vfxPosition;
            this.vfxRotation = vfxRotation;
        }
    }

    protected class Move
    {
        public string state;          // ten state trong Animator (menu Tools/Kiem tao ra)
        public float length;          // clip dai bao nhieu giay
        public float start, end;      // phat clip tu giay nao toi giay nao
        public float damageMul;
        public float radius;
        public float angle;           // hinh quat truoc mat rong bao nhieu do, 360 = xung quanh
        public Strike[] strikes;
        public bool isUlti;
    }

    // Goc cua vet chem lay tu chinh cac clip trong goi Free Slash VFX (object "Slash Container")
    protected static readonly Move[] combo =
    {
        new Move { state = "Slash1", length = 1.27f, start = 0.15f, end = 0.95f, damageMul = 1f, radius = 2.4f, angle = 140f,
            strikes = new[] { new Strike(0.6f, new Vector3(0f, 1.17f, 0.25f), new Vector3(-51.3f, 90f, 0f)) } },
        new Move { state = "Slash2", length = 1.13f, start = 0f, end = 0.85f, damageMul = 1f, radius = 2.4f, angle = 140f,
            strikes = new[] { new Strike(0.4f, new Vector3(0.19f, 1.17f, 0.1f), new Vector3(-63.9f, -176.6f, -92.1f)) } },
        new Move { state = "Combo", length = 2.33f, start = 0.1f, end = 1.8f, damageMul = 0.8f, radius = 2.6f, angle = 160f,
            strikes = new[] {
                new Strike(0.37f, new Vector3(0.4f, 1.17f, 0.1f), new Vector3(2.1f, -85.9f, 176.5f)),
                new Strike(0.87f, new Vector3(0.2f, 1.17f, 0.4f), new Vector3(0.9f, 84.9f, 5.3f)),
                new Strike(1.37f, new Vector3(0.2f, 1.17f, 0.35f), new Vector3(-29.1f, -84.2f, -177.5f)) } },
    };
    protected static readonly Move ultiHalf = new Move { state = "UltiHalf", length = 2.17f, start = 0.5f, end = 1.5f, damageMul = 3f, radius = 3.2f, angle = 180f, isUlti = true,
        strikes = new[] { new Strike(0.72f, new Vector3(0.19f, 1.17f, 0.45f), new Vector3(23.8f, 25.7f, -56f)) } };
    protected static readonly Move ultiFull = new Move { state = "UltiFull", length = 2f, start = 0.6f, end = 1.85f, damageMul = 2.5f, radius = 4.5f, angle = 360f, isUlti = true,
        strikes = new[] {
            new Strike(1.1f, new Vector3(-0.3f, 1.17f, 0.5f), new Vector3(49.8f, -26.2f, -134.5f)),
            new Strike(1.43f, new Vector3(0.2f, 1.17f, 0.4f), new Vector3(0.9f, 84.9f, 5.3f)) } };

    [SerializeField] protected PlayerCtrl playerCtrl;
    [SerializeField] protected Animator animator;

    [Header("Chem")]
    [SerializeField] protected float baseSpeed = 1.4f;     // toc do phat clip khi chua nang cap
    [SerializeField] protected float comboWindow = 0.6f;   // chem xong bam tiep trong bao lau thi noi combo

    [Header("Ulti")]
    [SerializeField] protected float halfTime = 0.7f;      // giu bao lau thi duoc nua thanh
    [SerializeField] protected float fullTime = 1.5f;      // giu bao lau thi day thanh
    [SerializeField] protected float halfCooldown = 5f;
    [SerializeField] protected float fullCooldown = 10f;

    protected Move move;             // don dang ra, null = dang ranh
    protected float clipTime = 0f;
    protected int nextStrike = 0;
    protected bool clickAgain = false;
    protected int comboIndex = 0;
    protected float comboTimer = 0f;
    protected Quaternion attackRotation;
    [SerializeField] protected float turnSpeed = 900f;     // dang chem ma xoay camera thi nguoi xoay theo nhanh co nay (do/giay)

    protected bool isCharging = false;
    protected float chargeTime = 0f;
    protected float cooldownTimer = 0f;
    protected bool isLocked = false;
    protected bool isInSkill = false;   // SwordSkills dang dieu khien player
    protected bool isExtra = false;     // dang phat dong tac ngoai chien dau: uong mau, nem luu dan, chet
    protected bool isExtraFull = false;

    protected int fullLayer = -1;    // ca nguoi: dung khi dung yen hoac ra ulti
    protected int upperLayer = -1;   // nua nguoi tren: dung khi vua chay vua chem
    protected static readonly int speedParam = Animator.StringToHash("swordSpeed");

    public bool IsAttacking => this.move != null || this.isInSkill;
    // Dang chem thuong van bam skill duoc (cat don), dang ulti thi khong
    public bool CanUseSkill => this.Sword != null && !(PlayerGrenade.HasInstance && PlayerGrenade.Instance.IsHolding) && !this.playerCtrl.IsDead && !this.isExtra && !this.isInSkill && !this.isCharging && (this.move == null || !this.move.isUlti);
    public bool IsCharging => isCharging;
    public bool IsExtra => isExtra;
    public bool IsUlti => this.move != null && this.move.isUlti; // dang tung ulti: player bat tu
    public float ChargePercent => Mathf.Clamp01(this.chargeTime / this.fullTime);
    public float HalfPercent => this.halfTime / this.fullTime;
    public float CooldownLeft => Mathf.Max(0f, this.cooldownTimer);

    public SwordSO Sword
    {
        get
        {
            if (!WeaponSwitcher.HasInstance) return null;
            SwordCtrl sword = WeaponSwitcher.Instance.CurrentSword;
            return sword == null ? null : sword.Sword;
        }
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.playerCtrl == null) this.playerCtrl = GetComponentInParent<PlayerCtrl>();
        if (this.animator == null) this.animator = GetComponent<Animator>();
    }

    protected override void Start()
    {
        base.Start();
        this.fullLayer = this.animator.GetLayerIndex("SwordFull");
        this.upperLayer = this.animator.GetLayerIndex("SwordUpper");
        if (!this.HasLayers) Debug.LogWarning("Animator chua co dong tac kiem. Chay menu Tools > Kiem > 1 nhe (van chem duoc nhung khong thay dong tac)", gameObject);
        UISwordCharge.Create(this);
    }

    protected bool HasLayers => this.fullLayer >= 0 && this.upperLayer >= 0;

    protected virtual void Update()
    {
        if (this.cooldownTimer > 0f) this.cooldownTimer -= Time.deltaTime;
        if (this.comboTimer > 0f) this.comboTimer -= Time.deltaTime;

        if (this.playerCtrl.IsDead || this.Sword == null)
        {
            this.StopAll();
        }
        else if (this.isExtra) { } // dang uong mau thi khong chem
        else if (this.isInSkill) { } // de SwordSkills lo
        else if (this.IsAttacking) this.Attacking();
        else
        {
            this.Charging();
            if (!this.isCharging && !this.IsAttacking && InputManager.Instance.IsSwordSlash()) this.StartCombo();
        }
        this.UpdateLayers();
    }

    // ================= Chem thuong =================

    protected virtual void StartCombo()
    {
        if (this.comboTimer <= 0f) this.comboIndex = 0;
        Move next = combo[this.comboIndex];
        this.comboIndex = (this.comboIndex + 1) % combo.Length;
        this.StartMove(next, next.start, this.GetSlashSpeed());
    }

    protected virtual float GetSlashSpeed()
    {
        float upgrade = PlayerUpgrades.HasInstance ? PlayerUpgrades.Instance.SwordSpeedMul : 1f;
        return this.baseSpeed * upgrade;
    }

    protected virtual void StartMove(Move newMove, float startTime, float speed)
    {
        this.move = newMove;
        this.clipTime = startTime;
        this.nextStrike = 0;
        this.clickAgain = false;

        // Quay nguoi theo camera ngay. Trong luc chem FixedUpdate quay tiep neu camera con xoay
        this.attackRotation = this.GetCameraRotation();
        this.playerCtrl.transform.rotation = this.attackRotation;

        this.Lock(newMove.isUlti);
        this.PlayState(newMove, startTime, 0.08f, speed);
    }

    // Huong camera dang nhin, bo phan ngang doc
    public virtual Quaternion GetCameraRotation()
    {
        if (Camera.main == null) return this.playerCtrl.transform.rotation;
        return Quaternion.Euler(0f, Camera.main.transform.eulerAngles.y, 0f);
    }

    protected virtual void Attacking()
    {
        float speed = this.move.isUlti ? 1f : this.GetSlashSpeed();
        this.clipTime += Time.deltaTime * speed;
        if (InputManager.Instance.IsSwordSlash()) this.clickAgain = true; // bam som thi nho lai, chem xong noi luon

        while (this.nextStrike < this.move.strikes.Length && this.clipTime >= this.move.strikes[this.nextStrike].time)
        {
            this.DoStrike(this.move, this.nextStrike);
            this.nextStrike++;
        }
        if (this.clipTime < this.move.end) return;

        bool canContinue = this.clickAgain && !this.move.isUlti;
        if (!this.move.isUlti) this.comboTimer = this.comboWindow;
        this.move = null;
        this.Unlock();
        if (canContinue) this.StartCombo();
    }

    // ================= Ulti =================

    protected virtual void Charging()
    {
        if (!this.isCharging)
        {
            if (this.cooldownTimer > 0f || !InputManager.Instance.IsSwordCharge()) return;
            this.isCharging = true;
            this.chargeTime = 0f;
            // Doan dau clip ulti day la dang thu nguoi lay da -> dung lam dong tac gong luon
            this.PlayState(ultiFull, 0f, 0.15f, 1f);
        }

        if (InputManager.Instance.IsUIOpen())
        {
            this.CancelCharge(); // dang gong ma mo shop/tui do thi huy, khong tu ra don
            return;
        }

        if (InputManager.Instance.IsSwordCharge())
        {
            this.chargeTime += Time.deltaTime;
            // Toi tu the lay da thi dung hinh, cho tha chuot
            if (this.HasLayers) this.animator.SetFloat(speedParam, this.chargeTime < ultiFull.start ? 1f : 0f);
            return;
        }

        // Vua tha chuot phai
        this.isCharging = false;
        if (this.chargeTime >= this.fullTime)
        {
            this.cooldownTimer = this.fullCooldown;
            this.StartMove(ultiFull, ultiFull.start, 1f);
        }
        else if (this.chargeTime >= this.halfTime)
        {
            this.cooldownTimer = this.halfCooldown;
            this.StartMove(ultiHalf, ultiHalf.start, 1f);
        }
        // Tha som qua thi thoi, khong mat hoi chieu
    }

    public virtual void CancelCharge()
    {
        this.isCharging = false;
        this.chargeTime = 0f;
    }

    // ================= Gay dame =================

    protected virtual void DoStrike(Move strikeMove, int index)
    {
        SwordSO sword = this.Sword;
        if (sword == null) return;
        Transform player = this.playerCtrl.transform;
        this.attackRotation = this.GetCameraRotation(); // lay huong dung luc kiem vung toi, khong lay huong luc bam chuot
        Vector3 forward = this.attackRotation * Vector3.forward;

        foreach (EnemyDameReceiver enemy in this.FindEnemies(player.position, forward, strikeMove.radius, strikeMove.angle))
            this.Hit(sword, enemy, strikeMove.damageMul);

        this.PlayVfx(sword, strikeMove, index, player.position, forward);
        this.PlaySlashSound(sword, player.position);
    }

    // Danh 1 con quai: dame kiem x he so don x nang cap, kem chay / cham
    public virtual void Hit(SwordSO sword, EnemyDameReceiver enemy, float damageMul)
    {
        int damage = Mathf.Max(1, Mathf.RoundToInt(sword.damage * damageMul * this.GetDamageMul(sword)));
        enemy.Deduct(damage);
        this.ApplyElement(sword, enemy, damage);
    }

    public virtual void PlaySlashSound(SwordSO sword, Vector3 position)
    {
        BossSound.Play(sword.slashSound, position, sword.soundVolume, sword.soundTime, sword.soundStart);
    }

    protected virtual float GetDamageMul(SwordSO sword)
    {
        if (!PlayerUpgrades.HasInstance) return 1f;
        return PlayerUpgrades.Instance.GetSwordDamageMul(sword.itemCode) * PlayerUpgrades.Instance.PowerMul;
    }

    public virtual HashSet<EnemyDameReceiver> FindEnemies(Vector3 center, Vector3 forward, float radius, float angle)
    {
        HashSet<EnemyDameReceiver> enemies = new HashSet<EnemyDameReceiver>(); // HashSet: 1 con nhieu collider van chi dinh 1 lan
        foreach (Collider col in Physics.OverlapSphere(center + Vector3.up, radius))
        {
            EnemyDameReceiver enemy = col.GetComponent<EnemyDameReceiver>();
            if (enemy == null || enemy.IdDead) continue;
            Vector3 toEnemy = enemy.transform.position - center;
            toEnemy.y = 0f;
            // Dung sat nguoi thi luon trung, khong thi phai nam trong hinh quat
            if (toEnemy.magnitude > 0.8f && Vector3.Angle(forward, toEnemy) > angle * 0.5f) continue;
            enemies.Add(enemy);
        }
        return enemies;
    }

    protected virtual void ApplyElement(SwordSO sword, EnemyDameReceiver enemy, int damage)
    {
        if (sword.element == SwordElement.None || enemy.IdDead || enemy.EnemyCtrl == null) return;
        EnemyStatus status = EnemyStatus.Get(enemy.EnemyCtrl);
        if (sword.element == SwordElement.Fire)
            status.Burn(Mathf.Max(1, Mathf.RoundToInt(damage * sword.burnPercent)), sword.effectTime);
        else
            status.Slow(enemy.EnemyCtrl is BossCtrl ? sword.slowMulBoss : sword.slowMul, sword.effectTime);
    }

    // ================= Hieu ung =================

    protected virtual void PlayVfx(SwordSO sword, Move strikeMove, int index, Vector3 position, Vector3 forward)
    {
        Strike strike = strikeMove.strikes[index];
        float ultiScale = strikeMove.isUlti ? 1.4f : 1f;
        this.SpawnVfx(sword, sword.slashVfx, position + this.attackRotation * strike.vfxPosition,
            this.attackRotation * Quaternion.Euler(strike.vfxRotation), sword.vfxScale * ultiScale);

        Vector3 front = position + forward * 1.5f;
        if (strikeMove == ultiHalf) this.SpawnVfx(sword, sword.impactVfx, front + Vector3.up, this.attackRotation, sword.vfxScale);
        if (strikeMove == ultiFull && index == 0) this.SpawnVfx(sword, sword.multiSlashVfx, front + Vector3.up * 0.05f, this.attackRotation, sword.vfxScale);
        if (strikeMove == ultiFull && index == 1) this.SpawnVfx(sword, sword.multiImpactVfx, front + Vector3.up, this.attackRotation, sword.vfxScale);
    }

    // BossVfx la pool hieu ung dung chung: phat xong tu cat di, khong Instantiate/Destroy lien tuc
    // Mau tim cua goi VFX duoc doi thanh mau cua kiem (SwordVfxTint)
    public virtual BossVfx SpawnVfx(SwordSO sword, GameObject prefab, Vector3 position, Quaternion rotation, float scale, float playTime = 0.6f)
    {
        BossVfx vfx = BossVfx.Play(prefab, position, playTime, 1.5f, scale);
        if (vfx == null) return null;
        vfx.transform.rotation = rotation;
        foreach (ParticleSystem p in vfx.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = p.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy; // de hat con phong to theo object cha
        }
        // Vet chem cua tung kiem da co mau rieng. Cac hieu ung dung chung cho 3 kiem thi hat trang cung nhuom theo kiem
        SwordVfxTint.Apply(vfx.gameObject, sword.vfxColor, prefab != sword.slashVfx && prefab != sword.waveVfx);
        return vfx;
    }

    // ================= SwordSkills goi may ham nay =================

    public virtual void BeginSkill()
    {
        this.move = null;
        this.comboTimer = 0f;
        this.CancelCharge();
        this.Lock(true);
        this.isLocked = false; // SwordSkills tu dat van toc, khong ham lai nhu ulti
        this.isInSkill = true;
    }

    public virtual void EndSkill()
    {
        if (!this.isInSkill) return;
        this.isInSkill = false;
        this.Unlock();
    }

    // Phat 1 dong tac tu giay startTime cua clip. Tra ve false neu Animator chua co state do
    public virtual bool PlaySkillState(string state, float length, float startTime, float speed)
    {
        if (!this.HasState(state)) return false;
        this.PlayState(new Move { state = state, length = length }, startTime, 0.06f, speed);
        return true;
    }

    // Doi toc do clip skill dang phat (0.5 = cham mot nua), khong phat lai tu dau
    public virtual void SetSkillSpeed(float speed)
    {
        if (this.isInSkill && this.HasLayers) this.animator.SetFloat(speedParam, speed);
    }

    // Dong tac ngoai chien dau (uong mau, nem luu dan, chet) dung chung 2 layer nay.
    // fullBody = false: chi nua nguoi tren, vua di vua uong duoc
    public virtual bool PlayExtra(string state, float length, float startTime, float speed, bool fullBody)
    {
        if (!this.HasState(state)) return false;
        this.StopAll();
        this.isExtra = true;
        this.isExtraFull = fullBody;
        this.PlayState(new Move { state = state, length = length }, startTime, 0.15f, speed);
        return true;
    }

    public virtual void SetExtraFull(bool fullBody)
    {
        this.isExtraFull = fullBody;
    }

    // 0 = dung hinh, dung luc giu luu dan tren tay
    public virtual void SetExtraSpeed(float speed)
    {
        if (this.isExtra && this.HasLayers) this.animator.SetFloat(speedParam, speed);
    }

    public virtual void StopExtra(bool instant)
    {
        if (!this.isExtra) return;
        this.isExtra = false;
        if (!instant || !this.HasLayers) return;
        this.animator.SetLayerWeight(this.upperLayer, 0f);
        this.animator.SetLayerWeight(this.fullLayer, 0f);
    }

    public virtual bool HasState(string state)
    {
        return this.HasLayers && this.animator.HasState(this.fullLayer, Animator.StringToHash(state));
    }

    // ================= Animation + khoa di chuyen =================

    protected virtual void PlayState(Move playMove, float startTime, float fade, float speed)
    {
        if (!this.HasLayers) return;
        this.animator.SetFloat(speedParam, speed);
        // CrossFade tinh theo phan tram clip (0..1), khong bi le thuoc toc do phat nhu CrossFadeInFixedTime
        float offset = startTime / playMove.length;
        this.animator.CrossFade(playMove.state, fade, this.fullLayer, offset);
        this.animator.CrossFade(playMove.state, fade, this.upperLayer, offset);
    }

    // 2 layer cung phat 1 clip. Dung yen: ca nguoi. Dang chay: chi nua nguoi tren, chan van chay binh thuong
    protected virtual void UpdateLayers()
    {
        if (!this.HasLayers) return;
        if (this.isExtra)
        {
            this.MoveWeight(this.upperLayer, 1f, 8f);
            this.MoveWeight(this.fullLayer, this.isExtraFull ? 1f : 0f, 8f);
            return;
        }
        bool isActive = this.IsAttacking || this.isCharging;
        bool isUlti = this.isInSkill || (this.move != null && this.move.isUlti);
        bool isMoving = this.playerCtrl.ThirdPersonController.input.sqrMagnitude > 0.01f;
        float upper = isActive ? 1f : 0f;
        float full = isActive && (isUlti || !isMoving) ? 1f : 0f;
        this.MoveWeight(this.upperLayer, upper, isActive ? 12f : 5f);
        this.MoveWeight(this.fullLayer, full, isActive ? 8f : 5f);
    }

    protected virtual void MoveWeight(int layer, float target, float speed)
    {
        this.animator.SetLayerWeight(layer, Mathf.MoveTowards(this.animator.GetLayerWeight(layer), target, speed * Time.deltaTime));
    }

    // Chem thuong: chi khoa xoay nguoi. Ulti: dung yen luon
    protected virtual void Lock(bool stopMoving)
    {
        this.isLocked = stopMoving;
        this.playerCtrl.ThirdPersonController.lockRotation = true;
        this.playerCtrl.ThirdPersonController.lockMovement = stopMoving;
        if (stopMoving) this.playerCtrl.ThirdPersonController.inputMagnitude = 0f;
    }

    protected virtual void Unlock()
    {
        this.isLocked = false;
        this.playerCtrl.ThirdPersonController.lockRotation = false;
        this.playerCtrl.ThirdPersonController.lockMovement = false;
    }

    protected virtual void FixedUpdate()
    {
        this.TurnToCamera();
        if (!this.isLocked) return;
        Rigidbody rb = this.playerCtrl.GetComponent<Rigidbody>();
        if (rb == null || rb.isKinematic) return;
        rb.velocity = new Vector3(0f, rb.velocity.y, 0f); // khoa roi ma khong ham lai thi player truot tiep
    }

    // Dang chem ma nguoi choi xoay camera thi nhan vat xoay theo.
    // Xoay trong FixedUpdate vi Rigidbody dang bat Interpolate, xoay trong Update se bi giat
    protected virtual void TurnToCamera()
    {
        if (this.move == null) return;
        this.attackRotation = this.GetCameraRotation();
        Transform player = this.playerCtrl.transform;
        player.rotation = Quaternion.RotateTowards(player.rotation, this.attackRotation, this.turnSpeed * Time.fixedDeltaTime);
    }

    protected virtual void StopAll()
    {
        if (this.IsAttacking) this.Unlock();
        this.isInSkill = false;
        this.move = null;
        this.CancelCharge();
    }

    protected virtual void OnDisable()
    {
        this.StopAll();
    }
}
