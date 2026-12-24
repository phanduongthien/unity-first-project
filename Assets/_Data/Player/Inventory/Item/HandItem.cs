using UnityEngine;

// Dat 1 mon do (binh mau, luu dan) vao long ban tay player. Model lay tu ItemProfile.handModel.
public static class HandItem
{
    public static GameObject Create(ItemProfileSO profile, Animator animator, bool rightHand)
    {
        if (profile == null || profile.handModel == null) return null;
        if (animator == null || !animator.isHuman) return null;
        Transform hand = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        Transform index = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
        Transform middle = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
        Transform little = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
        Transform thumb = animator.GetBoneTransform(rightHand ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal);
        if (hand == null) return null;

        GameObject model = CreateModel(profile, out Bounds bounds);

        // Than mon do (truc Y cua model) doc theo long ban tay, dau tren ve phia ngon tro
        Vector3 center = hand.position;
        Vector3 up = Vector3.up;
        if (index != null && middle != null && little != null && thumb != null)
        {
            up = (index.position - little.position).normalized;
            Vector3 fingers = middle.position - hand.position;
            Vector3 palm = Vector3.Cross(up, fingers).normalized;
            if (Vector3.Dot(palm, thumb.position - hand.position) < 0f) palm = -palm;
            float radius = Mathf.Min(bounds.extents.x, bounds.extents.z);
            center += fingers * 0.8f + palm * (radius + 0.012f); // 0.012: be day ban tay
        }
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, up);
        // Goc cua model thuong nam o day, doi lai de tam mon do nam giua long ban tay
        model.transform.SetPositionAndRotation(center - rotation * bounds.center, rotation);
        model.transform.SetParent(hand, true); // true: giu nguyen kich thuoc that du xuong co scale
        return model;
    }

    // Tao model chi de nhin. bounds: kich thuoc that, do luc model dung thang o goc toa do
    public static GameObject CreateModel(ItemProfileSO profile, out Bounds bounds)
    {
        GameObject model = Object.Instantiate(profile.handModel, Vector3.zero, Quaternion.identity);
        model.name = "Model" + profile.itemCode;
        model.transform.localScale *= profile.handScale;
        // Con collider se day player
        foreach (Collider col in model.GetComponentsInChildren<Collider>()) col.enabled = false;

        bounds = new Bounds();
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            if (i == 0) bounds = renderers[i].bounds;
            else bounds.Encapsulate(renderers[i].bounds);
        }
        return model;
    }
}
