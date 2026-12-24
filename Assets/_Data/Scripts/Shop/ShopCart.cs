using System.Collections.Generic;
using UnityEngine;

// Gio hang trong Shop: nhin vao mon tren ke + giu E = bo vao gio, ra quay + giu E = tra tien.
// Chua tra tien ma ra khoi shop (hoac chet) thi hang tu tra ve ke. Tru tien va ap tac dung van do ShopManager lam.
public class ShopCart : SaiSingleton<ShopCart>
{
    [SerializeField] protected float holdTime = 0.5f;    // giu E bao lau
    [SerializeField] protected float reachDistance = 2.5f; // dung cach mon do bao xa thi lay duoc
    [SerializeField] protected float lookAngle = 18f;    // mon do lech khoi giua man hinh toi da bao nhieu do
    [SerializeField] protected float messageTime = 2.5f;

    protected List<ShopItemSO> items = new List<ShopItemSO>(); // moi phan tu = 1 mon, lay 3 binh mau thi co 3 phan tu
    public List<ShopItemSO> Items => items;

    protected ShopProduct focus;
    public ShopProduct Focus => focus;
    protected bool isAtCounter = false;
    public bool IsAtCounter => isAtCounter;

    protected float holdTimer = 0f;
    public float HoldPercent => Mathf.Clamp01(this.holdTimer / this.holdTime);
    protected bool waitRelease = false; // vua xong 1 viec thi phai tha E ra moi lam tiep

    protected string message = "";
    protected float messageTimer = 0f;
    public string Message => this.messageTimer > 0f ? this.message : "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    protected static void AutoCreate()
    {
        if (FindAnyObjectByType<ShopCart>() != null) return;
        new GameObject("ShopCart").AddComponent<ShopCart>();
    }

    protected override void Start()
    {
        base.Start();
        UIShopCart.Create(this);
    }

    // Dang trong Shop co bay hang tren ke
    public virtual bool IsShopping()
    {
        ShopZone zone = ShopZone.Current;
        return zone != null && zone.Type == ShopType.Shop && !zone.HasPanel && ShopManager.HasInstance;
    }

    protected virtual void Update()
    {
        if (this.messageTimer > 0f) this.messageTimer -= Time.deltaTime;
        if (!this.IsShopping())
        {
            this.LeaveShop();
            return;
        }
        this.FindTarget();
        this.CheckHold();
    }

    protected virtual void LeaveShop()
    {
        this.SetTarget(null, false);
        if (this.items.Count == 0) return;
        this.items.Clear();
        this.ShowMessage("Chua tra tien, hang da tra ve ke");
    }

    protected virtual void FindTarget()
    {
        Vector3 player = PlayerCtrl.Instance.transform.position;
        if (this.items.Count > 0 && ShopCounter.Current != null && ShopCounter.Current.IsNear(player))
        {
            this.SetTarget(null, true);
            return;
        }
        this.SetTarget(this.FindProduct(player + Vector3.up * 1.2f), false);
    }

    // Mon nao gan giua man hinh nhat va du gan de voi tay
    protected virtual ShopProduct FindProduct(Vector3 chest)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        ShopProduct best = null;
        float bestAngle = this.lookAngle;
        foreach (ShopProduct product in ShopProduct.All)
        {
            if (product.Item == null || !product.IsShown || !product.IsInFront(chest)) continue;
            Vector3 position = product.transform.position;
            if ((position - chest).sqrMagnitude > this.reachDistance * this.reachDistance) continue;
            float angle = Vector3.Angle(cam.transform.forward, position - cam.transform.position);
            if (angle >= bestAngle) continue;
            bestAngle = angle;
            best = product;
        }
        return best;
    }

    protected virtual void SetTarget(ShopProduct product, bool atCounter)
    {
        if (product == this.focus && atCounter == this.isAtCounter) return;
        if (this.focus != null) this.focus.SetFocus(false);
        this.focus = product;
        this.isAtCounter = atCounter;
        this.holdTimer = 0f;
        if (this.focus != null) this.focus.SetFocus(true);
    }

    protected virtual void CheckHold()
    {
        bool isHeld = InputHotkeys.HasInstance && InputHotkeys.Instance.IsInteractHeld();
        if (InputManager.HasInstance && InputManager.Instance.IsUIOpen()) isHeld = false; // dang mo tui do, setting
        if (!isHeld)
        {
            this.holdTimer = 0f;
            this.waitRelease = false;
            return;
        }
        if (this.waitRelease || (this.focus == null && !this.isAtCounter)) return;

        this.holdTimer += Time.deltaTime;
        if (this.holdTimer < this.holdTime) return;
        this.holdTimer = 0f;
        this.waitRelease = true;
        if (this.isAtCounter) this.Pay();
        else this.Take(this.focus.Item);
    }

    public virtual int CountOf(ShopItemSO item)
    {
        int count = 0;
        foreach (ShopItemSO other in this.items)
        {
            if (other == item) count++;
        }
        return count;
    }

    // Tong tien trong gio, tinh theo 1 loai tien
    public virtual int GetTotal(ItemCode currency)
    {
        int total = 0;
        for (int i = 0; i < this.items.Count; i++)
        {
            if (this.items[i].currency == currency) total += this.GetPriceAt(i);
        }
        return total;
    }

    // Gia cua mon thu index: neu mon do tang gia sau moi lan mua thi cai thu 2 trong gio dat hon cai dau
    protected virtual int GetPriceAt(int index)
    {
        ShopItemSO item = this.items[index];
        int before = 0;
        for (int i = 0; i < index; i++)
        {
            if (this.items[i] == item) before++;
        }
        return item.GetPrice(ShopManager.Instance.GetLevel(item.code) + before);
    }

    public virtual int GetNextPrice(ShopItemSO item)
    {
        return item.GetPrice(ShopManager.Instance.GetLevel(item.code) + this.CountOf(item));
    }

    public virtual bool CanTake(ShopItemSO item, out string reason)
    {
        if (!ShopManager.Instance.CanBuy(item, out reason)) return false;
        int count = this.CountOf(item);
        if (!item.IsConsumable && ShopManager.Instance.GetLevel(item.code) + count >= item.maxLevel)
        {
            reason = "Da co trong gio";
            return false;
        }
        if (this.GetTotal(item.currency) + this.GetNextPrice(item) > ShopManager.Instance.GetMoney(item.currency))
        {
            reason = "Khong du " + item.CurrencyName();
            return false;
        }
        return true;
    }

    protected virtual void Take(ShopItemSO item)
    {
        if (!this.CanTake(item, out string reason))
        {
            this.ShowMessage(reason);
            return;
        }
        this.items.Add(item);
        this.ShowMessage("Da lay " + item.displayName);
    }

    // Tra tien tung mon. Mon nao khong mua duoc (vi du nha da day mau) thi bo ra, khong mat tien mon do
    protected virtual void Pay()
    {
        int bought = 0;
        string failed = "";
        foreach (ShopItemSO item in this.items)
        {
            if (ShopManager.Instance.Buy(item, out string reason)) bought++;
            else failed = item.displayName + ": " + reason;
        }
        this.items.Clear();
        string text = "Da mua " + bought + " mon";
        if (failed != "") text += "\n" + failed;
        this.ShowMessage(text);
    }

    protected virtual void ShowMessage(string text)
    {
        this.message = text;
        this.messageTimer = this.messageTime;
    }
}
