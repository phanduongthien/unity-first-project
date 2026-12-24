using System.Collections.Generic;
using Invector.vCharacterController;
using UnityEngine;

// 1 mon do dat len ban de nang cap. Doi anh, doi model thi keo tha trong Inspector cua object BanNangCap.
[System.Serializable]
public class BenchEntry
{
    public string displayName;
    public Texture2D icon;
    public GameObject model;       // de trong va co sword thi lay model cua kiem
    public SwordSO sword;          // chi kiem moi co
    public float modelSize = 0.85f; // chieu dai nhat khi nam tren ban
    public bool isLying = true;    // true: nam ngang tren ban, false: dung thang
    public List<ShopItemSO> upgrades = new List<ShopItemSO>();

    public GameObject Model => this.model != null ? this.model : this.sword != null ? this.sword.prefab : null;
}

// Ban nang cap trong gara. Lai gan bam E: camera nhin xuong ban, UI hien danh sach do,
// chon mon nao thi mon do nam tren ban va hien chi so. Tien, gia, cap do van do ShopManager lo.
// Menu Tools > Cua hang > 1 tu dat object nay tren mat ban.
public class UpgradeBench : SaiMonoBehaviour
{
    [SerializeField] protected List<BenchEntry> entries = new List<BenchEntry>();
    public List<BenchEntry> Entries => entries;

    [SerializeField] protected Vector2 tableSize = new Vector2(1.7f, 1.8f);
    [SerializeField] protected float useDistance = 1.2f; // cach mep ban bao nhieu met thi bam E duoc

    [Header("Camera nhin xuong ban")]
    [SerializeField] protected float cameraBack = 0.75f;
    [SerializeField] protected float cameraHeight = 0.9f;
    [SerializeField] protected float cameraTime = 0.35f;
    [SerializeField] protected float lightIntensity = 2f;

    [Header("Am thanh")]
    [SerializeField] protected AudioClip fixSound;
    [SerializeField] protected AudioClip upgradeSound;
    [SerializeField] protected float upgradeDelay = 0.9f; // go co le truoc, xong moi toi tieng len cap
    [SerializeField] protected float soundVolume = 4f;    // nhan voi thanh am luong SFX trong Setting

    public static UpgradeBench Current { get; private set; }
    public static bool IsOpen => Current != null && Current.isOpen;

    protected bool isOpen = false;
    protected BenchEntry selected;
    public BenchEntry Selected => selected;
    protected UIUpgradeBench ui;

    protected Transform cam;
    protected float cameraTimer = 0f;
    protected Vector3 cameraFrom, cameraTo;
    protected Quaternion rotationFrom, rotationTo;
    protected Vector3 side; // tu ban huong ve phia player

    protected Transform display;     // mon do dang nam tren ban
    protected Vector3 displayPosition;
    protected Vector3 displayScale;
    protected float dropTimer = 0f, pulseTimer = 0f;
    protected Light tableLight;
    protected AudioSource fixSource, upgradeSource;

    public virtual void Setup(List<BenchEntry> newEntries, AudioClip fix, AudioClip upgrade)
    {
        this.entries = newEntries;
        this.fixSound = fix;
        this.upgradeSound = upgrade;
    }

    protected virtual void OnEnable()
    {
        Current = this;
    }

    protected virtual void OnDisable()
    {
        this.Close();
        if (Current == this) Current = null;
    }

    protected override void Start()
    {
        base.Start();
        this.fixSource = this.CreateAudio(this.fixSound);
        this.upgradeSource = this.CreateAudio(this.upgradeSound);
        this.ui = UIUpgradeBench.Create(this);
    }

    protected virtual AudioSource CreateAudio(AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.spatialBlend = 0f;
        return source;
    }

    public virtual bool IsNear(Vector3 player)
    {
        Vector3 offset = transform.InverseTransformPoint(player);
        if (Mathf.Abs(offset.y) > 2f) return false;
        float x = Mathf.Max(0f, Mathf.Abs(offset.x) - this.tableSize.x * 0.5f);
        float z = Mathf.Max(0f, Mathf.Abs(offset.z) - this.tableSize.y * 0.5f);
        return x * x + z * z <= this.useDistance * this.useDistance;
    }

    // ===== Mo, dong =====

    public virtual void Open()
    {
        if (this.isOpen || this.ui == null || this.entries.Count == 0 || Camera.main == null) return;
        this.isOpen = true;
        this.LockPlayer(true);
        this.StartCamera();
        this.CreateLight();
        this.Select(this.selected != null ? this.selected : this.entries[0]);
        this.ui.Show();
    }

    public virtual void Close()
    {
        if (!this.isOpen) return;
        this.isOpen = false;
        if (this.ui != null) this.ui.Hide();
        if (this.display != null) Destroy(this.display.gameObject);
        if (this.tableLight != null) Destroy(this.tableLight.gameObject);
        this.LockPlayer(false);
    }

    protected virtual void LockPlayer(bool isLocked)
    {
        if (!PlayerCtrl.HasInstance) return;
        PlayerCtrl player = PlayerCtrl.Instance;
        if (player.ThirdPersonCamera != null) player.ThirdPersonCamera.enabled = !isLocked;

        // Chet thi SetAlive(false) da khoa dieu khien, luc dong ban khong duoc mo lai
        vThirdPersonInput input = player.GetComponent<vThirdPersonInput>();
        if (input != null && !player.IsDead) input.enabled = !isLocked;
        if (!isLocked) return;

        if (player.ThirdPersonController != null) player.ThirdPersonController.Sprint(false);
        this.StopPlayer();
        // Input tat roi thi khong ai cap nhat animator nua -> tu dua ve dung yen, khong thi chay tai cho
        Animator animator = player.GetComponent<Animator>();
        if (animator == null) return;
        animator.SetFloat("InputMagnitude", 0f);
        animator.SetFloat("InputVertical", 0f);
        animator.SetFloat("InputHorizontal", 0f);
    }

    protected virtual void StopPlayer()
    {
        Rigidbody body = PlayerCtrl.Instance.GetComponent<Rigidbody>();
        if (body != null && !body.isKinematic) body.velocity = new Vector3(0f, body.velocity.y, 0f);
    }

    // ===== Moi frame =====

    protected virtual void Update()
    {
        if (!this.isOpen) return;
        if (this.MustClose())
        {
            this.Close();
            return;
        }
        this.StopPlayer();
        this.AnimateDisplay();
    }

    protected virtual void LateUpdate()
    {
        if (this.isOpen) this.MoveCamera();
    }

    protected virtual bool MustClose()
    {
        if (!PlayerCtrl.HasInstance || PlayerCtrl.Instance.IsDead) return true;
        if (GameManager.HasInstance && GameManager.Instance.IsGameOver) return true;
        if (InventoryUI.HasInstance && InventoryUI.Instance.IsShow) return true;
        return UISetting.HasInstance && UISetting.Instance.IsShow;
    }

    // ===== Camera, den =====

    protected virtual void StartCamera()
    {
        this.cam = Camera.main.transform;
        this.side = this.GetSide(PlayerCtrl.Instance.transform.position);
        this.cameraTimer = 0f;
        this.cameraFrom = this.cam.position;
        this.rotationFrom = this.cam.rotation;
        this.cameraTo = transform.position + this.side * this.cameraBack + Vector3.up * this.cameraHeight;
        this.rotationTo = Quaternion.LookRotation(transform.position - this.cameraTo, Vector3.up);
    }

    // Player dung canh nao cua ban thi nhin tu canh do, cho do vat luon nam ngang ngay ngan
    protected virtual Vector3 GetSide(Vector3 player)
    {
        Vector3 offset = transform.InverseTransformPoint(player);
        float x = offset.x / this.tableSize.x;
        float z = offset.z / this.tableSize.y;
        if (Mathf.Abs(x) > Mathf.Abs(z)) return transform.right * Mathf.Sign(x);
        return transform.forward * Mathf.Sign(z);
    }

    protected virtual void MoveCamera()
    {
        if (this.cam == null) return;
        this.cameraTimer += Time.deltaTime;
        float percent = Mathf.SmoothStep(0f, 1f, this.cameraTimer / Mathf.Max(0.01f, this.cameraTime));
        this.cam.position = Vector3.Lerp(this.cameraFrom, this.cameraTo, percent);
        this.cam.rotation = Quaternion.Slerp(this.rotationFrom, this.rotationTo, percent);
    }

    protected virtual void CreateLight()
    {
        this.tableLight = new GameObject("DenBan").AddComponent<Light>();
        this.tableLight.transform.position = transform.position + this.side * 0.4f + Vector3.up * 1.2f;
        this.tableLight.type = LightType.Point;
        this.tableLight.range = 4f;
        this.tableLight.intensity = this.lightIntensity;
        this.tableLight.color = new Color(1f, 0.93f, 0.8f);
    }

    // ===== Mon do tren ban =====

    public virtual void Select(BenchEntry entry)
    {
        this.selected = entry;
        if (this.display != null) Destroy(this.display.gameObject);
        this.display = null;
        if (entry.Model == null) return;

        this.display = BenchModel.Create(entry, this.side);
        if (this.display == null) return;
        Bounds bounds = BenchModel.Measure(this.display);
        Vector3 center = transform.position + Vector3.up * (bounds.extents.y + 0.01f); // day model cham mat ban
        this.display.position += center - bounds.center;
        this.displayPosition = this.display.position;
        this.displayScale = this.display.localScale;
        this.dropTimer = 0.25f;
        this.pulseTimer = 0f;
        this.AnimateDisplay();
    }

    protected virtual void AnimateDisplay()
    {
        if (this.display == null) return;
        this.dropTimer = Mathf.Max(0f, this.dropTimer - Time.deltaTime);
        this.pulseTimer = Mathf.Max(0f, this.pulseTimer - Time.deltaTime);
        float height = this.dropTimer / 0.25f;
        this.display.position = this.displayPosition + Vector3.up * (height * height * 0.25f);
        // Vua len cap: phong to 1 chut roi ve nhu cu
        this.display.localScale = this.displayScale * (1f + Mathf.Sin(this.pulseTimer / 0.4f * Mathf.PI) * 0.12f);
    }

    // ===== Nang cap =====

    public virtual bool Upgrade(ShopItemSO item, out string message)
    {
        message = "";
        if (!ShopManager.HasInstance || !ShopManager.Instance.Buy(item, out message)) return false;
        this.pulseTimer = 0.4f;
        float volume = ShopInteract.GetSfxVolume(this.soundVolume);
        if (this.fixSound != null)
        {
            this.fixSource.volume = volume;
            this.fixSource.Play();
        }
        if (this.upgradeSound != null)
        {
            this.upgradeSource.volume = volume;
            this.upgradeSource.Stop();
            this.upgradeSource.PlayDelayed(this.fixSound != null ? this.upgradeDelay : 0f);
        }
        return true;
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(this.tableSize.x, 0.02f, this.tableSize.y));
    }
}
