using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;

// Gera o AnimatorController do Última Zona (UZAnimator.controller) com
// um estado por ação, usando os clips UAL. Motivo: nem o componente
// legacy Animation nem o SampleAnimation manual aplicam as curvas no
// player Linux (o tempo avança, os ossos ficam na bind pose — T-pose).
// O Animator é o caminho padrão de runtime; o controller referencia os
// clips, o que força o build a incluir as curvas deles.
// Também gera o Avatar dos modelos (avatarSetup=CreateFromThisModel),
// necessário para o Animator tocar clips Generic.
// Rodar:
// Unity -projectPath . -executeMethod BuildUZAnimator.Build -quit -batchmode
public static class BuildUZAnimator
{
    private static readonly string[] Actions =
    {
        "Idle", "Walk", "Run", "Jump", "Crouch", "CrouchWalk",
        "Aim", "Shoot", "Reload", "Hit", "Death"
    };

    private static readonly string[] ClipSearch =
    {
        "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Jump_Loop",
        "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Pistol_Aim_Neutral",
        "Pistol_Shoot", "Pistol_Reload", "Hit_Chest", "Death01"
    };

    public static void Build()
    {
        // 1) Avatar dos modelos (o importador estava com avatarSetup=0,
        // sem Avatar — o Animator não anima sem um).
        foreach (string fbx in new[]
        {
            "Assets/Resources/UZ/Chars/Superhero_Male_FullBody.fbx",
            "Assets/Resources/UZ/Chars/Superhero_Female_FullBody.fbx"
        })
        {
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[BuildUZAnimator] sem importer: " + fbx); continue; }
            if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
                Debug.Log("[BuildUZAnimator] Avatar gerado: " + fbx);
            }
            else Debug.Log("[BuildUZAnimator] Avatar já existe: " + fbx);
        }

        // 2) Clips UAL (sub-assets do FBX de animações).
        AnimationClip[] all = Resources.LoadAll<AnimationClip>("UZ/Chars/UAL1_Standard");
        var byName = new Dictionary<string, AnimationClip>();
        foreach (AnimationClip c in all)
            if (c != null) byName[c.name] = c;

        // 3) Controller.
        string path = "Assets/Resources/UZ/Chars/UZAnimator.controller";
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ctrl == null)
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorControllerLayer layer = ctrl.layers[0];
        AnimatorStateMachine sm = layer.stateMachine;
        // Remove estados antigos (rebuild limpo).
        foreach (ChildAnimatorState st in sm.states)
            sm.RemoveState(st.state);
        AnimatorState defaultState = null;
        for (int i = 0; i < Actions.Length; i++)
        {
            AnimationClip clip = null;
            if (!byName.TryGetValue(ClipSearch[i], out clip))
                byName.TryGetValue("Armature|" + ClipSearch[i], out clip);
            if (clip == null)
            {
                Debug.LogWarning("[BuildUZAnimator] clip não achado: " + ClipSearch[i]);
                continue;
            }
            AnimatorState state = sm.AddState(Actions[i]);
            state.motion = clip;
            state.speed = 1f;
            if (Actions[i] == "Idle") defaultState = state;
            Debug.Log("[BuildUZAnimator] estado: " + Actions[i] + " <- " + clip.name);
        }
        if (defaultState != null) sm.defaultState = defaultState;
        AssetDatabase.SaveAssets();
        Debug.Log("[BuildUZAnimator] controller salvo: " + path +
            " estados=" + sm.states.Length);
    }
}
