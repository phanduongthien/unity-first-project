using System.Collections.Generic;
using UnityEngine;

// Lam mat nuoc chay nhe: truot 2 lop van song theo 2 huong khac nhau.
// Dong thoi cho biet mot diem dang o sau bao nhieu duoi nuoc (PlayerWater dung de di cham lai).
// Gan san vao mat nuoc do Tools/Moi truong/7 va 8 tao ra.
[RequireComponent(typeof(Renderer))]
public class WaterFlow : MonoBehaviour
{
    [SerializeField] protected Vector2 speed = new Vector2(0.03f, 0.02f);         // lop song to
    [SerializeField] protected Vector2 detailSpeed = new Vector2(-0.07f, 0.03f);  // lop song nho

    protected static readonly int baseMapST = Shader.PropertyToID("_BaseMap_ST");
    protected static readonly int detailMapST = Shader.PropertyToID("_DetailAlbedoMap_ST");

    protected Renderer water;
    protected MaterialPropertyBlock block;
    protected Vector4 baseTiling;
    protected Vector4 detailTiling;
    protected bool canFlow;

    protected static readonly List<WaterFlow> waters = new List<WaterFlow>();
    protected readonly List<Rect> areas = new List<Rect>(); // cac o chu nhat ghep thanh mat nuoc


    protected virtual void Awake()
    {
        this.water = GetComponent<Renderer>();
        this.block = new MaterialPropertyBlock();
        this.LoadAreas();
        Material mat = this.water.sharedMaterial;
        if (mat == null || !mat.HasProperty("_BaseMap") || !mat.HasProperty("_DetailAlbedoMap"))
        {
            return;
        }
        this.canFlow = true;
        this.baseTiling = this.GetTiling(mat, "_BaseMap");
        this.detailTiling = this.GetTiling(mat, "_DetailAlbedoMap");
    }

    protected virtual void OnEnable()
    {
        waters.Add(this);
    }

    protected virtual void OnDisable()
    {
        waters.Remove(this);
    }

    // Luoi nuoc do EnvNhaNuocTool tao: cu 4 dinh la mot o chu nhat.
    // Khong dung Bounds vi ho hinh chu U, dung o khoang giua (tren dat kho) se bi tinh la duoi nuoc
    protected virtual void LoadAreas()
    {
        MeshFilter filter = GetComponent<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;
        Vector3[] points = filter.sharedMesh.vertices;
        for (int i = 0; i + 3 < points.Length; i += 4)
            this.areas.Add(Rect.MinMaxRect(points[i].x, points[i].z, points[i + 2].x, points[i + 2].z));
    }

    // Diem nay sau bao nhieu met duoi mat nuoc. 0 = khong o trong nuoc
    public static float GetDepth(Vector3 position)
    {
        float deepest = 0f;
        foreach (WaterFlow water in waters) deepest = Mathf.Max(deepest, water.DepthAt(position));
        return deepest;
    }

    protected virtual float DepthAt(Vector3 position)
    {
        Vector3 local = transform.InverseTransformPoint(position);
        Vector2 spot = new Vector2(local.x, local.z);
        foreach (Rect area in this.areas)
            if (area.Contains(spot)) return transform.TransformPoint(local.x, 0f, local.z).y - position.y;
        return 0f;
    }

    protected virtual Vector4 GetTiling(Material mat, string map)
    {
        Vector2 scale = mat.GetTextureScale(map);
        Vector2 offset = mat.GetTextureOffset(map);
        return new Vector4(scale.x, scale.y, offset.x, offset.y);
    }

    protected virtual void Update()
    {
        if (!this.canFlow) return;
        // Dung PropertyBlock de khong sua vao file material
        this.block.SetVector(baseMapST, this.Slide(this.baseTiling, this.speed));
        this.block.SetVector(detailMapST, this.Slide(this.detailTiling, this.detailSpeed));
        this.water.SetPropertyBlock(this.block);
    }

    protected virtual Vector4 Slide(Vector4 tiling, Vector2 flow)
    {
        // Repeat ve 0..1 de choi lau so khong bi lon qua lam van song giat
        tiling.z = Mathf.Repeat(tiling.z + flow.x * Time.time, 1f);
        tiling.w = Mathf.Repeat(tiling.w + flow.y * Time.time, 1f);
        return tiling;
    }
}
