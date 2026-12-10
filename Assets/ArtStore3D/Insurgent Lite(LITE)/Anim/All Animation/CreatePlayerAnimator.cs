#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Покласти у папку Assets/Editor/
// Меню: Tools -> Create Player Animator Controller
public static class CreatePlayerAnimator
{
    [MenuItem("Tools/Create Player Animator Controller")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animation"))
            AssetDatabase.CreateFolder("Assets", "Animation");

        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Animation/PlayerAnimator.controller");
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);

        // ---------- Параметри ----------
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        c.AddParameter("IsFiring", AnimatorControllerParameterType.Bool);
        c.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        c.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Death", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;

        // ---------- Стани ----------
        AnimatorState idle = sm.AddState("idle", new Vector3(300, 100, 0));
        AnimatorState walk = sm.AddState("walk", new Vector3(300, 200, 0));
        AnimatorState run = sm.AddState("run", new Vector3(300, 300, 0));
        AnimatorState jump = sm.AddState("jump", new Vector3(600, 200, 0));
        AnimatorState firing = sm.AddState("firing", new Vector3(600, 300, 0));
        AnimatorState death = sm.AddState("death", new Vector3(600, 50, 0));
        sm.defaultState = idle;

        // ---------- Пошук клипів у проєкті ----------
        List<AnimationClip> clips = LoadAllClips();
        idle.motion = FindClip(clips, "idle");
        walk.motion = FindClip(clips, "walk");
        run.motion = FindClip(clips, "run", "sprint");
        jump.motion = FindClip(clips, "jump");
        firing.motion = FindClip(clips, "firing", "fire", "shoot");
        death.motion = FindClip(clips, "death", "die");

        // ---------- Рух: idle <-> walk <-> run ----------
        // (рух працює лише коли не стріляємо)
        Tr(idle, walk).Gt("Speed", 0.1f).Not("IsFiring");
        Tr(walk, idle).Lt("Speed", 0.1f).Not("IsFiring");
        Tr(walk, run).Gt("Speed", 0.7f).Not("IsFiring");
        Tr(run, walk).Lt("Speed", 0.7f).Not("IsFiring");
        Tr(run, idle).Lt("Speed", 0.1f).Not("IsFiring");
        Tr(idle, run).Gt("Speed", 0.7f).Not("IsFiring");

        // ---------- Стрільба ----------
        Tr(idle, firing).Is("IsFiring");
        Tr(walk, firing).Is("IsFiring");
        Tr(run, firing).Is("IsFiring");
        Tr(firing, idle).Not("IsFiring").Lt("Speed", 0.1f);
        Tr(firing, walk).Not("IsFiring").Gt("Speed", 0.1f).Lt("Speed", 0.7f);
        Tr(firing, run).Not("IsFiring").Gt("Speed", 0.7f);

        // ---------- Стрибок (з будь-якого стану) ----------
        AnimatorStateTransition anyJump = sm.AddAnyStateTransition(jump);
        Setup(anyJump, -1f, 0.05f);
        anyJump.canTransitionToSelf = false;
        anyJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");

        // Повернення зі стрибка: коли приземлились (exit time щоб не вийти в той самий кадр)
        AnimatorStateTransition jumpToIdle = jump.AddTransition(idle);
        Setup(jumpToIdle, 0.3f, 0.1f);
        jumpToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

        // ---------- Смерть (з будь-якого стану, без виходу) ----------
        AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(death);
        Setup(anyDeath, -1f, 0.1f);
        anyDeath.canTransitionToSelf = false;
        anyDeath.AddCondition(AnimatorConditionMode.If, 0, "Death");

        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = c;

        Debug.Log("PlayerAnimator створено: " + path);
        Report("idle", idle); Report("walk", walk); Report("run", run);
        Report("jump", jump); Report("firing", firing); Report("death", death);
    }

    // ---------- Допоміжні ----------

    class TrBuilder
    {
        public AnimatorStateTransition t;
        public TrBuilder Gt(string p, float v) { t.AddCondition(AnimatorConditionMode.Greater, v, p); return this; }
        public TrBuilder Lt(string p, float v) { t.AddCondition(AnimatorConditionMode.Less, v, p); return this; }
        public TrBuilder Is(string p) { t.AddCondition(AnimatorConditionMode.If, 0, p); return this; }
        public TrBuilder Not(string p) { t.AddCondition(AnimatorConditionMode.IfNot, 0, p); return this; }
    }

    static TrBuilder Tr(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        Setup(t, -1f, 0.1f);
        return new TrBuilder { t = t };
    }

    static void Setup(AnimatorStateTransition t, float exitTime, float duration)
    {
        t.hasExitTime = exitTime >= 0f;
        t.exitTime = exitTime >= 0f ? exitTime : 0f;
        t.hasFixedDuration = true;
        t.duration = duration;
    }

    static List<AnimationClip> LoadAllClips()
    {
        var result = new List<AnimationClip>();
        var seen = new HashSet<AnimationClip>();
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(p))
            {
                AnimationClip clip = o as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                if (seen.Add(clip)) result.Add(clip);
            }
        }
        return result;
    }

    static AnimationClip FindClip(List<AnimationClip> clips, params string[] aliases)
    {
        foreach (string alias in aliases)
        {
            string a = alias.ToLowerInvariant();

            foreach (AnimationClip c in clips)
                if (c.name.ToLowerInvariant() == a) return c;

            AnimationClip best = null;
            foreach (AnimationClip c in clips)
            {
                if (!c.name.ToLowerInvariant().Contains(a)) continue;
                if (best == null || c.name.Length < best.name.Length) best = c;
            }
            if (best != null) return best;
        }
        return null;
    }

    static void Report(string label, AnimatorState s)
    {
        if (s.motion == null)
            Debug.LogWarning("Не знайдено анімацію для стану '" + label + "' — призначте вручну в Animator.");
        else
            Debug.Log("Стан '" + label + "' -> " + s.motion.name);
    }
}
#endif
