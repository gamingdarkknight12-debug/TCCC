using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Cricket.Gameplay;

namespace Cricket.Editor
{
    /// <summary>
    /// Builds the shared CricketCharacter Animator Controller and a small set of named character
    /// prefabs (one per on-field role, so bowler/striker/non-striker/fielders stay as visually
    /// distinct as the old colour-coded capsules were) from the imported Human Character Dummy
    /// meshes and Cricket Bowling Animations Pack clips.
    /// Menu: Cricket > Build Cricket Character Prefabs. Run after importing both Asset Store
    /// packages (Human Character Dummy, Cricket Bowling Animations Pack).
    /// </summary>
    public static class CricketCharacterFactory
    {
        private const string ControllerPath = "Assets/Animation/CricketCharacter.controller";
        private const string BattingSwingClipPath = "Assets/Animation/BattingSwing.anim";
        private const string IdleClipPath = "Assets/HamzaKhan/Animations/StandIdle.anim";
        private const string BowlingAnimFolder = "Assets/HamzaKhan/Animations/CricketBowlingHumanoidAnimations";

        // Index order must match PlayerVisual.SelectBowlType: 0-1 pace, 2-3 pace (opposite arm,
        // unused by current selection logic but kept available), 4-5 off-spin family, 6-7 leg-spin family.
        private static readonly string[] BowlingClipNames =
        {
            "RightArmFastBowler",
            "RightArmMediumFastBowler",
            "LeftArmFastBowler",
            "LeftArmMediumFastBowler",
            "RightArmOffSpinner",
            "LeftArmOrthodoxSpinner",
            "RightArmLegSpinner",
            "LeftArmWristSpinner",
        };

        private static readonly (string role, string sourcePrefab)[] Roles =
        {
            ("Bowler", "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Blue.prefab"),
            ("Striker", "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Red.prefab"),
            ("NonStriker", "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Yellow.prefab"),
            ("Fielder", "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M White.prefab"),
            ("Wicketkeeper", "Assets/Kevin Iglesias/Human Character Dummy/Prefabs/HumanDummy_M Purple.prefab"),
        };

        [MenuItem("Cricket/Build Cricket Character Prefabs")]
        public static void Build()
        {
            EnsureFolder("Assets/Animation");
            EnsureFolder("Assets/Prefabs");

            AnimationClip battingSwing = BattingSwingClipBuilder.CreateOrLoad(BattingSwingClipPath);
            AnimatorController controller = BuildController(battingSwing);
            if (controller == null) return;

            foreach (var (role, sourcePrefab) in Roles)
            {
                BuildRolePrefab(role, sourcePrefab, controller);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Cricket character prefabs built under Assets/Prefabs/.");
        }

        private static void BuildRolePrefab(string role, string sourcePrefabPath, AnimatorController controller)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
            if (source == null)
            {
                Debug.LogError($"Could not load source prefab '{sourcePrefabPath}' for role '{role}'.");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = $"CricketCharacter_{role}";

            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            if (instance.GetComponent<PlayerVisual>() == null)
            {
                instance.AddComponent<PlayerVisual>();
            }

            string prefabPath = $"Assets/Prefabs/CricketCharacter_{role}.prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
        }

        private static AnimatorController BuildController(AnimationClip battingSwing)
        {
            var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
            if (idleClip == null)
            {
                Debug.LogError($"Could not load idle clip at {IdleClipPath}.");
                return null;
            }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Bowl", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("BowlType", AnimatorControllerParameterType.Int);
            controller.AddParameter("Swing", AnimatorControllerParameterType.Trigger);

            var stateMachine = controller.layers[0].stateMachine;

            var idleState = stateMachine.AddState("Idle");
            idleState.motion = idleClip;
            stateMachine.defaultState = idleState;

            for (int i = 0; i < BowlingClipNames.Length; i++)
            {
                string clipPath = $"{BowlingAnimFolder}/{BowlingClipNames[i]}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    Debug.LogWarning($"Could not load bowling clip at {clipPath} - skipping BowlType {i}.");
                    continue;
                }

                var bowlState = stateMachine.AddState($"Bowl_{BowlingClipNames[i]}");
                bowlState.motion = clip;

                var toBowl = stateMachine.AddAnyStateTransition(bowlState);
                toBowl.AddCondition(AnimatorConditionMode.If, 0f, "Bowl");
                toBowl.AddCondition(AnimatorConditionMode.Equals, i, "BowlType");
                toBowl.hasExitTime = false;
                toBowl.duration = 0.05f;
                toBowl.canTransitionToSelf = false;

                var toIdle = bowlState.AddTransition(idleState);
                toIdle.hasExitTime = true;
                toIdle.exitTime = 0.9f;
                toIdle.duration = 0.2f;
            }

            var battingState = stateMachine.AddState("BattingSwing");
            battingState.motion = battingSwing;

            var toSwing = stateMachine.AddAnyStateTransition(battingState);
            toSwing.AddCondition(AnimatorConditionMode.If, 0f, "Swing");
            toSwing.hasExitTime = false;
            toSwing.duration = 0.02f;
            toSwing.canTransitionToSelf = false;

            var swingToIdle = battingState.AddTransition(idleState);
            swingToIdle.hasExitTime = true;
            swingToIdle.exitTime = 0.9f;
            swingToIdle.duration = 0.1f;

            return controller;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folderName = Path.GetFileName(path);

            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
