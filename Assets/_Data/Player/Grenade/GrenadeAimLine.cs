using UnityEngine;

// Tia ngam luu dan (mua trong shop): ve truoc duong bay toi cho cham dau tien, va vong tron vung no o do.
// PlayerGrenade tu tao ra.
public class GrenadeAimLine : MonoBehaviour
{
    protected const float stepTime = 0.04f;  // cu bao nhieu giay bay thi ve 1 diem
    protected const int maxPoints = 90;

    protected LineRenderer line;
    protected Material material;
    protected AoeRing ring;
    protected GrenadeSO data;   // loai luu dan dang ve
    protected readonly Vector3[] points = new Vector3[maxPoints];

    public static GrenadeAimLine Create()
    {
        GrenadeAimLine aim = new GameObject("GrenadeAimLine").AddComponent<GrenadeAimLine>();
        aim.line = aim.gameObject.AddComponent<LineRenderer>();
        aim.material = new Material(Shader.Find("Sprites/Default"));
        aim.line.sharedMaterial = aim.material;
        aim.line.widthMultiplier = 0.05f;
        aim.line.numCapVertices = 4;
        aim.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        aim.line.receiveShadows = false;
        return aim;
    }

    // Moi loai luu dan 1 mau, lay theo mau chop sang luc no
    protected virtual void SetData(GrenadeSO newData)
    {
        if (this.data == newData) return;
        this.data = newData;
        Color color = newData.lightColor;
        this.line.startColor = new Color(color.r, color.g, color.b, 0.15f); // gan tay thi mo cho khoi vuong mat
        this.line.endColor = new Color(color.r, color.g, color.b, 0.95f);
        if (this.ring != null) Destroy(this.ring.gameObject);
        this.ring = AoeRing.Create("AoeRing_LuuDan", new Color(color.r, color.g, color.b, 0.8f));
    }

    public virtual void Show(GrenadeSO newData, Vector3 from, Vector3 velocity)
    {
        this.SetData(newData);
        gameObject.SetActive(true);

        int count = 1;
        this.points[0] = from;
        while (count < maxPoints)
        {
            float time = count * stepTime;
            Vector3 last = this.points[count - 1];
            Vector3 next = from + velocity * time + Physics.gravity * (0.5f * time * time);
            Vector3 move = next - last;
            bool isHit = GrenadeThrown.FindHit(last, move.normalized, move.magnitude, true, out float distance, out _);
            this.points[count] = isHit ? last + move.normalized * distance : next;
            count++;
            if (isHit) break;
        }
        this.line.positionCount = count;
        this.line.SetPositions(this.points);

        // Trung quai thi luu dan roi xuong chan no, nen vong ve o mat dat ben duoi
        Vector3 end = this.points[count - 1];
        if (SwordSkills.FindGround(end, 0.3f, 6f, out Vector3 ground)) this.ring.Show(ground, newData.radius);
        else this.ring.Hide();
    }

    public virtual void Hide()
    {
        if (this.ring != null) this.ring.Hide();
        gameObject.SetActive(false);
    }

    protected virtual void OnDestroy()
    {
        if (this.ring != null) Destroy(this.ring.gameObject);
        if (this.material != null) Destroy(this.material);
    }
}
