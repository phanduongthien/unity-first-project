using System.Collections.Generic;
using UnityEngine;

// Tao ban sao chi co hinh (luoi + material) cua 1 prefab de bay len ban nang cap.
// Khong Instantiate ca prefab vi trong do co script, collider: sung may se ban that, gay phep se tu bay vao tay player.
public static class BenchModel
{
    // side: huong tu ban ve phia nguoi nhin
    public static Transform Create(BenchEntry entry, Vector3 side)
    {
        Transform root = new GameObject("DoTrenBan").transform;
        Transform source = entry.Model.transform;
        HashSet<Renderer> skipped = GetLowDetail(entry.Model);
        Transform biggest = null;
        float biggestSize = 0f;

        foreach (Renderer renderer in entry.Model.GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = GetMesh(renderer);
            if (mesh == null || !renderer.enabled || skipped.Contains(renderer) || !IsActive(renderer.transform, source)) continue;

            Transform part = new GameObject(renderer.name).transform;
            part.SetParent(root, false);
            Quaternion inverse = Quaternion.Inverse(source.rotation);
            part.localPosition = inverse * (renderer.transform.position - source.position);
            part.localRotation = inverse * renderer.transform.rotation;
            part.localScale = renderer.transform.lossyScale;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;

            float size = Vector3.Scale(mesh.bounds.size, part.localScale).magnitude;
            if (size <= biggestSize) continue;
            biggestSize = size;
            biggest = part;
        }
        if (biggest == null)
        {
            Object.Destroy(root.gameObject);
            return null;
        }

        root.rotation = entry.isLying ? GetLyingRotation(biggest, side) : Quaternion.LookRotation(side, Vector3.up);
        Vector3 total = Measure(root).size;
        float longest = Mathf.Max(total.x, total.y, total.z);
        if (longest > 0.0001f) root.localScale = Vector3.one * (entry.modelSize / longest);
        return root;
    }

    public static Bounds Measure(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static Mesh GetMesh(Renderer renderer)
    {
        if (renderer is SkinnedMeshRenderer skin) return skin.sharedMesh;
        if (!(renderer is MeshRenderer)) return null; // bo qua lua, khoi, vet sang
        MeshFilter filter = renderer.GetComponent<MeshFilter>();
        return filter != null ? filter.sharedMesh : null;
    }

    // Prefab chua nam trong scene nen activeInHierarchy khong dung duoc, phai tu hoi tung object cha
    static bool IsActive(Transform child, Transform root)
    {
        while (child != null && child != root)
        {
            if (!child.gameObject.activeSelf) return false;
            child = child.parent;
        }
        return true;
    }

    // LODGroup co nhieu luoi cua cung 1 mon: chi lay luoi dep nhat (LOD 0)
    static HashSet<Renderer> GetLowDetail(GameObject model)
    {
        HashSet<Renderer> result = new HashSet<Renderer>();
        foreach (LODGroup group in model.GetComponentsInChildren<LODGroup>(true))
        {
            LOD[] lods = group.GetLODs();
            for (int i = 1; i < lods.Length; i++)
                foreach (Renderer renderer in lods[i].renderers)
                    if (renderer != null) result.Add(renderer);
            if (lods.Length == 0) continue;
            foreach (Renderer renderer in lods[0].renderers) result.Remove(renderer);
        }
        return result;
    }

    // Chieu dai nam ngang truoc mat nguoi nhin, chieu mong nhat huong len troi
    static Quaternion GetLyingRotation(Transform part, Vector3 side)
    {
        Vector3 size = Vector3.Scale(part.GetComponent<MeshFilter>().sharedMesh.bounds.size, part.localScale);
        int longAxis = 0, thinAxis = 0;
        for (int i = 1; i < 3; i++)
        {
            if (Mathf.Abs(size[i]) > Mathf.Abs(size[longAxis])) longAxis = i;
            if (Mathf.Abs(size[i]) <= Mathf.Abs(size[thinAxis])) thinAxis = i;
        }
        if (longAxis == thinAxis) return Quaternion.LookRotation(side, Vector3.up);
        Vector3 longDir = part.localRotation * GetAxis(longAxis);
        Vector3 thinDir = part.localRotation * GetAxis(thinAxis);
        Vector3 right = Vector3.Cross(Vector3.up, -side);
        return Quaternion.LookRotation(Vector3.up, right) * Quaternion.Inverse(Quaternion.LookRotation(thinDir, longDir));
    }

    static Vector3 GetAxis(int index)
    {
        return index == 0 ? Vector3.right : index == 1 ? Vector3.up : Vector3.forward;
    }
}
