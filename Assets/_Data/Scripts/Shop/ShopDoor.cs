using System.Collections.Generic;
using UnityEngine;

public enum DoorType
{
    Swing, // cua ban le, xoay quanh 1 canh
    Roll,  // cua cuon cua gara, truot len roi gap vao tran
}

// Cua mo / dong khi bam E (ShopInteract goi Toggle). Model khong co animation san nen chuyen dong tinh bang code.
// Menu Tools > Cua hang > 1 tu gan vao cac canh cua.
public class ShopDoor : SaiMonoBehaviour
{
    [SerializeField] protected DoorType type = DoorType.Swing;
    [SerializeField] protected float useDistance = 2.3f;   // dung cach giua cua bao xa thi bam E duoc
    [SerializeField] protected float doorWidth = 1.2f;
    [SerializeField] protected float moveTime = 0.7f;      // mo het mat bao nhieu giay
    [SerializeField] protected Vector3 center;             // giua o cua, theo toa do cua canh cua
    [SerializeField] protected Collider blocker;           // chan nguoi di xuyen qua

    [Header("Am thanh")]
    [SerializeField] protected AudioClip moveSound;
    [SerializeField] protected float soundVolume = 4f;     // nhan voi thanh am luong SFX trong Setting

    [Header("Cua ban le")]
    [SerializeField] protected float openAngle = 80f;
    [SerializeField] protected Vector3 hinge;              // vi tri ban le, theo toa do cua canh cua

    [Header("Cua cuon")]
    [SerializeField] protected float rollHeight = 2f;      // len toi day thi bat dau gap vao trong
    [SerializeField] protected float rollRadius = 0.2f;
    [SerializeField] protected float rollTravel = 2.2f;    // canh cua di chuyen tong cong bao nhieu met

    // Moi cua trong scene, ShopInteract tim cua gan nhat trong nay
    public static readonly List<ShopDoor> All = new List<ShopDoor>();

    protected float openPercent = 0f; // 0 = dong, 1 = mo het
    protected bool isOpen = false;
    public bool IsOpen => isOpen;
    protected Vector3 centerWorld;
    public Vector3 CenterWorld => centerWorld;
    public float UseDistance => useDistance;
    protected Vector3 closedPosition;
    protected Quaternion closedRotation;
    protected Vector3 widthDir; // doc theo be ngang o cua
    protected Vector3 frontDir; // vuong goc voi canh cua
    protected AudioSource audioSource;

    protected class Bone
    {
        public Transform transform;
        public Vector3 position;    // luc cua dong, theo toa do cua canh cua
        public Quaternion rotation;
    }
    protected List<Bone> bones = new List<Bone>(); // cac khop cua cua cuon, xep tu duoi len

    public virtual void SetupSwing(Vector3 newCenter, Vector3 newHinge, float angle, Collider newBlocker, AudioClip sound)
    {
        this.type = DoorType.Swing;
        this.center = newCenter;
        this.hinge = newHinge;
        this.openAngle = angle;
        this.blocker = newBlocker;
        this.moveSound = sound;
        this.moveTime = 0.9f;
    }

    public virtual void SetupRoll(Vector3 newCenter, Collider newBlocker, AudioClip sound)
    {
        this.type = DoorType.Roll;
        this.center = newCenter;
        this.blocker = newBlocker;
        this.moveSound = sound;
        this.moveTime = 2.5f;
        this.useDistance = 3f;
        this.doorWidth = 2.7f;
    }

    protected virtual void OnEnable()
    {
        All.Add(this);
    }

    protected virtual void OnDisable()
    {
        All.Remove(this);
    }

    protected override void Start()
    {
        base.Start();
        this.closedPosition = transform.localPosition;
        this.closedRotation = transform.localRotation;
        this.centerWorld = transform.TransformPoint(this.center);
        this.widthDir = transform.right;
        this.frontDir = transform.forward;
        if (this.type == DoorType.Roll) this.LoadBones();
        this.CreateAudio();
    }

    protected virtual void CreateAudio()
    {
        if (this.moveSound == null) return;
        this.audioSource = gameObject.AddComponent<AudioSource>();
        this.audioSource.playOnAwake = false;
        this.audioSource.clip = this.moveSound;
        this.audioSource.spatialBlend = 1f; // am thanh 3D: di xa thi nho dan
        this.audioSource.minDistance = 3f;
        this.audioSource.maxDistance = 25f;
    }

    protected virtual void LoadBones()
    {
        SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>();
        if (skin == null) return;
        skin.updateWhenOffscreen = true; // khop di chuyen thi khung bao cung tinh lai, khong bi mat hinh
        foreach (Transform bone in skin.bones)
        {
            this.bones.Add(new Bone
            {
                transform = bone,
                position = transform.InverseTransformPoint(bone.position),
                rotation = Quaternion.Inverse(transform.rotation) * bone.rotation,
            });
        }
        this.bones.Sort((a, b) => a.position.y.CompareTo(b.position.y));
    }

    // Player dang dung ngay o cua thi khong dong, tranh kep nguoi
    public virtual bool IsInDoorway(Vector3 position)
    {
        Vector3 offset = position - this.centerWorld;
        return Mathf.Abs(Vector3.Dot(offset, this.widthDir)) < this.doorWidth * 0.5f + 0.2f
            && Mathf.Abs(Vector3.Dot(offset, this.frontDir)) < 0.6f;
    }

    public virtual void Toggle()
    {
        this.isOpen = !this.isOpen;
        if (this.audioSource == null) return;
        this.audioSource.volume = ShopInteract.GetSfxVolume(this.soundVolume);
        this.audioSource.Play();
    }

    protected virtual void Update()
    {
        float target = this.isOpen ? 1f : 0f;
        if (this.openPercent == target) return;
        this.openPercent = Mathf.MoveTowards(this.openPercent, target, Time.deltaTime / this.moveTime);
        float percent = Mathf.SmoothStep(0f, 1f, this.openPercent);
        if (this.type == DoorType.Roll) this.Roll(percent);
        else this.Swing(percent);
        if (this.blocker != null) this.blocker.enabled = this.IsBlocking();
    }

    protected virtual bool IsBlocking()
    {
        // Collider nam tren canh cua: dang quay thi tat de khong hat player, dung yen (dong hoac mo het) thi chan
        if (this.blocker.transform.IsChildOf(transform)) return this.openPercent <= 0f || this.openPercent >= 1f;
        // Hop chan ca o cua (cua cuon): cuon len hon nua thi cho di qua
        return this.openPercent < 0.6f;
    }

    // Xoay ma ban le dung yen: xoay truoc, roi doi vi tri de diem ban le ve cho cu
    protected virtual void Swing(float percent)
    {
        Quaternion rotation = this.closedRotation * Quaternion.Euler(0f, this.openAngle * percent, 0f);
        Vector3 scaledHinge = Vector3.Scale(this.hinge, transform.localScale);
        transform.localRotation = rotation;
        transform.localPosition = this.closedPosition + this.closedRotation * scaledHinge - rotation * scaledHinge;
    }

    // Moi khop truot tren cung 1 duong ray: di thang len, uon cong, roi nam ngang duoi tran
    protected virtual void Roll(float percent)
    {
        if (this.bones.Count == 0) return;
        float bottom = this.bones[0].position.y;
        for (int i = 0; i < this.bones.Count; i++)
        {
            Bone bone = this.bones[i];
            float length = bone.position.y - bottom + this.rollTravel * percent;
            float next = i + 1 < this.bones.Count
                ? this.bones[i + 1].position.y - bottom + this.rollTravel * percent
                : length + 0.5f;
            Vector3 point = this.GetRail(length, bottom);
            Vector3 direction = this.GetRail(next, bottom) - point;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, direction) * bone.rotation;
            Vector3 position = new Vector3(bone.position.x, point.y, bone.position.z + point.z);
            bone.transform.SetPositionAndRotation(transform.TransformPoint(position), transform.rotation * rotation);
        }
    }

    // Diem tren duong ray, cach day cua length met. Phia trong gara la -Z
    protected virtual Vector3 GetRail(float length, float bottom)
    {
        float height = bottom + length;
        if (height <= this.rollHeight) return new Vector3(0f, height, 0f);
        float rest = height - this.rollHeight;
        float curve = this.rollRadius * Mathf.PI * 0.5f;
        if (rest < curve)
        {
            float angle = rest / this.rollRadius;
            return new Vector3(0f, this.rollHeight + Mathf.Sin(angle) * this.rollRadius, (Mathf.Cos(angle) - 1f) * this.rollRadius);
        }
        return new Vector3(0f, this.rollHeight + this.rollRadius, -this.rollRadius - (rest - curve));
    }
}
