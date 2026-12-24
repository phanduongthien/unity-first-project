using UnityEngine;

// Bam E voi ban nang cap va cua. Moi luc chi chon 1 thu: hang tren ke, quay tinh tien (ShopCart) duoc uu tien,
// roi toi ban nang cap, cuoi cung la cua. Chu huong dan do UIShopCart hien.
public class ShopInteract : SaiSingleton<ShopInteract>
{
    [SerializeField] protected float lookAngle = 70f;  // cua lech khoi huong nhin toi da bao nhieu do
    [SerializeField] protected float touchDistance = 0.9f; // sat cua qua thi khong can nhin thang vao

    protected ShopDoor door;
    protected UpgradeBench bench;
    public string Prompt { get; protected set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    protected static void AutoCreate()
    {
        if (FindAnyObjectByType<ShopInteract>() != null) return;
        new GameObject("ShopInteract").AddComponent<ShopInteract>();
    }

    // Am luong theo thanh SFX trong Setting
    public static float GetSfxVolume(float multiplier)
    {
        float volume = SoundManager.HasInstance ? SoundManager.Instance.VolumeSfx : 0.15f;
        return Mathf.Clamp01(volume * multiplier);
    }

    // LateUpdate: chac chan InputHotkeys.Update da doc phim cua frame nay
    protected virtual void LateUpdate()
    {
        this.Prompt = "";
        if (!InputHotkeys.HasInstance || !PlayerCtrl.HasInstance) return;
        bool isPressed = InputHotkeys.Instance.IsToogleShopUI;

        if (UpgradeBench.IsOpen)
        {
            if (isPressed) UpgradeBench.Current.Close();
            return;
        }
        if (PlayerCtrl.Instance.IsDead) return;
        if (InputManager.HasInstance && InputManager.Instance.IsUIOpen()) return;
        if (ShopCart.HasInstance && (ShopCart.Instance.Focus != null || ShopCart.Instance.IsAtCounter)) return;

        this.FindTarget();
        this.Prompt = this.GetPrompt();
        if (!isPressed) return;
        if (this.bench != null) this.bench.Open();
        else if (this.door != null && !this.IsStandingInDoor()) this.door.Toggle();
    }

    protected virtual void FindTarget()
    {
        this.door = null;
        this.bench = null;
        Vector3 player = PlayerCtrl.Instance.transform.position;
        if (UpgradeBench.Current != null && UpgradeBench.Current.IsNear(player))
        {
            this.bench = UpgradeBench.Current;
            return;
        }
        this.door = this.FindDoor(player);
    }

    // Cua gan tam nhin nhat trong tam voi
    protected virtual ShopDoor FindDoor(Vector3 player)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        Vector3 look = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        ShopDoor best = null;
        float bestAngle = this.lookAngle;
        foreach (ShopDoor other in ShopDoor.All)
        {
            Vector3 offset = Vector3.ProjectOnPlane(other.CenterWorld - player, Vector3.up);
            if (offset.magnitude > other.UseDistance) continue;
            float angle = offset.magnitude < this.touchDistance ? 0f : Vector3.Angle(look, offset);
            if (angle >= bestAngle) continue;
            bestAngle = angle;
            best = other;
        }
        return best;
    }

    protected virtual bool IsStandingInDoor()
    {
        return this.door.IsOpen && this.door.IsInDoorway(PlayerCtrl.Instance.transform.position);
    }

    protected virtual string GetPrompt()
    {
        string key = InputHotkeys.Instance.ShopPanelKey.ToString();
        if (this.bench != null) return "Bam " + key + " de nang cap vu khi";
        if (this.door == null) return "";
        if (!this.door.IsOpen) return "Bam " + key + " de mo cua";
        return this.IsStandingInDoor() ? "" : "Bam " + key + " de dong cua";
    }
}
