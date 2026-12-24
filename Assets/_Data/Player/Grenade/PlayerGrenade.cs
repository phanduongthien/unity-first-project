using System.Collections.Generic;
using UnityEngine;

// Luu dan:
// - Phim F: cat vu khi, cam luu dan len. Lan chuot de doi loai. Bam F lan nua hoac bam phim so: cat luu dan.
// - Giu chuot phai: dua tay ra sau de ngam. Da mua tia ngam trong shop thi hien duong bay va vung no.
// - Bam chuot trai: rut chot roi nem, dong ho no bat dau chay. Giu chuot trai thi luu dan van o tren tay,
//   tha ra moi nem. Giu toi het gio: no tren tay!
// - Nem xong van cam luu dan de nem tiep. Het sach luu dan moi tu cam lai vu khi.
// Luu dan bay toi cho tam ngam giua man hinh dang chi vao (xa qua thi roi o het tam nem).
// PlayerCtrl tu gan script nay vao Player.
public class PlayerGrenade : SaiSingleton<PlayerGrenade>
{
    [SerializeField] protected PlayerCtrl playerCtrl;

    [Header("Clip Throw-grenade: 0.5s dua tay ra sau, 0.85s vung toi, 1.35s thu tay ve")]
    [SerializeField] protected float clipLength = 2.2f;
    [SerializeField] protected float clipStart = 0.2f;
    [SerializeField] protected float clipWait = 0.5f;   // dang ngam, dang giu chuot thi dung hinh o day
    [SerializeField] protected float clipThrow = 0.83f;
    [SerializeField] protected float clipEnd = 1.35f;
    [SerializeField] protected float clipNext = 1.05f; // bam nem lien tuc thi toi day la vung qua tiep theo
    [SerializeField] protected float speed = 1.3f;

    [Header("Duong nem")]
    [SerializeField] protected float maxRange = 22f;
    [SerializeField] protected float throwSpeed = 17f; // cang lon thi bay cang thang

    protected readonly List<GrenadeSO> grenades = new List<GrenadeSO>();
    protected readonly Dictionary<ItemCode, GameObject> handModels = new Dictionary<ItemCode, GameObject>();
    protected readonly List<Renderer> hiddenWeapon = new List<Renderer>();
    protected AttackSword attack;
    protected SwordSkills skills;
    protected GrenadeSO current;
    public GrenadeSO Current => current;

    protected bool isHolding = false;    // dang cam luu dan thay vu khi
    public bool IsHolding => isHolding;
    protected bool isAiming = false;     // dang giu chuot phai
    protected bool isThrowing = false;   // da rut chot
    public bool IsThrowing => isThrowing;
    protected bool isKeyUp = false;      // da tha chuot trai
    protected bool isClickAgain = false; // bam chuot trai som, vung tay xong la nem qua tiep luon
    protected bool isReleased = false;   // luu dan da roi tay
    protected float clipTime = 0f;
    protected float fuse = 0f;
    protected bool isWaitingMouse = false;
    protected GrenadeAimLine aimLine;
    protected GrenadeThrown lastThrown;
    protected float lastFuseTime = 1f;

    // Kiem, gay khong duoc dung chuot luc nay. Nem xong ma chuot phai con giu thi cho tha ra da,
    // khong thi vua nem xong la tu gong ulti
    public bool IsUsingMouse => this.isHolding || (this.isWaitingMouse && Input.GetMouseButton(1));

    // Thoi gian con lai truoc khi no, tinh ca luc con tren tay lan luc da nem. -1 = khong co qua nao dang chay gio
    public float FuseLeft
    {
        get
        {
            if (this.isThrowing && !this.isReleased) return Mathf.Max(0f, this.fuse);
            return this.lastThrown != null && !this.lastThrown.IsExploded ? this.lastThrown.FuseLeft : -1f;
        }
    }
    public float FusePercent => Mathf.Clamp01(this.FuseLeft / this.lastFuseTime);

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.playerCtrl == null) this.playerCtrl = GetComponentInParent<PlayerCtrl>();
        this.attack = GetComponent<AttackSword>();
        this.skills = GetComponent<SwordSkills>();
        this.grenades.Clear();
        this.grenades.AddRange(Resources.LoadAll<GrenadeSO>("Grenades"));
        this.grenades.Sort((a, b) => a.itemCode.CompareTo(b.itemCode));
    }

    protected override void Start()
    {
        base.Start();
        foreach (GrenadeSO data in this.grenades) BossSound.Preload(data.sound);
        UIGrenade.Create(this);
    }

    protected virtual void Update()
    {
        if (!Input.GetMouseButton(1)) this.isWaitingMouse = false;
        if (this.playerCtrl.IsDead || !InputHotkeys.HasInstance) return;
        if (this.isThrowing) this.Throwing();
        else if (this.isHolding) this.Holding();
        else if (InputHotkeys.Instance.IsGrenadeDown()) this.TryHold();
    }

    // ================= Tui do =================

    protected virtual ItemProfileSO GetProfile(ItemCode code)
    {
        return InventoryManager.HasInstance ? InventoryManager.Instance.GetProfileByCode(code) : null;
    }

    public virtual bool CanAdd(ItemCode code)
    {
        return this.grenades.Exists(g => g.itemCode == code) && this.GetProfile(code) != null && InventoryManager.Instance.Items() != null;
    }

    // Shop goi khi mua
    public virtual void Add(ItemCode code, int count)
    {
        if (this.CanAdd(code)) InventoryManager.Instance.Items().AddItem(new ItemInventory(this.GetProfile(code), count));
    }

    public virtual int GetCount(ItemCode code)
    {
        if (!this.CanAdd(code)) return 0;
        ItemInventory item = InventoryManager.Instance.Items().FindItem(code);
        return item == null ? 0 : item.itemCount;
    }

    // Loai ke tiep ma trong tui con. Khong co loai nao khac thi tra ve chinh loai dang cam
    public virtual GrenadeSO GetNext(int step)
    {
        int index = this.grenades.IndexOf(this.current);
        for (int i = 1; i < this.grenades.Count; i++)
        {
            int next = (index + i * step + this.grenades.Count * i) % this.grenades.Count;
            if (this.GetCount(this.grenades[next].itemCode) > 0) return this.grenades[next];
        }
        return this.current;
    }

    // ================= Cam len, doi loai, cat di =================

    protected virtual bool IsUIOpen()
    {
        return InputManager.HasInstance && InputManager.Instance.IsUIOpen();
    }

    protected virtual void TryHold()
    {
        if (this.attack == null || this.skills == null || this.IsUIOpen()) return;
        if (this.attack.IsAttacking || this.attack.IsCharging || this.attack.IsExtra) return; // chem, uong xong da
        if (this.current == null || this.GetCount(this.current.itemCode) <= 0)
            this.current = this.grenades.Find(g => this.GetCount(g.itemCode) > 0);
        if (this.current == null)
        {
            Debug.Log("Het luu dan, mua them trong shop (P)", gameObject);
            return;
        }
        this.isHolding = true;
        this.HideWeapon(true);
        this.ShowInHand(true);
    }

    protected virtual void Holding()
    {
        if (this.IsUIOpen() || (this.attack.IsExtra && !this.isAiming)) // mo shop, tui do hoac dang uong mau
        {
            this.StopAiming();
            return;
        }
        if (InputHotkeys.Instance.IsGrenadeDown())
        {
            this.PutAway();
            return;
        }
        float scroll = InputHotkeys.Instance.GetScroll();
        if (scroll != 0f) this.Switch(this.GetNext(scroll > 0f ? 1 : -1));

        if (InputManager.Instance.IsGrenadeThrowDown())
        {
            this.PullPin();
            return;
        }
        if (!InputManager.Instance.IsGrenadeAim()) this.StopAiming();
        else if (!this.isAiming) this.StartAiming();
        else this.WindUp();
    }

    // ================= Ngam =================

    protected virtual void StartAiming()
    {
        this.isAiming = true;
        this.StartClip();
    }

    protected virtual void StopAiming()
    {
        if (!this.isAiming) return;
        this.isAiming = false;
        this.playerCtrl.ThirdPersonController.lockRotation = false;
        this.attack.StopExtra(false);
    }

    protected virtual void StartClip()
    {
        this.clipTime = this.clipStart;
        this.playerCtrl.ThirdPersonController.lockRotation = true;
        // Chua chay menu Tools/Kiem/1 thi khong co dong tac, van nem duoc
        this.attack.PlayExtra("Throw", this.clipLength, this.clipStart, this.speed, false);
    }

    // Dua tay ra sau roi dung hinh o do
    protected virtual void WindUp()
    {
        this.UpdateFullBody();
        this.clipTime = Mathf.Min(this.clipTime + Time.deltaTime * this.speed, this.clipWait);
        this.attack.SetExtraSpeed(this.clipTime >= this.clipWait ? 0f : this.speed);
    }

    // Dung yen thi ca nguoi cung vung, dang chay thi chi nua nguoi tren
    protected virtual void UpdateFullBody()
    {
        this.attack.SetExtraFull(this.playerCtrl.ThirdPersonController.input.sqrMagnitude < 0.01f);
    }

    // LateUpdate: camera da di chuyen xong, tia ngam khong bi tre 1 frame
    protected virtual void LateUpdate()
    {
        bool isShow = this.HasAimLine() && (this.isAiming || (this.isThrowing && !this.isReleased && InputManager.Instance.IsGrenadeAim()));
        if (!isShow)
        {
            if (this.aimLine != null) this.aimLine.Hide();
            return;
        }
        if (this.aimLine == null) this.aimLine = GrenadeAimLine.Create();
        Vector3 from = this.GetThrowPoint();
        this.aimLine.Show(this.current, from, this.GetVelocity(from));
    }

    protected virtual bool HasAimLine()
    {
        return ShopManager.HasInstance && ShopManager.Instance.GetLevel(ShopItemCode.GrenadeAim) > 0;
    }

    protected virtual void Switch(GrenadeSO next)
    {
        if (next == this.current) return;
        this.ShowInHand(false);
        this.current = next;
        this.ShowInHand(true);
    }

    // Cat luu dan, cam lai vu khi. Da rut chot roi thi khong cat duoc
    public virtual bool PutAway()
    {
        if (this.isThrowing) return false;
        this.ForceStop();
        return true;
    }

    // PlayerCtrl goi luc player chet
    public virtual void ForceStop()
    {
        if (!this.isHolding) return;
        this.StopAiming();
        if (this.isThrowing) this.playerCtrl.ThirdPersonController.lockRotation = false;
        this.isThrowing = false;
        this.isHolding = false;
        this.isWaitingMouse = true;
        this.ShowInHand(false);
        this.HideWeapon(false);
    }

    protected virtual void OnDisable()
    {
        this.ForceStop();
        if (this.aimLine != null) this.aimLine.Hide();
    }

    // ================= Rut chot, nem =================

    protected virtual void PullPin()
    {
        if (!this.isAiming) this.StartClip(); // dang ngam thi tay da dua ra sau san, vung tiep luon
        this.isAiming = false;
        this.isThrowing = true;
        this.isKeyUp = false;
        this.isReleased = false;
        this.isClickAgain = false;
        this.fuse = this.lastFuseTime = this.current.fuseTime;
    }

    protected virtual void Throwing()
    {
        this.UpdateFullBody();
        if (!this.isReleased)
        {
            this.fuse -= Time.deltaTime;
            if (this.fuse <= 0f)
            {
                this.ExplodeInHand();
                return;
            }
        }
        if (!InputManager.Instance.IsGrenadeThrowHeld()) this.isKeyUp = true;
        if (!this.isKeyUp)
        {
            this.WindUp();
            return;
        }
        this.attack.SetExtraSpeed(this.speed);
        this.clipTime += Time.deltaTime * this.speed;

        if (!this.isReleased && this.clipTime >= this.clipThrow)
        {
            this.isReleased = true;
            this.ShowInHand(false);
            this.Release();
        }
        // Bam nem tiep thi khong can cho ha tay xuong het
        if (this.isReleased && InputManager.Instance.IsGrenadeThrowDown() && !this.IsUIOpen()) this.isClickAgain = true;
        if (this.clipTime < (this.isClickAgain ? this.clipNext : this.clipEnd)) return;
        bool isNext = this.isClickAgain;
        if (this.TakeNext() && isNext) this.PullPin();
    }

    // Nem xong: con luu dan thi cam qua tiep theo, het loai nay thi sang loai kia. Het sach thi cam lai vu khi
    protected virtual bool TakeNext()
    {
        this.attack.StopExtra(false);
        if (this.GetCount(this.current.itemCode) <= 0)
        {
            GrenadeSO next = this.GetNext(1);
            if (next == this.current)
            {
                this.ForceStop();
                return false;
            }
            this.ShowInHand(false);
            this.current = next;
        }
        this.isThrowing = false;
        this.isReleased = false;
        this.playerCtrl.ThirdPersonController.lockRotation = false;
        this.ShowInHand(true);
        return true;
    }

    protected virtual void ExplodeInHand()
    {
        Vector3 position = this.GetHandPosition();
        GrenadeSO data = this.current;
        this.TakeOne();
        this.TakeNext();
        GrenadeThrown.ExplodeAt(data, this.attack, position);
        if (data.selfDamage > 0) this.playerCtrl.DameReceiver.TakeEnemyHit(data.selfDamage);
    }

    protected virtual bool TakeOne()
    {
        return InventoryManager.Instance.Items().RemoveItem(new ItemInventory(this.GetProfile(this.current.itemCode), 1));
    }

    // Xoay nguoi theo camera trong luc ngam, nem (FixedUpdate vi Rigidbody dang bat Interpolate)
    protected virtual void FixedUpdate()
    {
        if ((!this.isThrowing && !this.isAiming) || this.playerCtrl.IsDead) return;
        Transform player = this.playerCtrl.transform;
        player.rotation = Quaternion.RotateTowards(player.rotation, this.attack.GetCameraRotation(), 900f * Time.fixedDeltaTime);
    }

    protected virtual void Release()
    {
        if (!this.TakeOne()) return;
        Vector3 from = this.GetThrowPoint();
        this.lastThrown = GrenadeThrown.Create(this.current, this.GetProfile(this.current.itemCode), this.attack, from, this.GetVelocity(from), this.fuse);
    }

    protected virtual Vector3 GetHandPosition()
    {
        Animator animator = this.playerCtrl.GetComponent<Animator>();
        Transform hand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        return hand != null ? hand.position : this.playerCtrl.transform.position + Vector3.up * 1.6f;
    }

    // Cho luu dan roi tay (uoc luong theo dang nguoi). Dung 1 diem co dinh de duong bay that trung voi tia ngam
    protected virtual Vector3 GetThrowPoint()
    {
        return this.playerCtrl.transform.position + this.attack.GetCameraRotation() * new Vector3(0.1f, 1.7f, 0.4f);
    }

    // Chon thoi gian bay truoc, roi tinh nguoc ra van toc de vua dung toi dich (tru phan trong luc keo xuong)
    protected virtual Vector3 GetVelocity(Vector3 from)
    {
        Vector3 toTarget = Vector3.ClampMagnitude(this.skills.GetAimPoint(from) - from, this.maxRange);
        float time = Mathf.Max(0.3f, toTarget.magnitude / this.throwSpeed);
        return toTarget / time - Physics.gravity * (0.5f * time);
    }

    // ================= Tay phai =================

    protected virtual void ShowInHand(bool show)
    {
        if (this.current == null) return;
        if (!this.handModels.TryGetValue(this.current.itemCode, out GameObject model))
        {
            if (!show) return;
            model = HandItem.Create(this.GetProfile(this.current.itemCode), this.playerCtrl.GetComponent<Animator>(), true);
            this.handModels[this.current.itemCode] = model; // tao 1 lan, lan sau bat/tat lai
        }
        if (model != null) model.SetActive(show);
    }

    // Tay phai dang cam kiem / gay, luc cam luu dan thi tam an di
    protected virtual void HideWeapon(bool hide)
    {
        if (!hide)
        {
            foreach (Renderer r in this.hiddenWeapon) if (r != null) r.enabled = true;
            this.hiddenWeapon.Clear();
            return;
        }
        if (this.playerCtrl.Weapons == null) return;
        foreach (Renderer r in this.playerCtrl.Weapons.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            this.hiddenWeapon.Add(r);
        }
    }
}
