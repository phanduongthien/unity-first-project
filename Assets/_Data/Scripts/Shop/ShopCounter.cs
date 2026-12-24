using UnityEngine;

// Quay tinh tien trong Shop. Dung gan quay, giu E de tra tien ca gio hang (ShopCart).
public class ShopCounter : SaiMonoBehaviour
{
    [SerializeField] protected float payDistance = 1.3f; // cach mep quay bao nhieu met thi tra tien duoc
    protected Renderer counterRenderer;

    public static ShopCounter Current { get; private set; }

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.counterRenderer = GetComponentInChildren<Renderer>();
    }

    protected virtual void OnEnable()
    {
        Current = this;
    }

    protected virtual void OnDisable()
    {
        if (Current == this) Current = null;
    }

    public virtual bool IsNear(Vector3 position)
    {
        if (this.counterRenderer == null) return false;
        return this.counterRenderer.bounds.SqrDistance(position + Vector3.up * 0.5f) <= this.payDistance * this.payDistance;
    }
}
