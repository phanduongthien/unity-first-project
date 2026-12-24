using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using IOPath = System.IO.Path; // project da co class Path (duong di cua quai) nen phai dat ten khac
using IOFile = System.IO.File;
using IODirectory = System.IO.Directory;

// Chuyen material cua cac goi moi truong (Built-in, HDRP) sang URP de het bi tim.
// Chi dung trong Editor, khong anh huong game.
public static class EnvUrpTool
{
    const string LIT = "Universal Render Pipeline/Lit";
    const string TREE = "Universal Render Pipeline/Nature/SpeedTree8";
    const string TERRAIN = "Universal Render Pipeline/Terrain/Lit";

    // Material goc duoc copy ra day (ngoai Assets) truoc khi sua
    const string BACKUP = "MaterialGoc";

    static readonly string[] folders =
    {
        "Assets/MarioParadiso",
        "Assets/TerrainDemoScene_HDRP",
        "Assets/Env/ALP_Assets",
        "Assets/BillemotdonggulLavaTubePack",
    };

    // Nhung gi can de dung mot material URP/Lit
    class LitInfo
    {
        public Tex baseMap, normal, metallic, occlusion, height, emission, detail, detailNormal;
        public Color color = Color.white;
        public Color emissionColor = Color.black;
        public float metallicValue, smoothness = 0.5f, normalScale = 1f, occlusionStrength = 1f, heightScale = 0.02f;
        public float cutoff = 0.5f;
        public bool alphaClip, transparent, doubleSided, smoothnessFromAlbedo;
        public bool keepSpecular = true;
    }

    class Tex
    {
        public Texture texture;
        public Vector2 scale = Vector2.one;
        public Vector2 offset = Vector2.zero;
    }

    // Doc thang du lieu luu trong file .mat. Shader goc bi hong thi mat.GetTexture() khong doc duoc,
    // nhung texture va so van con nam trong file.
    class Saved
    {
        readonly Dictionary<string, Tex> texs = new Dictionary<string, Tex>();
        readonly Dictionary<string, float> floats = new Dictionary<string, float>();
        readonly Dictionary<string, Color> colors = new Dictionary<string, Color>();

        public Saved(Material mat)
        {
            SerializedObject so = new SerializedObject(mat);
            SerializedProperty list = so.FindProperty("m_SavedProperties.m_TexEnvs");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                Texture texture = item.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (texture == null) continue;
                texs[item.FindPropertyRelative("first").stringValue] = new Tex
                {
                    texture = texture,
                    scale = item.FindPropertyRelative("second.m_Scale").vector2Value,
                    offset = item.FindPropertyRelative("second.m_Offset").vector2Value,
                };
            }

            list = so.FindProperty("m_SavedProperties.m_Floats");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                floats[item.FindPropertyRelative("first").stringValue] = item.FindPropertyRelative("second").floatValue;
            }

            list = so.FindProperty("m_SavedProperties.m_Colors");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                colors[item.FindPropertyRelative("first").stringValue] = item.FindPropertyRelative("second").colorValue;
            }
        }

        public Tex T(string name) { return texs.TryGetValue(name, out Tex t) ? t : null; }
        public float F(string name, float fallback) { return floats.TryGetValue(name, out float f) ? f : fallback; }
        public Color C(string name, Color fallback) { return colors.TryGetValue(name, out Color c) ? c : fallback; }
    }

    [MenuItem("Tools/Moi truong/1. Sua material tim (MarioParadiso, Terrain, cay soi, hang)")]
    public static void FixMaterials()
    {
        if (Shader.Find(LIT) == null || Shader.Find(TREE) == null || Shader.Find(TERRAIN) == null)
        {
            Debug.LogError("[EnvUrp] Khong tim thay shader URP, chua sua gi ca.");
            return;
        }

        int done = 0, skipped = 0;
        List<string> failed = new List<string>();

        foreach (string path in FindMaterials(folders))
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;
            if (mat.shader != null && mat.shader.name.StartsWith("Universal Render Pipeline/")) { skipped++; continue; }

            try
            {
                Backup(path);
                Convert(mat, path);
                EditorUtility.SetDirty(mat);
                done++;
            }
            catch (System.Exception e)
            {
                failed.Add(path + ": " + e.Message);
            }
        }

        AssetDatabase.SaveAssets();
        SceneView.RepaintAll();

        Debug.Log($"[EnvUrp] Xong: sua {done} material, bo qua {skipped} (da la URP), loi {failed.Count}. Ban goc nam o thu muc {BACKUP}.");
        foreach (string f in failed) Debug.LogError("[EnvUrp] " + f);
        Report(folders);
    }

    [MenuItem("Tools/Moi truong/2. Sua anh sang trang xoa cua goi HDRP (scene dang mo)")]
    public static void FixLights()
    {
        int count = 0;
        foreach (Light light in Object.FindObjectsOfType<Light>(true))
        {
            // HDRP tinh den bang lux (mat troi 130000), URP dung so quanh 1
            if (light.intensity < 100f) continue;
            Undo.RecordObject(light, "Ha den HDRP");
            light.intensity = light.type == LightType.Directional ? 1.3f : 3f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            EditorSceneManager.MarkSceneDirty(light.gameObject.scene);
            count++;
        }
        Debug.Log($"[EnvUrp] Da ha {count} den. Bam Ctrl+S neu muon luu scene.");
        ClearBakedLight();
    }

    // Lightmap, light probe va reflection probe cua goi nay nuong luc mat troi con 130000 lux,
    // nen ha den roi ma dat, da, cay van trang. Chi go trong scene cua goi, khong dung toi scene game.
    static void ClearBakedLight()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.path.StartsWith("Assets/TerrainDemoScene_HDRP/"))
        {
            Debug.Log("[EnvUrp] Scene dang mo khong phai scene cua goi HDRP nen giu nguyen anh sang nuong.");
            return;
        }

        Lightmapping.lightingDataAsset = null;
        LightmapSettings.lightmaps = new LightmapData[0];
        LightmapSettings.lightProbes = null;

        int probes = 0;
        foreach (ReflectionProbe probe in Object.FindObjectsOfType<ReflectionProbe>(true))
        {
            if (!probe.enabled) continue;
            Undo.RecordObject(probe, "Tat reflection probe HDRP");
            probe.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(probe);
            probes++;
        }

        // Bau troi HDRP nam trong Volume, URP khong doc duoc: dung troi mac dinh va mau nen co dinh
        if (RenderSettings.skybox == null)
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.19f, 0.17f);

        EditorSceneManager.MarkSceneDirty(scene);
        SceneView.RepaintAll();
        Debug.Log($"[EnvUrp] Da go anh sang nuong san va tat {probes} reflection probe.");
    }

    [MenuItem("Tools/Moi truong/3. Tim material con bi tim trong ca project")]
    public static void ReportAll()
    {
        Report(new[] { "Assets" });
    }

    static IEnumerable<string> FindMaterials(string[] roots)
    {
        string[] exist = roots.Where(AssetDatabase.IsValidFolder).ToArray();
        if (exist.Length == 0) return new string[0];
        return AssetDatabase.FindAssets("t:Material", exist)
            .Select(AssetDatabase.GUIDToAssetPath)
            .Distinct()
            .Where(p => p.EndsWith(".mat") || p.EndsWith(".asset")) // material nam trong fbx thi bi khoa
            .ToList();
    }

    static void Backup(string path)
    {
        string target = IOPath.Combine(BACKUP, path);
        if (IOFile.Exists(target)) return;
        IODirectory.CreateDirectory(IOPath.GetDirectoryName(target));
        IOFile.Copy(path, target);
    }

    static void Convert(Material mat, string path)
    {
        Saved s = new Saved(mat);

        if (path.EndsWith("/TerrainLit.mat")) ToTerrain(mat);
        else if (path.StartsWith("Assets/BillemotdonggulLavaTubePack")) ToLit(mat, LavaCave(path, s));
        else if (s.T("_ExtraTex") != null) ToTree(mat, s);
        else if (s.T("_Rim_Albedo") != null) ToLit(mat, Water(s));
        else if (s.T("Texture2D_589E2359") != null) ToLit(mat, LayeredRock(s));
        else if (s.T("Texture2D_E1B0D043") != null) ToLit(mat, Foliage(s));
        else if (path.StartsWith("Assets/Env/ALP_Assets")) ToLit(mat, Oak(mat, s));
        else if (path.StartsWith("Assets/TerrainDemoScene_HDRP")) ToLit(mat, HdrpLit(s));
        else ToLit(mat, Standard(mat, s));
    }

    // ---------- Doc tung loai shader goc ----------

    static LitInfo Standard(Material mat, Saved s)
    {
        LitInfo info = new LitInfo
        {
            baseMap = s.T("_MainTex"),
            normal = s.T("_BumpMap"),
            metallic = s.T("_MetallicGlossMap"),
            occlusion = s.T("_OcclusionMap"),
            height = s.T("_ParallaxMap"),
            color = s.C("_Color", Color.white),
            metallicValue = s.F("_Metallic", 0f),
            normalScale = s.F("_BumpScale", 1f),
            occlusionStrength = s.F("_OcclusionStrength", 1f),
            heightScale = s.F("_Parallax", 0.02f),
            cutoff = s.F("_Cutoff", 0.5f),
            smoothnessFromAlbedo = s.F("_SmoothnessTextureChannel", 0f) > 0.5f,
        };
        // Standard: co metallic map thi do bong nam o _GlossMapScale, khong co thi o _Glossiness
        bool fromMap = info.metallic != null || info.smoothnessFromAlbedo;
        info.smoothness = fromMap ? s.F("_GlossMapScale", 1f) : s.F("_Glossiness", 0.5f);

        int mode = Mathf.RoundToInt(s.F("_Mode", 0f)); // 0 duc, 1 cat alpha, 2 mo dan, 3 trong suot
        info.alphaClip = mode == 1;
        info.transparent = mode >= 2;
        info.keepSpecular = mode == 3;

        if (mat.IsKeywordEnabled("_EMISSION"))
        {
            info.emission = s.T("_EmissionMap");
            info.emissionColor = s.C("_EmissionColor", Color.black);
        }
        return info;
    }

    // Hang dung nham xuat tu Unreal: ca 133 shader giong het nhau, 3 anh theo thu tu normal, mau, bong khuat.
    // Vach da la mat don nhin tu ca 2 phia nen giu ve 2 mat nhu shader goc (Cull Off).
    static LitInfo LavaCave(string path, Saved s)
    {
        // Thu muc Mesh/Materials la ban fbx tu sinh, thieu anh mau -> muon anh cua ban cung ten trong thu muc Material
        if (s.T("Material_Texture2D_1") == null)
        {
            string main = "Assets/BillemotdonggulLavaTubePack/Material/" + IOPath.GetFileName(path);
            Material source = AssetDatabase.LoadAssetAtPath<Material>(main);
            if (source != null) s = new Saved(source);
        }
        return new LitInfo
        {
            normal = s.T("Material_Texture2D_0"),
            baseMap = s.T("Material_Texture2D_1"),
            occlusion = s.T("Material_Texture2D_2"),
            smoothness = 0.1f, // da kho, gan nhu khong bong
            doubleSided = true,
        };
    }

    static LitInfo HdrpLit(Saved s)
    {
        LitInfo info = new LitInfo
        {
            baseMap = s.T("_BaseColorMap") ?? s.T("_MainTex"),
            normal = s.T("_NormalMap"),
            occlusion = s.T("_MaskMap"),
            color = s.C("_BaseColor", Color.white),
            normalScale = s.F("_NormalScale", 1f),
            cutoff = s.F("_AlphaCutoff", 0.5f),
            alphaClip = s.F("_AlphaCutoffEnable", 0f) > 0.5f,
            transparent = s.F("_SurfaceType", 0f) > 0.5f,
            doubleSided = s.F("_DoubleSidedEnable", 0f) > 0.5f,
        };

        // MaskMap cua HDRP: R = metallic, G = AO, A = do bong. Trung kenh voi URP nen dung lai duoc.
        if (info.occlusion == null)
        {
            info.metallicValue = s.F("_Metallic", 0f);
            info.smoothness = s.F("_Smoothness", 0.5f);
        }
        else if (s.F("_MetallicRemapMax", 1f) > 0.01f)
        {
            info.metallic = info.occlusion;
            info.smoothness = s.F("_SmoothnessRemapMax", 1f);
        }
        else
        {
            info.smoothness = 0.4f * s.F("_SmoothnessRemapMax", 1f);
        }

        Color emissive = s.C("_EmissiveColor", Color.black);
        if (emissive.maxColorComponent > 0.001f)
        {
            // HDRP tinh phat sang bang nits (rat lon), dua ve khoang 0..2 cho URP
            info.emission = s.T("_EmissiveColorMap");
            info.emissionColor = emissive / Mathf.Max(1f, emissive.maxColorComponent / 2f);
        }
        return info;
    }

    // Co, bui cay, duong xi: ten texture la ma cua ShaderGraph
    static LitInfo Foliage(Saved s)
    {
        return new LitInfo
        {
            baseMap = s.T("Texture2D_E1B0D043"),
            normal = s.T("Texture2D_9DCAAA49"),
            occlusion = s.T("Texture2D_A5E0646"),
            smoothness = 0.15f,
            alphaClip = true,
            cutoff = 0.4f,
            doubleSided = true,
        };
    }

    // Da phu reu: shader goc tron 4 lop. URP/Lit chi co lop nen (xam) + 1 lop chi tiet, nen lay lop da mau chinh.
    static LitInfo LayeredRock(Saved s)
    {
        LitInfo info = new LitInfo
        {
            baseMap = s.T("Texture2D_589E2359"),
            normal = s.T("Texture2D_D8D2DDB3"),
            occlusion = s.T("Texture2D_44625532"),
            detail = s.T("Texture2D_1D25C89B"),
            detailNormal = s.T("Texture2D_EEBC1C9D"),
            color = new Color(0.75f, 0.75f, 0.75f, 1f),
            smoothness = 0.2f,
        };
        Color tile = s.C("Vector2_B47DCE89", new Color(5f, 5f, 0f, 0f));
        if (info.detail != null) info.detail.scale = new Vector2(tile.r, tile.g);
        return info;
    }

    static LitInfo Water(Saved s)
    {
        Color deep = s.C("_Deep_Water_Color", new Color(0f, 0.04f, 0.16f));
        Color shallow = s.C("_Shallow_Water_Color", new Color(0.4f, 0.57f, 0.56f));
        Color color = Color.Lerp(deep, shallow, 0.35f);
        color.a = 0.8f;

        // URP/Lit lay tiling theo _BaseMap, nen dung tiling cua normal map lam tiling chung
        Tex normal = s.T("_Normal_Map") ?? s.T("_normal");
        return new LitInfo
        {
            baseMap = new Tex { texture = null, scale = new Vector2(40f, 40f) },
            normal = normal,
            normalScale = 0.4f,
            color = color,
            smoothness = 0.95f,
            transparent = true,
            doubleSided = true,
        };
    }

    // Cay soi cua ALP: mau nam o _BaseColor, tiling nam o _MainUVs
    static LitInfo Oak(Material mat, Saved s)
    {
        LitInfo info = new LitInfo
        {
            baseMap = s.T("_MainTex"),
            normal = s.T("_BumpMap"),
            occlusion = s.T("_OcclusionMap"),
            color = s.C("_BaseColor", Color.white),
            smoothness = 0.15f,
            doubleSided = s.F("_Cull", 2f) < 0.5f,
        };
        info.color.a = 1f;
        info.alphaClip = !mat.name.StartsWith("Trunk") && !mat.name.StartsWith("Ground");
        info.cutoff = 0.4f;

        Color uv = s.C("_MainUVs", new Color(1f, 1f, 0f, 0f));
        if (info.baseMap != null)
        {
            info.baseMap.scale = new Vector2(uv.r, uv.g);
            info.baseMap.offset = new Vector2(uv.b, uv.a);
        }
        return info;
    }

    // ---------- Ghi ra shader URP ----------

    static void ToTerrain(Material mat)
    {
        mat.shader = Shader.Find(TERRAIN);
        mat.shaderKeywords = new string[0];
        mat.SetFloat("_EnableInstancedPerPixelNormal", 1f);
        mat.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
        mat.SetOverrideTag("RenderType", "");
        mat.renderQueue = -1;
    }

    // SpeedTree co san shader URP rieng, giu duoc gio thoi
    static void ToTree(Material mat, Saved s)
    {
        string[] wind = { "NONE", "FASTEST", "FAST", "BETTER", "BEST", "PALM" };
        int quality = Mathf.Clamp(Mathf.RoundToInt(s.F("_WindQuality", 0f)), 0, wind.Length - 1);
        bool billboard = mat.name.Contains("Billboard");

        mat.shader = Shader.Find(TREE);
        mat.shaderKeywords = new string[0];
        SetTex(mat, "_MainTex", s.T("_MainTex"));
        SetTex(mat, "_BumpMap", s.T("_BumpMap"));
        SetTex(mat, "_ExtraTex", s.T("_ExtraTex"));
        SetTex(mat, "_SubsurfaceTex", s.T("_SubsurfaceTex"));

        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_HueVariationKwToggle", 0f);
        mat.SetFloat("_TwoSided", billboard ? 2f : 0f);
        mat.SetFloat("_WindQuality", quality);
        mat.EnableKeyword("_WINDQUALITY_" + wind[quality]);
        mat.EnableKeyword("EFFECT_EXTRA_TEX");

        Toggle(mat, "_NormalMapKwToggle", "EFFECT_BUMP", s.T("_BumpMap") != null);
        Toggle(mat, "_SubsurfaceKwToggle", "EFFECT_SUBSURFACE", s.T("_SubsurfaceTex") != null);
        Toggle(mat, "_BillboardKwToggle", "EFFECT_BILLBOARD", billboard);

        mat.SetOverrideTag("RenderType", "");
        mat.renderQueue = -1;
    }

    static void ToLit(Material mat, LitInfo i)
    {
        mat.shader = Shader.Find(LIT);
        mat.shaderKeywords = new string[0];

        // _MainTex, _Color, _GlossMapScale, _Glossiness la ten cu, URP van giu de tu nang cap: de cho khop
        SetTex(mat, "_BaseMap", i.baseMap);
        SetTex(mat, "_MainTex", i.baseMap);
        mat.SetColor("_BaseColor", i.color);
        mat.SetColor("_Color", i.color);
        mat.SetFloat("_Smoothness", i.smoothness);
        mat.SetFloat("_GlossMapScale", i.smoothness);
        mat.SetFloat("_Glossiness", i.smoothness);
        mat.SetFloat("_GlossyReflections", 1f);
        mat.SetFloat("_EnvironmentReflections", 1f);
        mat.SetFloat("_SpecularHighlights", 1f);
        mat.SetFloat("_WorkflowMode", 1f);
        mat.SetFloat("_ReceiveShadows", 1f);
        mat.SetFloat("_Metallic", i.metallicValue);
        mat.SetFloat("_BumpScale", i.normalScale);
        mat.SetFloat("_OcclusionStrength", i.occlusionStrength);
        mat.SetFloat("_Parallax", Mathf.Clamp(i.heightScale, 0.005f, 0.08f));
        mat.SetFloat("_Cutoff", i.cutoff);
        mat.SetFloat("_Cull", i.doubleSided ? 0f : 2f);
        mat.doubleSidedGI = i.doubleSided;

        SetTex(mat, "_BumpMap", i.normal);
        SetTex(mat, "_MetallicGlossMap", i.metallic);
        SetTex(mat, "_OcclusionMap", i.occlusion);
        SetTex(mat, "_ParallaxMap", i.height);
        SetTex(mat, "_EmissionMap", i.emission);
        SetTex(mat, "_DetailAlbedoMap", i.detail);
        SetTex(mat, "_DetailNormalMap", i.detailNormal);
        SetTex(mat, "_DetailMask", null);
        SetTex(mat, "_SpecGlossMap", null);
        mat.SetFloat("_DetailAlbedoMapScale", 1f);
        mat.SetFloat("_DetailNormalMapScale", 1f);

        Keyword(mat, "_NORMALMAP", i.normal != null);
        Keyword(mat, "_METALLICSPECGLOSSMAP", i.metallic != null);
        Keyword(mat, "_OCCLUSIONMAP", i.occlusion != null);
        Keyword(mat, "_PARALLAXMAP", i.height != null);
        Keyword(mat, "_DETAIL_MULX2", i.detail != null);
        Toggle(mat, "_SmoothnessTextureChannel", "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A", i.smoothnessFromAlbedo && !i.transparent);

        bool glow = i.emissionColor.maxColorComponent > 0.001f;
        mat.SetColor("_EmissionColor", glow ? i.emissionColor : Color.black);
        Keyword(mat, "_EMISSION", glow);
        mat.globalIlluminationFlags = glow
            ? MaterialGlobalIlluminationFlags.BakedEmissive
            : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

        SetSurface(mat, i);
    }

    static void SetSurface(Material mat, LitInfo i)
    {
        bool clip = i.alphaClip && !i.transparent;
        bool keepSpecular = i.transparent && i.keepSpecular;

        BlendMode src = BlendMode.One, dst = BlendMode.Zero;
        if (i.transparent)
        {
            src = keepSpecular ? BlendMode.One : BlendMode.SrcAlpha;
            dst = BlendMode.OneMinusSrcAlpha;
        }

        mat.SetFloat("_Surface", i.transparent ? 1f : 0f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_BlendModePreserveSpecular", i.keepSpecular ? 1f : 0f);
        mat.SetFloat("_SrcBlend", (float)src);
        mat.SetFloat("_DstBlend", (float)dst);
        mat.SetFloat("_SrcBlendAlpha", 1f);
        mat.SetFloat("_DstBlendAlpha", (float)dst);
        mat.SetFloat("_ZWrite", i.transparent ? 0f : 1f);
        mat.SetFloat("_AlphaToMask", clip ? 1f : 0f);
        mat.SetFloat("_QueueOffset", 0f);
        Toggle(mat, "_AlphaClip", "_ALPHATEST_ON", clip);
        Keyword(mat, "_SURFACE_TYPE_TRANSPARENT", i.transparent);
        Keyword(mat, "_ALPHAPREMULTIPLY_ON", keepSpecular);

        mat.SetOverrideTag("RenderType", i.transparent ? "Transparent" : clip ? "TransparentCutout" : "Opaque");
        mat.renderQueue = (int)(i.transparent ? RenderQueue.Transparent : clip ? RenderQueue.AlphaTest : RenderQueue.Geometry);
    }

    static void SetTex(Material mat, string name, Tex tex)
    {
        mat.SetTexture(name, tex != null ? tex.texture : null);
        mat.SetTextureScale(name, tex != null ? tex.scale : Vector2.one);
        mat.SetTextureOffset(name, tex != null ? tex.offset : Vector2.zero);
    }

    static void Keyword(Material mat, string keyword, bool on)
    {
        if (on) mat.EnableKeyword(keyword);
        else mat.DisableKeyword(keyword);
    }

    static void Toggle(Material mat, string property, string keyword, bool on)
    {
        mat.SetFloat(property, on ? 1f : 0f);
        Keyword(mat, keyword, on);
    }

    // ---------- Kiem tra ----------

    static void Report(string[] roots)
    {
        StringBuilder text = new StringBuilder();
        int bad = 0, total = 0;
        foreach (string path in FindMaterials(roots))
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;
            total++;
            string why = WhyPink(mat);
            if (why == null) continue;
            bad++;
            text.AppendLine($"{path}  ({why})");
        }

        if (bad == 0) Debug.Log($"[EnvUrp] Kiem tra {total} material: khong con cai nao bi tim.");
        else Debug.LogWarning($"[EnvUrp] Kiem tra {total} material: con {bad} cai de bi tim:\n{text}");
    }

    static string WhyPink(Material mat)
    {
        Shader shader = mat.shader;
        if (shader == null || shader.name == "Hidden/InternalErrorShader") return "mat shader";
        if (shader.name.StartsWith("HDRP/")) return shader.name;
        if (ShaderUtil.ShaderHasError(shader)) return "shader loi: " + shader.name;
        if (!shader.isSupported) return "shader khong chay duoc: " + shader.name;

        // Pass kieu Built-in thi URP khong ve duoc
        ShaderTagId lightMode = new ShaderTagId("LightMode");
        for (int i = 0; i < shader.passCount; i++)
        {
            string tag = shader.FindPassTagValue(i, lightMode).name;
            if (tag == "ForwardBase" || tag == "PrepassBase" || tag == "Vertex") return "shader Built-in: " + shader.name;
        }
        return null;
    }
}
