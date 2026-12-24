using UnityEngine;

// 1 cay kiem dang nam trong tay player. WeaponSwitcher tao ra khi player co kiem.
// Moi goi asset lam kiem mot co, mot huong khac nhau, nen script tu do model roi xoay, thu phong cho vua tay.
public class SwordCtrl : WeaponAbstract
{
    [SerializeField] protected SwordSO sword;
    public SwordSO Sword => sword;
    protected Animator animator;
    protected Transform model;

    public static SwordCtrl Create(SwordSO sword, Transform holder, Animator animator)
    {
        if (sword == null || sword.prefab == null)
        {
            Debug.LogWarning("SwordSO chua co prefab kiem: " + (sword == null ? "null" : sword.name), sword);
            return null;
        }
        GameObject obj = new GameObject("Sword_" + sword.itemCode);
        obj.transform.SetParent(holder, false);
        SwordCtrl ctrl = obj.AddComponent<SwordCtrl>();
        ctrl.sword = sword;
        ctrl.animator = animator;
        ctrl.model = Instantiate(sword.prefab, obj.transform).transform;
        // Kiem chi de nhin, dame do AttackSword tinh -> tat collider keo day player
        foreach (Collider col in ctrl.model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        ctrl.FitToHand();
        return ctrl;
    }

    // Kiem khong ban dan nen khong can AttackPoint
    protected override void LoadAttackPoint()
    {
    }

#if UNITY_EDITOR
    // Trong Editor: sua so trong SwordSO la thay kiem doi ngay
    protected virtual void LateUpdate()
    {
        this.FitToHand();
    }
#endif

    public virtual void FitToHand()
    {
        if (this.model == null || this.animator == null || !this.animator.isHuman) return;
        MeshFilter meshFilter = this.model.GetComponentInChildren<MeshFilter>(true);
        if (meshFilter == null || meshFilter.sharedMesh == null) return;

        Transform holder = transform.parent;
        if (!this.GetHandPose(holder, out Vector3 grip, out Vector3 bladeDir, out Vector3 fingerDir)) return;

        // 1. Do model: cuoi chuoi o dau, mui kiem o dau (kiem nam doc theo truc Y cua mesh)
        Bounds bounds = meshFilter.sharedMesh.bounds;
        Vector3 bottom = this.ToModel(meshFilter, new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
        Vector3 top = this.ToModel(meshFilter, new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        Vector3 pommel = this.sword.tipAtTop ? bottom : top;
        Vector3 tip = this.sword.tipAtTop ? top : bottom;
        Vector3 side = this.ToModel(meshFilter, bounds.center + Vector3.right) - this.ToModel(meshFilter, bounds.center);
        Vector3 blade = tip - pommel;
        if (blade.sqrMagnitude < 0.000001f) return;

        // 2. Thu phong cho kiem dai dung sword.length met
        float holderScale = Mathf.Max(0.0001f, Mathf.Abs(holder.lossyScale.x));
        float scale = this.sword.length / (blade.magnitude * holderScale);

        // 3. Xoay: luoi kiem di ra phia ngon cai, canh sac huong theo ngon tay
        Quaternion modelRot = Quaternion.LookRotation(Vector3.Cross(side, blade), blade);
        Quaternion handRot = Quaternion.LookRotation(Vector3.Cross(fingerDir, bladeDir), bladeDir);
        Quaternion rotation = handRot * Quaternion.Inverse(modelRot);

        transform.localPosition = grip + this.sword.extraPosition / holderScale;
        transform.localRotation = Quaternion.Euler(this.sword.extraRotation);
        transform.localScale = Vector3.one;
        this.model.localScale = Vector3.one * scale;
        this.model.localRotation = rotation;
        this.model.localPosition = -(rotation * (Vector3.Lerp(pommel, tip, this.sword.gripRatio) * scale));
    }

    // Diem tren mesh -> toa do cua model (mesh co the nam o object con)
    protected virtual Vector3 ToModel(MeshFilter meshFilter, Vector3 meshPoint)
    {
        return this.model.InverseTransformPoint(meshFilter.transform.TransformPoint(meshPoint));
    }

    // Xuong goc cua cac ngon tay khong doi cho so voi ban tay, nen tu do suy ra duoc tay nam o dau, huong nao
    protected virtual bool GetHandPose(Transform holder, out Vector3 grip, out Vector3 bladeDir, out Vector3 fingerDir)
    {
        grip = Vector3.zero;
        bladeDir = Vector3.left;
        fingerDir = Vector3.up;
        Transform index = this.animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        Transform middle = this.animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
        Transform little = this.animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        Transform thumb = this.animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
        if (index == null || middle == null || little == null || thumb == null) return true; // nhan vat khong co xuong ngon tay

        Vector3 middlePos = holder.InverseTransformPoint(middle.position);
        Vector3 thumbPos = holder.InverseTransformPoint(thumb.position);
        bladeDir = (holder.InverseTransformPoint(index.position) - holder.InverseTransformPoint(little.position)).normalized;
        fingerDir = middlePos.normalized;
        Vector3 palm = Vector3.Cross(bladeDir, fingerDir).normalized;
        if (Vector3.Dot(palm, thumbPos) < 0f) palm = -palm; // ngon cai luon nam phia long ban tay
        grip = middlePos * 0.65f + palm * middlePos.magnitude * 0.25f;
        return true;
    }
}
