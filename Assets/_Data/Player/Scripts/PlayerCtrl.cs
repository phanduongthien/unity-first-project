using Invector.vCharacterController;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class PlayerCtrl : SaiSingleton<PlayerCtrl>
{
    [SerializeField]protected vThirdPersonCamera vThirdPersonCamera;
    [SerializeField]protected vThirdPersonAnimator vThirdPersonAnimator;
    [SerializeField] protected vThirdPersonController vThirdPersonController;
    public vThirdPersonCamera ThirdPersonCamera => vThirdPersonCamera;
    public vThirdPersonController ThirdPersonController => vThirdPersonController;
    [SerializeField] protected Weapon weapons;
    public Weapon Weapons => weapons;
    [SerializeField] protected Rig headAimRig;
    [SerializeField] protected Rig handAimRig;
    public Rig HeadAimRig => headAimRig;
    public Rig HandAimRig => handAimRig;
    [SerializeField] CrossHairPointer crossHairPointer;
    public CrossHairPointer CrossHairPointer => crossHairPointer;
    [SerializeField] LevelAbstract level;
    public LevelAbstract Level => level;
    [SerializeField] protected PlayerDameReceiver dameReceiver;
    public PlayerDameReceiver DameReceiver => dameReceiver;
    public bool IsDead => this.dameReceiver != null && this.dameReceiver.IdDead;
    protected Renderer[] hiddenRenderers = new Renderer[0];
    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadvThirdPersonCamera();
        this.LoadvThirdPersonAnimator();
        this.loadvThirdPersonController();
        this.LoadAimRigs();
        this.LoadWeapons();          // them dong nay
        this.LoadCrossHairPointer();
        this.LoadLevel();
        this.LoadDameReceiver();
        this.LoadSword();
    }
    // AttackSword: chem + ulti. SwordSkills: skill Z X C V. PlayerPotion: bam H uong mau. PlayerGrenade: phim F cam va nem luu dan. WeaponSwitcher: doi vu khi bang phim so. Chua gan thi tu them
    protected virtual void LoadSword()
    {
        if (GetComponent<AttackSword>() == null) gameObject.AddComponent<AttackSword>();
        if (GetComponent<SwordSkills>() == null) gameObject.AddComponent<SwordSkills>();
        if (GetComponent<PlayerPotion>() == null) gameObject.AddComponent<PlayerPotion>();
        if (GetComponent<PlayerGrenade>() == null) gameObject.AddComponent<PlayerGrenade>();
        if (GetComponent<WeaponSwitcher>() == null) gameObject.AddComponent<WeaponSwitcher>();
        if (GetComponent<PlayerWater>() == null) gameObject.AddComponent<PlayerWater>(); // loi nuoc di cham lai
    }
    protected virtual void LoadDameReceiver()
    {
        if (this.dameReceiver != null) return;
        this.dameReceiver = GetComponent<PlayerDameReceiver>();
        if (this.dameReceiver != null) return;
        // Chua gan thi tu them, mau mac dinh 100
        this.dameReceiver = gameObject.AddComponent<PlayerDameReceiver>();
        this.dameReceiver.SetMaxHP(100);
        Debug.Log(transform.name + ": tu them PlayerDameReceiver", gameObject);
    }

    [Header("Chet")]
    [SerializeField] protected float bodyTime = 4f; // nga xuong roi nam lai bao lau thi xac bien mat
    protected Coroutine deathRoutine;

    // Chet: khoa dieu khien, nga xuong, mot luc sau moi an nhan vat. Song lai: mo lai nhu cu.
    public virtual void SetAlive(bool alive)
    {
        if (!alive && PlayerGrenade.HasInstance) PlayerGrenade.Instance.ForceStop(); // cat luu dan, hien lai vu khi
        vThirdPersonInput input = GetComponent<vThirdPersonInput>();
        if (input != null) input.enabled = alive;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!alive) rb.velocity = Vector3.zero;
            rb.isKinematic = !alive; // khong roi xuyen dat khi dang an
        }

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = alive; // quai va dan khong trung xac

        AttackSword attack = GetComponent<AttackSword>();
        if (this.deathRoutine != null) StopCoroutine(this.deathRoutine);
        this.deathRoutine = null;
        if (!alive)
        {
            bool hasClip = attack != null && attack.PlayExtra("Death", 2f, 0f, 1f, true);
            if (hasClip) this.deathRoutine = StartCoroutine(this.DeathRoutine());
            else this.HideBody(); // chua chay menu Tools/Kiem/1: an luon nhu cu
        }
        else
        {
            if (attack != null) attack.StopExtra(true);
            foreach (Renderer r in this.hiddenRenderers) if (r != null) r.enabled = true;
            this.hiddenRenderers = new Renderer[0];
        }
    }

    // Chet tren khong thi roi xuong dat (Rigidbody dang kinematic nen phai tu keo xuong)
    protected virtual IEnumerator DeathRoutine()
    {
        float speed = 0f;
        for (float t = 0f; t < this.bodyTime; t += Time.fixedDeltaTime)
        {
            yield return new WaitForFixedUpdate();
            if (!SwordSkills.FindGround(transform.position, 0.5f, 60f, out Vector3 ground)) continue;
            speed += 20f * Time.fixedDeltaTime;
            Vector3 pos = transform.position;
            pos.y = Mathf.MoveTowards(pos.y, ground.y, speed * Time.fixedDeltaTime);
            if (pos.y <= ground.y) speed = 0f;
            transform.position = pos;
        }
        this.deathRoutine = null;
        this.HideBody();
    }

    protected virtual void HideBody()
    {
        if (this.hiddenRenderers.Length > 0) return;
        // Chi an nhung renderer dang hien, luc song lai chi bat lai dung may cai do
        List<Renderer> list = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            list.Add(r);
        }
        this.hiddenRenderers = list.ToArray();
    }

    public virtual void Teleport(Vector3 position, Quaternion rotation)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.position = position; rb.rotation = rotation; rb.velocity = Vector3.zero; }
        transform.SetPositionAndRotation(position, rotation);
    }
    protected virtual void LoadLevel()
    {
        if (this.level != null) return;
        this.level = GetComponentInChildren<LevelAbstract>();
    }

    protected virtual void LoadCrossHairPointer()
    {
        if (this.crossHairPointer != null) return;
        this.crossHairPointer = GetComponentInChildren<CrossHairPointer>();
        // CrossHairPointer nam ngoai Player thi tim trong ca scene
        if (this.crossHairPointer == null) this.crossHairPointer = FindAnyObjectByType<CrossHairPointer>();
    }

    protected virtual void LoadWeapons()
    {
        if (this.weapons != null) return;
        this.weapons = GetComponentInChildren<Weapon>(true);
        Debug.Log(transform.name + ": LoadWeapons", gameObject);
    }

    protected void LoadAimRigs()
    {
        foreach (Rig rig in GetComponentsInChildren<Rig>(true))
        {
            if (headAimRig == null && rig.name == "HeadAimRig") headAimRig = rig;
            if (handAimRig == null && rig.name == "HandAimRig") handAimRig = rig;
        }
        Debug.Log(transform.name + " LoadAimRigs", gameObject);
    }
    protected void LoadvThirdPersonCamera()
    {
        if (vThirdPersonCamera != null)
        {
            return;
        }
        this.vThirdPersonCamera = FindAnyObjectByType<vThirdPersonCamera>();
        Debug.Log(transform.name + " LoadvThirdPersonCamera", gameObject);
    }
    protected void LoadvThirdPersonAnimator()
    {
        if (vThirdPersonAnimator != null)
        {
            return;
        }
        this.vThirdPersonAnimator = GetComponent<vThirdPersonAnimator>();
        Debug.Log(transform.name + " LoadvThirdPersonAnimator", gameObject);
    }
    protected void loadvThirdPersonController()
    {
        if (vThirdPersonController != null)
        {
            return;
        }
        this.vThirdPersonController = GetComponent<vThirdPersonController>();
        Debug.Log(transform.name + " loadvThirdPersonController", gameObject);
    }

}
