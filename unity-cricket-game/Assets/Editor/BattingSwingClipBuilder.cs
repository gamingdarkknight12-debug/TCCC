using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Cricket.Editor
{
    /// <summary>
    /// Hand-authors a simple Humanoid muscle-space batting swing clip (backswing, downswing,
    /// point of contact, follow-through) since no free cricket/baseball swing animation exists on
    /// the Asset Store. Muscle curves retarget onto any Humanoid-rigged character via Mecanim, so
    /// this plays correctly on the Human Character Dummy models without needing their raw bone
    /// names.
    /// </summary>
    public static class BattingSwingClipBuilder
    {
        public static AnimationClip CreateOrLoad(string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (existing != null) return existing;

            var clip = new AnimationClip { name = "BattingSwing", frameRate = 30f };

            var tracks = new Dictionary<string, (float time, float value)[]>
            {
                ["Spine Front-Back"] = new[] { (0f, 0f), (0.15f, 0f), (0.3f, 0.2f), (0.45f, 0.1f), (0.6f, 0f) },
                ["Spine Twist Left-Right"] = new[] { (0f, -0.4f), (0.15f, -0.1f), (0.3f, 0.5f), (0.45f, 0.7f), (0.6f, 0.3f) },
                ["Chest Twist Left-Right"] = new[] { (0f, -0.3f), (0.15f, -0.05f), (0.3f, 0.4f), (0.45f, 0.6f), (0.6f, 0.2f) },
                ["Left Arm Down-Up"] = new[] { (0f, 0.5f), (0.15f, 0.3f), (0.3f, -0.1f), (0.45f, 0.6f), (0.6f, 0.1f) },
                ["Left Arm Front-Back"] = new[] { (0f, -0.6f), (0.15f, 0.1f), (0.3f, 0.7f), (0.45f, 0.9f), (0.6f, 0.4f) },
                ["Left Forearm Stretch"] = new[] { (0f, -0.3f), (0.15f, -0.1f), (0.3f, 0.2f), (0.45f, 0.1f), (0.6f, 0f) },
                ["Right Arm Down-Up"] = new[] { (0f, 0.4f), (0.15f, 0.25f), (0.3f, -0.1f), (0.45f, 0.6f), (0.6f, 0.1f) },
                ["Right Arm Front-Back"] = new[] { (0f, -0.6f), (0.15f, 0.1f), (0.3f, 0.7f), (0.45f, 0.9f), (0.6f, 0.4f) },
                ["Right Forearm Stretch"] = new[] { (0f, -0.3f), (0.15f, -0.1f), (0.3f, 0.2f), (0.45f, 0.1f), (0.6f, 0f) },
            };

            var validMuscleNames = new HashSet<string>(HumanTrait.MuscleName);
            int applied = 0;

            foreach (var track in tracks)
            {
                if (!validMuscleNames.Contains(track.Key))
                {
                    Debug.LogWarning($"BattingSwingClipBuilder: muscle name '{track.Key}' not recognised by HumanTrait.MuscleName - skipping.");
                    continue;
                }

                var curve = new AnimationCurve();
                foreach (var (time, value) in track.Value)
                {
                    curve.AddKey(new Keyframe(time, value));
                }

                for (int i = 0; i < curve.length; i++)
                {
                    curve.SmoothTangents(i, 0f);
                }

                var binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), track.Key);
                AnimationUtility.SetEditorCurve(clip, binding, curve);
                applied++;
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, assetPath);
            AssetDatabase.SaveAssets();

            Debug.Log($"Hand-authored BattingSwing clip created at {assetPath} with {applied}/{tracks.Count} muscle curves applied (no free cricket/baseball swing animation exists on the Asset Store).");

            return clip;
        }
    }
}
