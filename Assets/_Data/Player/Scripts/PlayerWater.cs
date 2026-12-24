using Invector.vCharacterController;
using UnityEngine;

// Loi trong nuoc thi di cham lai: mac dinh di bo, giu phim chay thi chay cham.
// PlayerCtrl tu them script nay vao player.
public class PlayerWater : SaiSingleton<PlayerWater>
{
    [SerializeField] protected float slowDepth = 0.4f;     // nuoc sau hon bay nhieu met (tinh tu ban chan) thi moi cham
    [SerializeField] protected float walkSpeed = 1.8f;     // binh thuong chay 4
    [SerializeField] protected float runSpeed = 2.8f;      // binh thuong chay nhanh 6
    [SerializeField] protected float airSpeed = 3.5f;      // binh thuong 5, de khong nhay lien tuc cho nhanh

    protected vThirdPersonController controller;
    protected float depth;
    protected bool isInWater;
    public bool IsInWater => isInWater;

    protected SpeedBackup freeBackup;
    protected SpeedBackup strafeBackup;
    protected float airBackup;

    protected struct SpeedBackup
    {
        public bool walkByDefault;
        public float walkSpeed;
        public float runningSpeed;
    }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this.controller == null) this.controller = GetComponent<vThirdPersonController>();
    }

    protected virtual void Update()
    {
        if (this.controller == null) return;
        this.depth = WaterFlow.GetDepth(transform.position);

        // Hai moc khac nhau de dung ngay mep nuoc khong bi luc nhanh luc cham
        if (!this.isInWater && this.depth > this.slowDepth) this.EnterWater();
        else if (this.isInWater && this.depth < this.slowDepth - 0.1f) this.ExitWater();
    }

    protected virtual void OnDisable()
    {
        if (this.isInWater) this.ExitWater();
    }

    protected virtual void EnterWater()
    {
        this.isInWater = true;
        this.freeBackup = this.SlowDown(this.controller.freeSpeed);
        this.strafeBackup = this.SlowDown(this.controller.strafeSpeed);
        this.airBackup = this.controller.airSpeed;
        this.controller.airSpeed = this.airSpeed;
    }

    protected virtual void ExitWater()
    {
        this.isInWater = false;
        this.Restore(this.controller.freeSpeed, this.freeBackup);
        this.Restore(this.controller.strafeSpeed, this.strafeBackup);
        this.controller.airSpeed = this.airBackup;
    }

    // walkByDefault = true thi Invector dung dang di bo, chan khong bi truot
    protected virtual SpeedBackup SlowDown(vThirdPersonMotor.vMovementSpeed speed)
    {
        SpeedBackup backup = new SpeedBackup
        {
            walkByDefault = speed.walkByDefault,
            walkSpeed = speed.walkSpeed,
            runningSpeed = speed.runningSpeed,
        };
        speed.walkByDefault = true;
        speed.walkSpeed = this.walkSpeed;
        speed.runningSpeed = this.runSpeed;
        return backup;
    }

    protected virtual void Restore(vThirdPersonMotor.vMovementSpeed speed, SpeedBackup backup)
    {
        speed.walkByDefault = backup.walkByDefault;
        speed.walkSpeed = backup.walkSpeed;
        speed.runningSpeed = backup.runningSpeed;
    }
}
