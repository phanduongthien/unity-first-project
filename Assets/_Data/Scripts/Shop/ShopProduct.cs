using System.Collections.Generic;
using UnityEngine;

// 1 mon hang bay tren ke trong Shop. Nhin vao roi giu E de bo vao gio (ShopCart).
// Menu Tools > Cua hang > 1 bay san, muon doi cho thi keo object nay trong scene.
public class ShopProduct : SaiMonoBehaviour
{
    [SerializeField] protected ShopItemSO item;
    public ShopItemSO Item => item;
    [SerializeField] protected Transform model;
    [SerializeField] protected float liftHeight = 0.04f; // dang nhin vao thi nhac len mot chut
    [SerializeField] protected Vector3 frontDir;         // mat ke quay ra huong nao, (0,0,0) = lay duoc tu moi phia
    protected Vector3 modelPosition;
    protected bool isFocused = false;

    // Moi mon dang bay trong scene
    public static readonly List<ShopProduct> All = new List<ShopProduct>();

    public bool IsShown => this.model != null && this.model.gameObject.activeSelf;

    // front: huong tu ke ra loi di, theo toa do the gioi
    public virtual void Setup(ShopItemSO newItem, Transform newModel, Vector3 front)
    {
        this.frontDir = transform.InverseTransformDirection(front);
        this.item = newItem;
        this.model = newModel;
    }

    protected override void Awake()
    {
        base.Awake();
        if (this.model != null) this.modelPosition = this.model.localPosition;
    }

    protected virtual void OnEnable()
    {
        All.Add(this);
    }

    protected virtual void OnDisable()
    {
        All.Remove(this);
    }

    // Dung sau lung ke thi khong lay duoc hang xuyen qua vach
    public virtual bool IsInFront(Vector3 position)
    {
        if (this.frontDir == Vector3.zero) return true;
        return Vector3.Dot(position - transform.position, transform.TransformDirection(this.frontDir)) > 0.1f;
    }

    public virtual void SetFocus(bool focus)
    {
        this.isFocused = focus;
    }

    protected virtual void Update()
    {
        if (this.model == null || this.item == null) return;
        bool isShown = !this.IsTaken();
        if (this.model.gameObject.activeSelf != isShown) this.model.gameObject.SetActive(isShown);

        Vector3 target = this.modelPosition + (this.isFocused ? Vector3.up * this.liftHeight : Vector3.zero);
        this.model.localPosition = Vector3.MoveTowards(this.model.localPosition, target, Time.deltaTime * 0.4f);
    }

    // Kiem, tia ngam chi co 1 cai: lay roi hoac mua roi thi ke trong
    protected virtual bool IsTaken()
    {
        if (this.item.IsConsumable) return false;
        if (ShopManager.HasInstance && ShopManager.Instance.IsMaxed(this.item)) return true;
        return ShopCart.HasInstance && ShopCart.Instance.CountOf(this.item) > 0;
    }
}
