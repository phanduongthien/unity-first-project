using UnityEngine;

// Vong tron canh bao tren mat dat: vong ngoai = vung se bi dap trung, vong trong lon dan = sap dap toi noi.
// EnemyAttackJump tu tao ra bang code, khong can gan tay.
public class AoeRing : MonoBehaviour
{
    protected const int pointCount = 48;
    protected LineRenderer outer;
    protected LineRenderer inner;
    protected float radius = 1f;

    public static AoeRing Create(string ringName, Color color)
    {
        AoeRing ring = new GameObject(ringName).AddComponent<AoeRing>();
        ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // nam phang tren mat dat
        ring.outer = ring.CreateLine("Outer", color, 0.18f);
        ring.inner = ring.CreateLine("Inner", color, 0.08f);
        ring.gameObject.SetActive(false);
        return ring;
    }

    protected virtual LineRenderer CreateLine(string lineName, Color color, float width)
    {
        GameObject obj = new GameObject(lineName);
        obj.transform.SetParent(transform, false);
        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = GetMaterial();
        line.useWorldSpace = false;
        line.loop = true;
        line.alignment = LineAlignment.TransformZ;
        line.widthMultiplier = width;
        line.startColor = color;
        line.endColor = color;
        line.positionCount = pointCount;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    // Moi vong dung chung 1 material -> khong tao them rac
    protected static Material sharedMat;
    protected static Material GetMaterial()
    {
        if (sharedMat == null) sharedMat = new Material(Shader.Find("Sprites/Default"));
        return sharedMat;
    }

    public virtual void Show(Vector3 center, float newRadius)
    {
        this.radius = newRadius;
        transform.position = center + Vector3.up * 0.08f; // nhac len 1 chut cho khoi chim vao san
        this.DrawCircle(this.outer, newRadius);
        this.SetProgress(0f);
        gameObject.SetActive(true);
    }

    // progress 0..1: 1 = dap xuong
    public virtual void SetProgress(float progress)
    {
        this.DrawCircle(this.inner, Mathf.Max(0.05f, this.radius * Mathf.Clamp01(progress)));
    }

    public virtual void Hide()
    {
        gameObject.SetActive(false);
    }

    protected virtual void DrawCircle(LineRenderer line, float r)
    {
        for (int i = 0; i < pointCount; i++)
        {
            float angle = i * Mathf.PI * 2f / pointCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f));
        }
    }
}
