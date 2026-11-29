using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// สร้าง State ท่าฟันคอมโบมีดใน PlayerAnim.controller ตาม Combo Steps ของ Knife.prefab (KnifeAction)
///   - State ที่ยังไม่มี → สร้างใหม่ ใส่คลิป Placeholder และ Transition กลับ Idle เมื่อเล่นจบ (Exit Time)
///   - State ที่มีอยู่แล้วและมี Motion → ไม่แตะ (คลิปจริงที่ใส่เองไม่โดนทับ)
///   - State ที่มีแต่ Motion ว่าง → ใส่ Placeholder ให้
/// ใส่คลิปจริง: เลือก State ใน Animator แล้วเปลี่ยน Motion จากนั้นปรับ Duration / Hit Delay ของท่านั้นใน Knife.prefab
/// KnifeAction เรียก State ด้วย CrossFade ตามชื่อ จึงไม่ต้องมี Parameter/Trigger
/// </summary>
public static class KnifeComboAnimSetup
{
    private const string ControllerPath = "Assets/ArtAssets/Model/Character/PlayerAnim.controller";
    private const string KnifePrefabPath = "Assets/Prefabs/Items/Knife.prefab";
    private const string PlaceholderPath = "Assets/ArtAssets/Model/Character/NewMige/Stand To Cover.fbx";

    [MenuItem("Tools/Paralate/Animation/Setup Knife Combo States")]
    public static void Setup()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        GameObject knifePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(KnifePrefabPath);
        KnifeAction knife = knifePrefab != null ? knifePrefab.GetComponent<KnifeAction>() : null;
        if (controller == null || knife == null)
        {
            Debug.LogError("[KnifeCombo] ไม่พบ PlayerAnim.controller หรือ KnifeAction ใน Knife.prefab");
            return;
        }

        AnimationClip placeholder = LoadFirstClip(PlaceholderPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = Find(machine, "Idle") ?? machine.defaultState;

        int created = 0, filled = 0;
        for (int i = 0; i < knife.comboSteps.Count; i++)
        {
            KnifeComboStep step = knife.comboSteps[i];
            if (string.IsNullOrEmpty(step.animatorState))
                continue;

            AnimatorState state = Find(machine, step.animatorState);
            if (state == null)
            {
                state = machine.AddState(step.animatorState, new Vector3(560f, 60f + i * 70f, 0f));
                created++;

                if (idle != null)
                {
                    AnimatorStateTransition back = state.AddTransition(idle);
                    back.hasExitTime = true;
                    back.exitTime = 0.95f;
                    back.duration = 0.1f;
                }
            }

            if (state.motion == null && placeholder != null)
            {
                state.motion = placeholder;
                // ให้คลิป Placeholder ยาวเท่า Duration ของท่า (คลิปจริงค่อยปรับ Speed เอง)
                state.speed = placeholder.length / Mathf.Max(0.05f, step.duration);
                filled++;
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"[KnifeCombo] สร้าง State ใหม่ {created} / ใส่ Placeholder {filled} (คลิป: {(placeholder != null ? placeholder.name : "ไม่พบ")})");
    }

    private static AnimatorState Find(AnimatorStateMachine machine, string name)
    {
        foreach (ChildAnimatorState child in machine.states)
            if (child.state.name == name)
                return child.state;
        return null;
    }

    private static AnimationClip LoadFirstClip(string path)
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        return null;
    }
}
