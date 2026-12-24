using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using IOPath = System.IO.Path; // project da co class Path (duong di cua quai)

// Menu "Tools > Kiem > 1": dua dong tac kiem, uong mau, chet vao Animator cua player.
// Chay lai bao nhieu lan cung duoc: cai gi co roi thi giu nguyen.
public static class SwordSetupTool
{
    const string clipFolder = "Assets/_Data/Art/Animations/PlayerAnimation/Attack/Sword/";
    const string outFolder = clipFolder + "KiemDaXuLy";
    const string playerAnim = "Assets/_Data/Art/Animations/PlayerAnimation/";
    const string tempFbx = outFolder + "/_TamHumanoid.fbx";
    const string stunVfx = "Assets/GabrielAguiarProductions/FreeQuickEffectsVol1/Prefabs/vfx_Shockwave_01.prefab";
    const string speedParam = "swordSpeed";

    static readonly List<string> report = new List<string>();

    [MenuItem("Tools/Kiem/1. Them dong tac kiem, uong mau, nem luu dan, chet cho player")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Kiem", "Dang Play. Tat Play roi bam lai nhe.", "OK");
            return;
        }
        report.Clear();
        AnimatorController ctrl = FindPlayerController();
        if (ctrl == null)
        {
            EditorUtility.DisplayDialog("Kiem", "Khong thay Animator Controller cua player. Mo SampleScene roi bam lai nhe.", "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder(outFolder)) AssetDatabase.CreateFolder(clipFolder.TrimEnd('/'), "KiemDaXuLy");
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>
        {
            { "Slash1", MakeClip("Normal-slash1.fbx", "Slash1") },
            { "Slash2", MakeClip("Normal-slash2.anim", "Slash2") },
            { "Combo", MakeClip("Sword Attack combo.anim", "Combo") },
            { "UltiHalf", MakeClip("Sword-half-ultimate.anim", "UltiHalf") },
            { "UltiFull", MakeClip("Sword-ultimate.anim", "UltiFull") },
            { "SkillC", MakeFromGeneric(playerAnim + "Attack/c-combo.fbx", "SkillC", true) },
            { "Drink", MakeFromGeneric(playerAnim + "Drink/Vampire A Lusth@Drinking.fbx", "Drink", true) },
            { "Throw", MakeHumanoid(playerAnim + "Attack/Throw-grenade.fbx", "Throw") },
            { "Death", MakeFromGeneric(playerAnim + "Death/Ely By K.Atienza@Standing Death Right 01.fbx", "Death", false) },
        };

        if (!ctrl.parameters.Any(p => p.name == speedParam))
            ctrl.AddParameter(new AnimatorControllerParameter { name = speedParam, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

        AddLayer(ctrl, "SwordUpper", MakeUpperMask(), clips); // nua nguoi tren: vua chay vua chem
        AddLayer(ctrl, "SwordFull", null, clips);             // ca nguoi: dung yen chem, ulti
        BossSetupTool.FixMaterials(stunVfx); // goi VFX nay lam cho Built-in, len URP bi hong
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        string text = string.Join("\n", report.ToArray());
        Debug.Log("[SwordSetup] " + text);
        bool isOk = !report.Any(r => r.StartsWith("THIEU") || r.StartsWith("LOI"));
        EditorUtility.DisplayDialog("Kiem", (isOk ? "Xong! Bam Play roi mua kiem trong shop." : "Co cho bi thieu, chup bang nay gui minh nhe.") + "\n\n" + text, "OK");
    }

    static AnimatorController FindPlayerController()
    {
        PlayerCtrl player = Object.FindObjectOfType<PlayerCtrl>(true);
        if (player == null) return null;
        Animator animator = player.GetComponent<Animator>();
        return animator == null ? null : animator.runtimeAnimatorController as AnimatorController;
    }

    // Khong sua clip goc, lam 1 ban sao sach:
    // - bo Animation Event "PlayParticle" (player khong co ham do, de lai la bao loi do)
    // - bo curve cua object "Slash Container" (player khong co object do)
    // - khong cho clip tu keo nhan vat troi ra khoi collider
    static AnimationClip MakeClip(string sourceName, string clipName)
    {
        string path = outFolder + "/Sword_" + clipName + ".anim";
        AnimationClip old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (old != null) return old;

        return MakeCleanClip(clipFolder + sourceName, path, false);
    }

    // File da la Humanoid san, chi can sao ra 1 clip sach dung yen 1 cho
    static AnimationClip MakeHumanoid(string fbxPath, string clipName)
    {
        string path = outFolder + "/Sword_" + clipName + ".anim";
        AnimationClip old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        return old != null ? old : MakeCleanClip(fbxPath, path, true);
    }

    // Cac file nay dang de rig Generic, nhan vat thi Humanoid.
    // Lam tren 1 ban sao doi sang Humanoid roi xoa ban sao, file goc khong bi dong vao
    // inPlace = true: dung yen 1 cho. false: giu nguyen nguoi nga lech sang ben nhu clip goc
    static AnimationClip MakeFromGeneric(string fbxPath, string clipName, bool inPlace)
    {
        string path = outFolder + "/Sword_" + clipName + ".anim";
        AnimationClip old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (old != null) return old;
        AssetDatabase.DeleteAsset(tempFbx); // lan truoc bi ngat giua chung thi con sot
        if (!AssetDatabase.CopyAsset(fbxPath, tempFbx))
        {
            report.Add("THIEU file " + fbxPath);
            return null;
        }
        try
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(tempFbx);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            AnimationClip clip = MakeCleanClip(tempFbx, path, inPlace);
            if (clip == null || inPlace) return clip;
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }
        finally
        {
            AssetDatabase.DeleteAsset(tempFbx);
        }
    }

    // inPlace: bo phan chay toi truoc trong clip, de SwordSkills tu di chuyen player
    static AnimationClip MakeCleanClip(string sourcePath, string path, bool inPlace)
    {
        string sourceName = IOPath.GetFileName(sourcePath);
        AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (source == null)
        {
            report.Add("THIEU clip trong " + sourcePath);
            return null;
        }
        if (!source.humanMotion)
        {
            report.Add("LOI: " + sourceName + " khong phai Humanoid (chon file > Rig > Humanoid > Apply)");
            return null;
        }

        AnimationClip copy = Object.Instantiate(source);
        copy.name = IOPath.GetFileNameWithoutExtension(path);
        AnimationUtility.SetAnimationEvents(copy, new AnimationEvent[0]);
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(copy))
        {
            if (binding.path != "") AnimationUtility.SetEditorCurve(copy, binding, null);
            else if (inPlace && (binding.propertyName == "RootT.x" || binding.propertyName == "RootT.z"))
            {
                float first = AnimationUtility.GetEditorCurve(copy, binding).Evaluate(0f);
                AnimationUtility.SetEditorCurve(copy, binding, AnimationCurve.Linear(0f, first, source.length, first));
            }
        }
        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(copy))
            if (binding.path != "") AnimationUtility.SetObjectReferenceCurve(copy, binding, null);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = false;
        settings.loopBlendOrientation = true;
        settings.keepOriginalOrientation = true;
        settings.loopBlendPositionY = true;
        settings.keepOriginalPositionY = true;
        settings.loopBlendPositionXZ = false;
        settings.keepOriginalPositionXZ = false;
        AnimationUtility.SetAnimationClipSettings(copy, settings);
        AssetDatabase.CreateAsset(copy, path);
        report.Add("Tao clip " + copy.name + " (" + copy.length.ToString("0.00") + "s)");
        return copy;
    }

    static AvatarMask MakeUpperMask()
    {
        string path = outFolder + "/NuaNguoiTren.mask";
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        if (mask != null) return mask;
        mask = new AvatarMask();
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
        {
            AvatarMaskBodyPart part = (AvatarMaskBodyPart)i;
            bool isUpper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
            mask.SetHumanoidBodyPartActive(part, isUpper);
        }
        AssetDatabase.CreateAsset(mask, path);
        return mask;
    }

    static void AddLayer(AnimatorController ctrl, string layerName, AvatarMask mask, Dictionary<string, AnimationClip> clips)
    {
        AnimatorStateMachine sm;
        AnimatorControllerLayer old = ctrl.layers.FirstOrDefault(l => l.name == layerName);
        if (old != null) sm = old.stateMachine;
        else
        {
            sm = new AnimatorStateMachine { name = layerName, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(sm, ctrl); // khong co dong nay thi tat Unity la mat layer
            ctrl.AddLayer(new AnimatorControllerLayer
            {
                name = layerName,
                stateMachine = sm,
                avatarMask = mask,
                defaultWeight = 0f, // binh thuong khong dung toi, AttackSword tang len 1 luc chem
                blendingMode = AnimatorLayerBlendingMode.Override,
            });
            report.Add("Them layer " + layerName);
        }

        if (!sm.states.Any(s => s.state.name == "Empty")) sm.defaultState = sm.AddState("Empty", new Vector3(300, 0, 0));
        int row = 1;
        foreach (KeyValuePair<string, AnimationClip> pair in clips)
        {
            if (pair.Value == null) continue; // thieu clip thi dung tao state rong, nhan vat se dung hinh chu T
            AnimatorState state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == pair.Key);
            if (state == null) state = sm.AddState(pair.Key, new Vector3(300, 70 * row, 0));
            if (state.motion == null) state.motion = pair.Value;
            state.speedParameter = speedParam;
            state.speedParameterActive = true;
            row++;
        }
    }
}
