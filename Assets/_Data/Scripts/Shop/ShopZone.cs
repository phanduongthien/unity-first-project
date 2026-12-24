using UnityEngine;

public enum ShopType
{
    Shop, // mua do
    Gara, // nang cap
}

// Vung ben trong 1 cua hang. Player dung trong vung nay moi mua duoc (UIShop va ShopManager hoi ShopZone.Current).
// Luc Play tu gan vao Env/Shop/Shop va Env/Shop/Gara. Muon chinh kich thuoc thi tu keo script nay vao model:
// chon model se thay khung mau, sua Center va Size cho vua can nha.
public class ShopZone : SaiMonoBehaviour
{
    [SerializeField] protected ShopType type = ShopType.Shop;
    public ShopType Type => type;

    // Shop lay hang tren ke (ShopCart), Gara nang cap o ban (UpgradeBench).
    // Chua chay menu Tools > Cua hang > 1 nen chua co ke, ban thi van dung bang cu (UIShop)
    public bool HasPanel => this.type == ShopType.Gara ? UpgradeBench.Current == null : ShopProduct.All.Count == 0;

    // Tinh theo toa do rieng cua model, nen xoay hay doi cho model thi vung di theo
    [SerializeField] protected Vector3 center;
    [SerializeField] protected Vector3 size = Vector3.zero; // de 0 thi tu lay so do mac dinh ben duoi

    // Cua hang player dang dung ben trong, o ngoai thi null
    public static ShopZone Current { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    protected static void AutoCreate()
    {
        AddZone("Env/Shop/Shop", ShopType.Shop);
        AddZone("Env/Shop/Gara", ShopType.Gara);
    }

    protected static void AddZone(string path, ShopType zoneType)
    {
        foreach (ShopZone zone in FindObjectsByType<ShopZone>(FindObjectsSortMode.None))
        {
            if (zone.type == zoneType) return; // da tu gan bang tay
        }
        GameObject model = GameObject.Find(path);
        if (model == null)
        {
            Debug.LogWarning("Khong tim thay " + path + ". Hay keo script ShopZone vao model " + zoneType);
            return;
        }
        ShopZone newZone = model.AddComponent<ShopZone>();
        newZone.type = zoneType;
        newZone.SetDefaultSize();
    }

    protected override void Awake()
    {
        base.Awake();
        if (this.size == Vector3.zero) this.SetDefaultSize();
    }

    // Vua keo script vao model: doan loai cua hang theo ten model
    protected override void ResetValue()
    {
        base.ResetValue();
        this.type = transform.name.ToLower().Contains("gara") ? ShopType.Gara : ShopType.Shop;
        this.SetDefaultSize();
    }

    // So do ben trong 4 buc tuong cua 2 model, cong them nua met moi ben de vua buoc qua cua la tinh
    protected virtual void SetDefaultSize()
    {
        if (this.type == ShopType.Gara)
        {
            this.center = new Vector3(0f, 1.5f, -2.65f);
            this.size = new Vector3(13f, 7f, 16f);
            return;
        }
        this.center = new Vector3(2.5f, 1.5f, 17f);
        this.size = new Vector3(12f, 7f, 11f);
    }

    protected virtual void Update()
    {
        if (this.IsPlayerInside()) Current = this;
        else if (Current == this) Current = null;
    }

    protected virtual void OnDisable()
    {
        if (Current == this) Current = null;
    }

    protected virtual bool IsPlayerInside()
    {
        if (!PlayerCtrl.HasInstance || PlayerCtrl.Instance.IsDead) return false;
        return this.Contains(PlayerCtrl.Instance.transform.position);
    }

    public virtual bool Contains(Vector3 worldPosition)
    {
        Vector3 offset = transform.InverseTransformPoint(worldPosition) - this.center;
        return Mathf.Abs(offset.x) <= this.size.x * 0.5f
            && Mathf.Abs(offset.y) <= this.size.y * 0.5f
            && Mathf.Abs(offset.z) <= this.size.z * 0.5f;
    }

    public virtual string GetTitle()
    {
        return this.type == ShopType.Gara ? "GARA NANG CAP" : "SHOP MUA DO";
    }

    // Khung trong cua so Scene khi chon model, de canh cho vua can nha
    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = this.type == ShopType.Gara ? Color.cyan : Color.yellow;
        Gizmos.DrawWireCube(this.center, this.size);
    }
}
