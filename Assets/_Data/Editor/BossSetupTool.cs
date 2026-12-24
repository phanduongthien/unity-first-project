using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using IOPath = System.IO.Path; // project da co class Path (duong di cua quai) nen phai dat ten khac

// Menu "Tools > Boss > ..." : lam thay nhung viec keo tha lap di lap lai khi dung boss.
// File nam trong thu muc ten "Editor" nen chi chay trong Unity Editor, khong lot vao ban build.
// Chay lai nhieu lan khong sao: cai gi da co roi thi giu nguyen, khong ghi de chinh sua tay.
public static class BossSetupTool
{
    const string enemyAnim = "Assets/_Data/Art/Animations/Enemy/";
    const string bossAnim = "Assets/_Data/Art/Animations/Boss";
    const string tempFolder = bossAnim + "/_Tam";
    const string demonAnim = "Assets/DemonBoss4/Animations/DemonLady@";
    const string enemyController = enemyAnim + "stuff/EnemyAnimatorCtrl.controller";

    static readonly List<string> report = new List<string>();

    [MenuItem("Tools/Boss/1. Dung 3 boss + thanh mau (scene dang mo)")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Dung boss", "Dang Play. Tat Play roi bam lai nhe.", "OK");
            return;
        }
        report.Clear();
        GameObject manager = GameObject.Find("BossManager");
        if (manager == null)
        {
            EditorUtility.DisplayDialog("Dung boss", "Khong thay object BossManager trong scene.", "OK");
            return;
        }

        EnsureFolder(bossAnim);
        try
        {
            AnimatorController humanoid = BuildHumanoidController();
            AnimatorController demon = BuildDemonController();

            List<BossCtrl> bosses = new List<BossCtrl>();
            bosses.Add(BuildBoss(manager.transform, "vampire", humanoid, new BossStats {
                name = "Vampire", hp = 15f, damage = 3f, speed = 3.2f, attackRange = 2.8f, attackDelay = 1.8f, hitTime = 0.5f, roarTime = 3f,
                jumpCooldown = 7f, jumpRadius = 3.5f, windup = 0.5f, air = 1.1f, recover = 1.2f, extraHeight = 0f }));
            bosses.Add(BuildBoss(manager.transform, "giant", humanoid, new BossStats {
                name = "Giant", hp = 25f, damage = 3.5f, speed = 2.8f, attackRange = 3f, attackDelay = 2f, hitTime = 0.5f, roarTime = 3f,
                jumpCooldown = 8f, jumpRadius = 4f, windup = 0.5f, air = 1.1f, recover = 1.2f, extraHeight = 0f }));
            bosses.Add(BuildBoss(manager.transform, "demo", demon, new BossStats {
                name = "Demon Queen", hp = 40f, damage = 4f, speed = 3.5f, attackRange = 3.5f, attackDelay = 2.4f, hitTime = 0.6f, roarTime = 2.4f,
                jumpCooldown = 6f, jumpRadius = 4.5f, windup = 0.9f, air = 0.56f, recover = 1.2f, extraHeight = 2.5f }));

            BossManager bossManager = manager.GetComponent<BossManager>();
            if (bossManager == null) bossManager = Undo.AddComponent<BossManager>(manager);
            SerializedObject so = new SerializedObject(bossManager);
            SerializedProperty list = so.FindProperty("bosses");
            bosses.RemoveAll(b => b == null);
            list.arraySize = bosses.Count;
            for (int i = 0; i < bosses.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = bosses[i];
            so.ApplyModifiedProperties();
            report.Add("BossManager: " + bosses.Count + "/3 boss, thu tu " + string.Join(" -> ", bosses.Select(b => b.BossName).ToArray()));

            BuildBossHpBar();
        }
        finally
        {
            AssetDatabase.DeleteAsset(tempFolder);
            AssetDatabase.SaveAssets();
        }

        EditorSceneManager.MarkSceneDirty(manager.scene);
        ShowReport("Dung boss xong. Nho Ctrl+S de luu scene.");
    }

    [MenuItem("Tools/Boss/2. Them animation danh + nhay cho quai thuong")]
    public static void SetupNormalEnemies()
    {
        report.Clear();
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(enemyController);
        if (ctrl == null)
        {
            EditorUtility.DisplayDialog("Quai thuong", "Khong thay " + enemyController, "OK");
            return;
        }

        // Quai thuong la rig Generic nen lay clip goc, khong doi sang Humanoid
        AnimationClip punch = ExtractClip(enemyAnim + "Attack/Punch.fbx", enemyAnim + "Attack/Enemy_Punch.anim", false, false, false);
        AnimationClip jump = ExtractClip(enemyAnim + "Attack/Jump Attack.fbx", enemyAnim + "Attack/Enemy_JumpAttack.anim", false, false, true);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = FindState(sm, "Idle");
        AnimatorState dying = FindState(sm, "Dying");
        if (idle == null || dying == null)
        {
            EditorUtility.DisplayDialog("Quai thuong", "Controller khong co state Idle hoac Dying, dung lai.", "OK");
            return;
        }
        AddActionState(ctrl, sm, "Attack", punch, "isAttack", idle, dying, 1f, 0.9f);
        AddActionState(ctrl, sm, "JumpAttack", jump, "isJump", idle, dying, 1f, 0.76f);
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        ShowReport("Xong. Tu level 2 quai thuong se thinh thoang nhay dap.");
    }

    const string skillAnim = bossAnim + "/BossAttackSkill/";
    const string skillVfx = "Assets/_Data/Art/SFX/BossSkills/";
    const string skillSound = "Assets/_Data/Audio/SFX/Boss/";

    // Vampire: set. Giant: cau lua. Demon Queen: ca hai (dung clip attack2, attack4 cua chinh no).
    // Chay lai: boss da co skill thi chi dien lai o nao dang trong, so da chinh tay van giu.
    [MenuItem("Tools/Boss/3. Them skill set + cau lua + am thanh cho boss")]
    public static void SetupSkills()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Skill boss", "Dang Play. Tat Play roi bam lai nhe.", "OK");
            return;
        }
        report.Clear();
        BossManager manager = Object.FindObjectOfType<BossManager>();
        AnimatorController humanoid = AssetDatabase.LoadAssetAtPath<AnimatorController>(bossAnim + "/BossHumanoid.controller");
        AnimatorController demon = AssetDatabase.LoadAssetAtPath<AnimatorController>(bossAnim + "/BossDemon.controller");
        if (manager == null || humanoid == null || demon == null)
        {
            EditorUtility.DisplayDialog("Skill boss", "Chua co boss. Mo SampleScene va chay menu 1 truoc nhe.", "OK");
            return;
        }

        try
        {
            AddSkillStates(humanoid,
                ExtractClip(skillAnim + "Boss-far-range-lighting-attack.fbx", bossAnim + "/Boss_Lightning.anim", true, false, false), 1f,
                ExtractClip(skillAnim + "boss-consecutive-throw-fireball-attack.fbx", bossAnim + "/Boss_Fireball.anim", true, false, false), 1f);
            // attack4 gio tay cao roi dap xuong: chay cham 0.5 cho hop voi goi set
            AddSkillStates(demon,
                ExtractClip(demonAnim + "attack4.fbx", bossAnim + "/Demon_Lightning.anim", false, false, false), 0.5f,
                ExtractClip(demonAnim + "attack2.fbx", bossAnim + "/Demon_Fireball.anim", false, false, false), 1f);

            foreach (BossCtrl boss in manager.GetComponentsInChildren<BossCtrl>(true))
            {
                string bossName = boss.name.ToLower();
                if (bossName.Contains("vampire")) SetupLightning(boss, 4, 2.3f, 12f);
                else if (bossName.Contains("giant")) SetupFireball(boss, new[] { 0.6f, 1.3f, 2.2f }, 1, 3.6f, 12f);
                else if (bossName.Contains("demo"))
                {
                    SetupLightning(boss, 6, 3.4f, 14f);
                    SetupFireball(boss, new[] { 0.8f, 1.45f }, 3, 2.1f, 11f);
                }
                else report.Add(boss.name + ": khong biet cho skill nao, bo qua");
            }
            foreach (string prefab in new[] { lightningVfx, fireballVfx, explosionVfx, burnVfx }) FixMaterials(prefab);
        }
        finally
        {
            AssetDatabase.DeleteAsset(tempFolder);
            AssetDatabase.SaveAssets();
        }
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        ShowReport("Them skill xong. Nho Ctrl+S de luu scene.");
    }

    // ================= Skill =================

    const string lightningVfx = skillVfx + "vfx_Lightning_02.prefab";
    const string fireballVfx = skillVfx + "Magic fire pro red-combo-attack.prefab";
    const string explosionVfx = "Assets/GabrielAguiarProductions/FreeQuickEffectsVol1/Prefabs/vfx_Explosion_01.prefab";
    const string burnVfx = skillVfx + "vfx_Flames_01.prefab";

    static void AddSkillStates(AnimatorController ctrl, AnimationClip lightning, float lightningSpeed, AnimationClip fireball, float fireballSpeed)
    {
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = FindState(sm, "Idle");
        AnimatorState dying = FindState(sm, "Dying");
        if (idle == null || dying == null)
        {
            report.Add("LOI: " + ctrl.name + " khong co state Idle hoac Dying");
            return;
        }
        AddActionState(ctrl, sm, "Lightning", lightning, "isLightning", idle, dying, lightningSpeed, 0.95f);
        AddActionState(ctrl, sm, "Fireball", fireball, "isFireball", idle, dying, fireballSpeed, 0.95f);
        EditorUtility.SetDirty(ctrl);
    }

    static void SetupLightning(BossCtrl boss, int strikeCount, float castTime, float cooldown)
    {
        BossSkillLightning skill = GetOrAdd<BossSkillLightning>(boss, out bool isNew);
        if (isNew)
        {
            Set(skill, "strikeCount", strikeCount);
            Set(skill, "castTime", castTime);
            Set(skill, "cooldown", cooldown);
            Set(skill, "castClipStart", 0.3f);
        }
        SetAsset<GameObject>(skill, "strikeEffect", lightningVfx);
        SetAsset<AudioClip>(skill, "castClip", skillSound + "Chidori-lighting.mp3");
    }

    static void SetupFireball(BossCtrl boss, float[] throwTimes, int ballsPerThrow, float castTime, float cooldown)
    {
        BossSkillFireball skill = GetOrAdd<BossSkillFireball>(boss, out bool isNew);
        if (isNew)
        {
            SerializedObject so = new SerializedObject(skill);
            SerializedProperty times = so.FindProperty("throwTimes");
            times.arraySize = throwTimes.Length;
            for (int i = 0; i < throwTimes.Length; i++) times.GetArrayElementAtIndex(i).floatValue = throwTimes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(skill, "ballsPerThrow", ballsPerThrow);
            Set(skill, "castTime", castTime);
            Set(skill, "cooldown", cooldown);
            Set(skill, "castClipStart", 0.1f);
        }
        SetAsset<GameObject>(skill, "ballEffect", fireballVfx);
        SetAsset<GameObject>(skill, "explosionEffect", explosionVfx);
        SetAsset<GameObject>(skill, "burnEffect", burnVfx);
        SetAsset<AudioClip>(skill, "castClip", skillSound + "Fire-Sound-Effect-.mp3");
        SetAsset<AudioClip>(skill, "hitClip", skillSound + "meteors-detonate.mp3");
    }

    static T GetOrAdd<T>(BossCtrl boss, out bool isNew) where T : BossSkill
    {
        T skill = boss.GetComponent<T>();
        isNew = skill == null;
        if (isNew) skill = Undo.AddComponent<T>(boss.gameObject);
        report.Add(boss.name + ": " + (isNew ? "them " : "da co ") + typeof(T).Name);
        return skill;
    }

    // Chi dien khi o do dang trong, khong ghi de cai da keo tay
    static void SetAsset<T>(Component target, string field, string path) where T : Object
    {
        SerializedProperty p = new SerializedObject(target).FindProperty(field);
        if (p != null && p.objectReferenceValue != null) return;
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) report.Add("THIEU file " + path);
        else Set(target, field, asset);
    }

    // Material cua goi hieu ung lam cho Built-in -> vao URP bi tim. Doi sang shader URP tuong ung.
    public static void FixMaterials(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        foreach (ParticleSystemRenderer r in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            foreach (Material mat in r.sharedMaterials)
            {
                if (mat == null) continue;
                string shaderPath = AssetDatabase.GetAssetPath(mat.shader);
                if (mat.shader.name.StartsWith("Particles/Standard")) ToUrpParticle(mat);
                else if (shaderPath.EndsWith("/FireSphere.shader")) // goi Hovl co san ban .shadergraph cho URP
                {
                    Shader urp = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath + "graph");
                    if (urp == null) continue;
                    mat.shader = urp;
                    EditorUtility.SetDirty(mat);
                    report.Add("Material " + mat.name + ": doi sang shader URP");
                }
            }
        }
    }

    static void ToUrpParticle(Material mat)
    {
        Shader urp = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urp == null)
        {
            report.Add("CHU Y: khong thay shader URP Particles/Unlit, material " + mat.name + " giu nguyen");
            return;
        }
        Texture texture = mat.GetTexture("_MainTex");
        Color color = mat.GetColor("_Color");
        mat.shader = urp;
        mat.SetTexture("_BaseMap", texture);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Surface", 1f); // Transparent
        mat.SetFloat("_Blend", 0f);   // Alpha
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.DisableKeyword("_ALPHABLEND_ON");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        report.Add("Material " + mat.name + ": doi sang URP Particles/Unlit");
    }

    // ================= Boss =================

    struct BossStats
    {
        public string name;
        public float hp, damage, speed, attackRange, attackDelay, hitTime, roarTime;
        public float jumpCooldown, jumpRadius, windup, air, recover, extraHeight;
    }

    static BossCtrl BuildBoss(Transform manager, string keyword, AnimatorController controller, BossStats stats)
    {
        // Da dung roi thi giu nguyen
        foreach (BossCtrl old in manager.GetComponentsInChildren<BossCtrl>(true))
        {
            if (!old.name.ToLower().Contains(keyword)) continue;
            report.Add(old.name + ": da co san, giu nguyen");
            return old;
        }

        Transform model = null;
        foreach (Transform child in manager)
        {
            if (child.name.ToLower().Contains(keyword) && child.GetComponentInChildren<Animator>(true) != null) model = child;
        }
        if (model == null)
        {
            report.Add("THIEU: khong thay model co ten chua '" + keyword + "' trong BossManager");
            return null;
        }

        // Goc scale 1, chi model duoc phong to: collider va NavMeshAgent moi dung so do
        GameObject root = new GameObject("Boss_" + model.name);
        Undo.RegisterCreatedObjectUndo(root, "Dung boss");
        Undo.SetTransformParent(root.transform, manager, "Dung boss");
        root.transform.position = model.position;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        Undo.SetTransformParent(model, root.transform, "Dung boss");
        Undo.RecordObject(model, "Dung boss");
        Undo.RecordObject(model.gameObject, "Dung boss");
        model.name = "Model";
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.identity;

        Animator animator = model.GetComponentInChildren<Animator>(true);
        Undo.RecordObject(animator, "Dung boss");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        float height = GetHeight(model);

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();

        GameObject receiverObj = CreateChild(root.transform, "DameReceiver");
        CapsuleCollider body = receiverObj.AddComponent<CapsuleCollider>();
        BossDameReceiver receiver = receiverObj.AddComponent<BossDameReceiver>();

        GameObject targetObj = CreateChild(root.transform, "TowerTagetable");
        CapsuleCollider targetCollider = targetObj.AddComponent<CapsuleCollider>();
        targetObj.AddComponent<TowerTagettable>();

        GameObject movingObj = CreateChild(root.transform, "EnemyMoving");
        EnemyMoving moving = movingObj.AddComponent<EnemyMoving>();
        EnemyDespawn despawn = CreateChild(root.transform, "Despawn").AddComponent<EnemyDespawn>();

        EnemyAttack attack = root.AddComponent<EnemyAttack>();
        EnemyAttackJump jump = root.AddComponent<EnemyAttackJump>();
        BossStun stun = root.AddComponent<BossStun>();
        BossCtrl boss = root.AddComponent<BossCtrl>(); // sau cung: luc nay moi thu no can tim deu da co

        // So do dat SAU khi them script, vi LoadComponents cua quai thuong tu dat so cho quai nho
        body.isTrigger = false;
        body.height = height;
        body.radius = height * 0.2f;
        body.center = new Vector3(0f, height * 0.5f, 0f);
        targetObj.transform.localPosition = new Vector3(0f, height * 0.55f, 0f);
        targetCollider.isTrigger = true;
        targetCollider.radius = 0.7f;
        targetCollider.height = 2f;

        agent.speed = stats.speed;
        agent.acceleration = 12f;
        agent.angularSpeed = 240f;
        agent.radius = 0.8f;
        agent.height = height;
        agent.avoidancePriority = 10; // so nho = quai nho phai ne boss

        Set(boss, "bossName", stats.name);
        Set(boss, "hpMultiplier", stats.hp);
        Set(boss, "damageMultiplier", stats.damage);
        Set(boss, "moveSpeed", stats.speed);
        Set(boss, "roarTime", stats.roarTime);
        Set(boss, "animator", animator);
        Set(receiver, "enemyCtrl", boss);
        Set(moving, "enemyCtrl", boss);
        Set(moving, "detectRange", 14f);
        Set(despawn, "parent", boss);
        Set(attack, "enemyCtrl", boss);
        Set(attack, "attackRange", stats.attackRange);
        Set(attack, "attackDelay", stats.attackDelay);
        Set(attack, "hitTime", stats.hitTime);
        Set(stun, "enemyCtrl", boss);
        Set(jump, "enemyCtrl", boss);
        Set(jump, "minLevel", 1);
        Set(jump, "jumpChance", 1f);
        Set(jump, "cooldown", stats.jumpCooldown);
        Set(jump, "minRange", 4f);
        Set(jump, "maxRange", 11f);
        Set(jump, "canJumpHouse", true);
        Set(jump, "radius", stats.jumpRadius);
        Set(jump, "windupTime", stats.windup);
        Set(jump, "airTime", stats.air);
        Set(jump, "recoverTime", stats.recover);
        Set(jump, "extraHeight", stats.extraHeight);
        Set(jump, "landEffect", "Hit3");

        report.Add(root.name + ": xong, cao khoang " + height.ToString("0.0") + "m");
        return boss;
    }

    static GameObject CreateChild(Transform parent, string childName)
    {
        GameObject obj = new GameObject(childName);
        obj.transform.SetParent(parent, false);
        return obj;
    }

    static float GetHeight(Transform model)
    {
        float top = 0f;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            top = Mathf.Max(top, r.bounds.max.y - model.position.y);
        if (top < 1.5f || top > 8f)
        {
            report.Add("CHU Y: do chieu cao model ra " + top.ToString("0.0") + "m, tam dung 3.5m. Xem lai CapsuleCollider trong DameReceiver");
            top = 3.5f;
        }
        return top;
    }

    // Ghi vao bien [SerializeField] protected
    static void Set(Component target, string field, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            report.Add("CHU Y: " + target.GetType().Name + " khong co bien " + field);
            return;
        }
        if (value is float) p.floatValue = (float)value;
        else if (value is int) p.intValue = (int)value;
        else if (value is bool) p.boolValue = (bool)value;
        else if (value is string) p.stringValue = (string)value;
        else p.objectReferenceValue = (Object)value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ================= Animator =================

    static AnimatorController BuildHumanoidController()
    {
        string path = bossAnim + "/BossHumanoid.controller";
        AnimatorController old = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (old != null) return old;

        AnimationClip idle = ExtractClip(enemyAnim + "Warzombie F Pedroso@Idle.fbx", bossAnim + "/Boss_Idle.anim", true, true, false);
        AnimationClip move = ExtractClip(enemyAnim + "Attack/Boss Moving.fbx", bossAnim + "/Boss_Moving.anim", true, true, false);
        AnimationClip attack = ExtractClip(enemyAnim + "Attack/Punch.fbx", bossAnim + "/Boss_Punch.anim", true, false, false);
        AnimationClip jump = ExtractClip(enemyAnim + "Attack/Jump Attack.fbx", bossAnim + "/Boss_JumpAttack.anim", true, false, false);
        AnimationClip roar = ExtractClip(enemyAnim + "Attack/enemy Roaring.fbx", bossAnim + "/Boss_Roar.anim", true, false, false);
        AnimationClip die = ExtractClip(enemyAnim + "Warzombie F Pedroso@Sword And Shield Death.fbx", bossAnim + "/Boss_Dying.anim", true, false, false);
        return BuildController(path, idle, move, attack, 1f, jump, 1f, 0.76f, roar, 1.8f, die);
    }

    static AnimatorController BuildDemonController()
    {
        string path = bossAnim + "/BossDemon.controller";
        AnimatorController old = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (old != null) return old;

        AnimationClip idle = ExtractClip(demonAnim + "Idle1.fbx", bossAnim + "/Demon_Idle.anim", false, true, false);
        AnimationClip move = ExtractClip(demonAnim + "walk1.fbx", bossAnim + "/Demon_Walk.anim", false, true, false);
        AnimationClip attack = ExtractClip(demonAnim + "attack1.fbx", bossAnim + "/Demon_Attack.anim", false, false, false);
        AnimationClip jump = ExtractClip(demonAnim + "attack3.fbx", bossAnim + "/Demon_JumpAttack.anim", false, false, false);
        AnimationClip roar = ExtractClip(demonAnim + "Rage.fbx", bossAnim + "/Demon_Rage.anim", false, false, false);
        AnimationClip die = ExtractClip(demonAnim + "Death1.fbx", bossAnim + "/Demon_Dying.anim", false, false, false);
        // attack3 chem xuong o giay 0.73, chay cham 0.5 -> 1.46s = gong 0.9 + bay 0.56
        return BuildController(path, idle, move, attack, 1f, jump, 0.5f, 0.95f, roar, 1f, die);
    }

    static AnimatorController BuildController(string path, AnimationClip idleClip, AnimationClip moveClip,
        AnimationClip attackClip, float attackSpeed, AnimationClip jumpClip, float jumpSpeed, float jumpExit,
        AnimationClip roarClip, float roarSpeed, AnimationClip dieClip)
    {
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("isDead", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle", new Vector3(300, 100, 0));
        AnimatorState move = sm.AddState("Moving", new Vector3(300, 200, 0));
        AnimatorState die = sm.AddState("Dying", new Vector3(600, 0, 0));
        idle.motion = idleClip;
        move.motion = moveClip;
        die.motion = dieClip;
        sm.defaultState = idle;

        AnimatorStateTransition go = idle.AddTransition(move);
        go.hasExitTime = false;
        go.duration = 0.2f;
        go.AddCondition(AnimatorConditionMode.If, 0f, "isMoving");
        AnimatorStateTransition stop = move.AddTransition(idle);
        stop.hasExitTime = false;
        stop.duration = 0.2f;
        stop.AddCondition(AnimatorConditionMode.IfNot, 0f, "isMoving");
        foreach (AnimatorState state in new[] { idle, move }) AddDyingTransition(state, die);

        AddActionState(ctrl, sm, "Attack", attackClip, "isAttack", idle, die, attackSpeed, 0.9f);
        AddActionState(ctrl, sm, "JumpAttack", jumpClip, "isJump", idle, die, jumpSpeed, jumpExit);
        AddActionState(ctrl, sm, "Roar", roarClip, "isRoar", idle, die, roarSpeed, 0.95f);
        EditorUtility.SetDirty(ctrl);
        report.Add("Tao " + IOPath.GetFileName(path));
        return ctrl;
    }

    // Mot dong tac: AnyState --trigger--> state --chay het clip--> Idle, chet giua chung thi sang Dying
    static void AddActionState(AnimatorController ctrl, AnimatorStateMachine sm, string stateName, AnimationClip clip,
        string trigger, AnimatorState idle, AnimatorState dying, float speed, float exitTime)
    {
        if (clip == null)
        {
            report.Add("THIEU clip cho " + stateName + " trong " + ctrl.name + ", bo qua don nay");
            return;
        }
        if (FindState(sm, stateName) != null)
        {
            report.Add(ctrl.name + ": da co state " + stateName + ", giu nguyen");
            return;
        }
        if (!ctrl.parameters.Any(p => p.name == trigger)) ctrl.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

        AnimatorState state = sm.AddState(stateName);
        state.motion = clip;
        state.speed = speed;

        AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
        enter.hasExitTime = false;
        enter.duration = 0.1f;
        enter.canTransitionToSelf = false;
        enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        enter.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");

        AddDyingTransition(state, dying);

        AnimatorStateTransition exit = state.AddTransition(idle);
        exit.hasExitTime = true;
        exit.exitTime = exitTime;
        exit.duration = 0.2f;
        report.Add(ctrl.name + ": them state " + stateName);
    }

    static void AddDyingTransition(AnimatorState from, AnimatorState dying)
    {
        AnimatorStateTransition t = from.AddTransition(dying);
        t.hasExitTime = false;
        t.duration = 0.15f;
        t.AddCondition(AnimatorConditionMode.If, 0f, "isDead");
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string stateName)
    {
        foreach (ChildAnimatorState child in sm.states) if (child.state.name == stateName) return child.state;
        return null;
    }

    // ================= Clip =================

    // Lay clip trong file FBX ra thanh file .anim rieng.
    // humanoid = true: lam tren mot BAN SAO doi sang Humanoid, file goc van la Generic cho quai thuong dung.
    static AnimationClip ExtractClip(string fbxPath, string animPath, bool humanoid, bool loop, bool inPlace)
    {
        AnimationClip old = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
        if (old != null) return old;

        string source = fbxPath;
        if (humanoid)
        {
            EnsureFolder(tempFolder);
            source = tempFolder + "/" + IOPath.GetFileName(fbxPath);
            if (!AssetDatabase.CopyAsset(fbxPath, source))
            {
                report.Add("THIEU file " + fbxPath);
                return null;
            }
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(source);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }

        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null)
        {
            report.Add("THIEU: khong co clip trong " + fbxPath);
            return null;
        }
        if (humanoid && !clip.humanMotion)
        {
            report.Add("LOI: " + fbxPath + " khong doi sang Humanoid duoc");
            return null;
        }

        AnimationClip copy = Object.Instantiate(clip);
        copy.name = IOPath.GetFileNameWithoutExtension(animPath);
        if (inPlace) RemoveHipsMotion(copy);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
        settings.loopTime = loop;
        if (humanoid)
        {
            // Bake xoay va do cao vao dang nguoi; con di chuyen ngang thi bo, vi NavMeshAgent lo phan do
            settings.loopBlendOrientation = true;
            settings.keepOriginalOrientation = true;
            settings.loopBlendPositionY = true;
            settings.heightFromFeet = true;
            settings.loopBlendPositionXZ = false;
        }
        AnimationUtility.SetAnimationClipSettings(copy, settings);
        AssetDatabase.CreateAsset(copy, animPath);
        report.Add("Tao clip " + copy.name);
        return copy;
    }

    // Clip Generic: hong tu truot toi truoc 1.6m -> giu nguyen x, z de model khong chay ra khoi collider
    static void RemoveHipsMotion(AnimationClip clip)
    {
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
        {
            if (!binding.path.EndsWith("mixamorig:Hips")) continue;
            if (binding.propertyName != "m_LocalPosition.x" && binding.propertyName != "m_LocalPosition.z") continue;
            float first = AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0f);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Linear(0f, first, clip.length, first));
        }
    }

    // ================= Thanh mau =================

    static void BuildBossHpBar()
    {
        if (Object.FindObjectOfType<UIBossHp>() != null)
        {
            report.Add("UIBossHp: da co san, giu nguyen");
            return;
        }
        // Chi lay Canvas man hinh, bo qua canvas mau nho tren dau quai (World Space)
        Canvas screen = Object.FindObjectsOfType<Canvas>().FirstOrDefault(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace);
        GameObject canvas = screen != null ? screen.gameObject : null;
        if (canvas == null)
        {
            report.Add("THIEU: khong thay Canvas");
            return;
        }

        GameObject root = new GameObject("UIBossHp", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(root, "Dung boss");
        root.layer = canvas.layer;
        root.transform.SetParent(canvas.transform, false);
        // Nam duoi shop va bang thua (ve truoc thi bi che, dung y)
        Transform shop = canvas.transform.Find("UIShop");
        if (shop != null) root.transform.SetSiblingIndex(shop.GetSiblingIndex());
        SetRect(root, new Vector2(0f, 350f), new Vector2(900f, 60f)); // ngay duoi thanh mau nha

        GameObject showHide = new GameObject("ShowHide", typeof(RectTransform));
        showHide.layer = canvas.layer;
        showHide.transform.SetParent(root.transform, false);
        SetRect(showHide, Vector2.zero, new Vector2(900f, 60f));

        GameObject sliderObj = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sliderObj.transform.SetParent(showHide.transform, false);
        SetRect(sliderObj, new Vector2(0f, -14f), new Vector2(900f, 26f));
        Slider slider = sliderObj.GetComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        Transform handle = sliderObj.transform.Find("Handle Slide Area");
        slider.handleRect = null;
        if (handle != null) Object.DestroyImmediate(handle.gameObject);
        Stretch(sliderObj.transform.Find("Background"));
        Stretch(sliderObj.transform.Find("Fill Area"));
        slider.fillRect.sizeDelta = Vector2.zero;
        sliderObj.transform.Find("Background").GetComponent<Image>().color = new Color(0.1f, 0.02f, 0.02f, 0.85f);
        slider.fillRect.GetComponent<Image>().color = new Color(0.8f, 0.08f, 0.08f, 1f);
        slider.value = 1f;

        GameObject textObj = new GameObject("TextBossName", typeof(RectTransform));
        textObj.transform.SetParent(showHide.transform, false);
        SetRect(textObj, new Vector2(0f, 18f), new Vector2(900f, 34f));
        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.text = "BOSS";
        text.fontSize = 28f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = canvas.layer;
        root.AddComponent<UIBossHp>();
        report.Add("UIBossHp: da tao thanh mau trong Canvas");
    }

    static void SetRect(GameObject obj, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(Transform t)
    {
        RectTransform rect = (RectTransform)t;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    // ================= Linh tinh =================

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = IOPath.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, IOPath.GetFileName(path));
    }

    static void ShowReport(string title)
    {
        string text = string.Join("\n", report.ToArray());
        Debug.Log("[BossSetup] " + title + "\n" + text);
        EditorUtility.DisplayDialog("Boss", title + "\n\n" + text, "OK");
    }
}
