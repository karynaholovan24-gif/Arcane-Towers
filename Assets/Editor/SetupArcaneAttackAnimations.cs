using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SetupArcaneAttackAnimations
{
    const string PrefabsFolder = "Assets/Prefabs";

    [MenuItem("Tools/Arcane Towers/Setup Attack Animations")]
    public static void Setup()
    {
        int configured = 0;
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsFolder });

        foreach (string guid in prefabGuids)
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                continue;

            Animator animator = prefab.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                Debug.LogWarning($"Attack setup skipped: no Animator on {prefabPath}");
                continue;
            }

            AnimatorController controller = GetAnimatorController(animator.runtimeAnimatorController);
            if (controller == null)
            {
                Debug.LogWarning($"Attack setup skipped: Animator Controller not found on {prefabPath}");
                continue;
            }

            string prefabName = Path.GetFileNameWithoutExtension(prefabPath);
            string unit = GetUnitName(prefabName);
            string team = prefabName.Contains("_Red_") ? "Red" : "Blue";
            SpriteRenderer renderer = animator.GetComponent<SpriteRenderer>() ??
                                      animator.GetComponentInChildren<SpriteRenderer>(true);
            Sprite walkSprite = renderer != null ? renderer.sprite : null;
            AnimationClip attackClip = GetAttackClip(
                unit,
                team,
                animator.transform.localScale,
                walkSprite);

            if (attackClip == null)
            {
                Debug.LogWarning($"Attack setup skipped: no attack art or clip for {prefabName}");
                continue;
            }

            ConfigureController(controller, attackClip);
            configured++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Attack animations configured for {configured} character prefabs.");
    }

    static string GetUnitName(string prefabName)
    {
        string[] names = { "Warrior", "Archer", "Golem", "Dragon", "Druid", "Priest" };
        foreach (string name in names)
            if (prefabName.StartsWith(name + "_"))
                return name;
        return string.Empty;
    }

    static AnimatorController GetAnimatorController(RuntimeAnimatorController runtimeController)
    {
        while (runtimeController is AnimatorOverrideController overrideController)
            runtimeController = overrideController.runtimeAnimatorController;

        return runtimeController as AnimatorController;
    }

    static AnimationClip GetAttackClip(
        string unit,
        string team,
        Vector3 baseScale,
        Sprite walkSprite)
    {
        if (string.IsNullOrEmpty(unit))
            return null;

        NormalizeAttackSpritePixelsPerUnit(unit, team, walkSprite);

        string existingClipPath = $"Assets/Animations/{unit}/{unit}_{team}_Attack.anim";
        AnimationClip existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(existingClipPath);
        if (existingClip != null)
        {
            existingClip.wrapMode = WrapMode.Loop;
            SetAttackSpriteFrames(existingClip, unit, team);
            SetClipLooping(existingClip);
            EditorUtility.SetDirty(existingClip);
            return existingClip;
        }
        string generatedClipPath = $"Assets/Animations/{unit}/{unit}_{team}_Attack_Generated.anim";
        AnimationClip generatedClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(generatedClipPath);
        if (generatedClip == null)
        {
            generatedClip = new AnimationClip
            {
                name = $"{unit}_{team}_Attack_Generated",
                frameRate = 10f,
                wrapMode = WrapMode.Loop
            };
        }

        SetAttackSpriteFrames(generatedClip, unit, team);

        SetClipLooping(generatedClip);

        if (AssetDatabase.Contains(generatedClip))
            EditorUtility.SetDirty(generatedClip);
        else
            AssetDatabase.CreateAsset(generatedClip, generatedClipPath);

        return generatedClip;
    }

    static void SetAttackSpriteFrames(AnimationClip clip, string unit, string team)
    {
        var frames = new System.Collections.Generic.List<Sprite>();
        for (int i = 1; i <= 3; i++)
        {
            Sprite frame = LoadFirstSprite($"Assets/Art/Characters/{unit}_{team}_Attack_{i:00}.png");
            if (frame != null)
                frames.Add(frame);
        }

        if (frames.Count == 0)
        {
            RemoveRootScaleCurves(clip);
            return;
        }

        // Golem attack poses: _02 is right hand, _01 is left hand.
        if (unit == "Golem" && frames.Count >= 2)
            frames = new System.Collections.Generic.List<Sprite> { frames[1], frames[0] };
        else
            frames.Add(frames[0]);        var keys = new ObjectReferenceKeyframe[frames.Count];
        for (int i = 0; i < frames.Count; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i * (unit == "Golem" ? 0.5f : 0.1f), value = frames[i] };

        EditorCurveBinding spriteBinding = EditorCurveBinding.PPtrCurve(
            string.Empty,
            typeof(SpriteRenderer),
            "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keys);
        RemoveRootScaleCurves(clip);
    }
    static void NormalizeAttackSpritePixelsPerUnit(string unit, string team, Sprite walkSprite)
    {
        if (walkSprite == null || walkSprite.rect.height <= 0f)
            return;

        string walkPath = AssetDatabase.GetAssetPath(walkSprite);
        TextureImporter walkImporter = AssetImporter.GetAtPath(walkPath) as TextureImporter;
        if (walkImporter == null)
            return;

        string[] textureGuids = AssetDatabase.FindAssets(
            "t:Texture2D",
            new[] { "Assets/Art/Characters" });

        foreach (string guid in textureGuids)
        {
            string texturePath = AssetDatabase.GUIDToAssetPath(guid);
            string textureName = Path.GetFileNameWithoutExtension(texturePath);
            if (!textureName.StartsWith($"{unit}_{team}_Attack_"))
                continue;

            Sprite attackSprite = LoadFirstSprite(texturePath);
            TextureImporter attackImporter = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (attackSprite == null || attackImporter == null || attackSprite.rect.height <= 0f)
                continue;

            float targetPixelsPerUnit =
                attackSprite.rect.height * walkImporter.spritePixelsPerUnit / walkSprite.rect.height;

            if (Mathf.Abs(attackImporter.spritePixelsPerUnit - targetPixelsPerUnit) > 0.01f)
            {
                attackImporter.spritePixelsPerUnit = targetPixelsPerUnit;
                attackImporter.SaveAndReimport();
            }
        }
    }

    static void SetClipLooping(AnimationClip clip)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        if (clip.name.StartsWith("Golem_"))
            settings.stopTime = 1f;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }
    static void RemoveRootScaleCurves(AnimationClip clip)
    {
        string[] properties = { "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
        foreach (string property in properties)
        {
            AnimationUtility.SetEditorCurve(
                clip,
                EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), property),
                null);
        }
    }
    static Sprite LoadFirstSprite(string assetPath)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            if (asset is Sprite sprite)
                return sprite;

        return null;
    }

    static void AddScalePulse(AnimationClip clip, Vector3 baseScale)
    {
        float[] times = { 0f, 0.07f, 0.14f, 0.22f };
        float[] factors = { 1f, 1.12f, 0.94f, 1f };

        string[] properties = { "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" };
        float[] values = { baseScale.x, baseScale.y, baseScale.z };

        for (int axis = 0; axis < properties.Length; axis++)
        {
            Keyframe[] keys = new Keyframe[times.Length];
            for (int i = 0; i < times.Length; i++)
                keys[i] = new Keyframe(times[i], values[axis] * factors[i]);

            AnimationUtility.SetEditorCurve(
                clip,
                EditorCurveBinding.FloatCurve(string.Empty, typeof(Transform), properties[axis]),
                new AnimationCurve(keys));
        }
    }

    static void ConfigureController(AnimatorController controller, AnimationClip attackClip)
    {
        if (!controller.parameters.Any(p => p.name == "IsAttacking" &&
                                            p.type == AnimatorControllerParameterType.Bool))
        {
            controller.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
        }

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState walkState = stateMachine.defaultState;
        if (walkState == null)
            walkState = stateMachine.states.Select(s => s.state).FirstOrDefault();

        if (walkState == null)
        {
            Debug.LogWarning($"Attack setup skipped: no default walk state in {controller.name}");
            return;
        }

        AnimatorState attackState = stateMachine.states
            .Select(s => s.state)
            .FirstOrDefault(s => s.name == "Attack");

        if (attackState == null)
            attackState = stateMachine.AddState("Attack");

        attackState.motion = attackClip;
        attackState.speed = controller.name.StartsWith("Golem_") ? 1f : 0.85f;

        AnimatorStateTransition attackTransition = stateMachine.anyStateTransitions
            .FirstOrDefault(t => t.destinationState == attackState);
        if (attackTransition == null)
            attackTransition = stateMachine.AddAnyStateTransition(attackState);

        attackTransition.hasExitTime = false;
        attackTransition.hasFixedDuration = true;
        attackTransition.duration = 0.03f;
        attackTransition.canTransitionToSelf = false;
        attackTransition.conditions = new AnimatorCondition[0];
        attackTransition.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");

        AnimatorStateTransition returnTransition = attackState.transitions
            .FirstOrDefault(t => t.destinationState == walkState);
        if (returnTransition == null)
            returnTransition = attackState.AddTransition(walkState);

        returnTransition.hasExitTime = false;
        returnTransition.hasFixedDuration = true;
        returnTransition.duration = 0.08f;
        returnTransition.conditions = new AnimatorCondition[0];
        returnTransition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");

        EditorUtility.SetDirty(controller);
    }
}
