using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Game.Inventory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Fits and checks a <c>LeftArm</c> layer pose for a held shield (spec-sword-drawn-animation-polish): nine constant
    /// left-arm muscles over a base clip, through the same two-layer mix the Animator runs (base clip + arm clip under
    /// <c>LeftArmMask</c>), so that a shield in <c>LeftWeaponSocket</c> with <see cref="ShieldSO.heldPose"/> stands upright,
    /// faces a chosen direction and sits at a chosen spot. Called from the Unity MCP (<c>execute_code</c>); the result of
    /// <see cref="Fit"/> goes into <see cref="OffhandArmLayerBuilder.ShieldLowReady"/> by hand.
    /// Shield frame (Prefabs/Items/CLAUDE.md): <c>Drawn</c> +Z = front face, +Y = up, origin = grip.
    /// </summary>
    public static class OffhandArmPoseFit
    {
        private const string PREFAB = "Assets/_Game/Prefabs/Characters/Humanoid_BaseHero.prefab";
        private const string SHIELDS = "Assets/_Game/Data/Items/Shields/";
        private const string SWORD = "Assets/_Game/Data/Items/Weapons/Swords/Weapon_ShortIronSword.asset";
        public const string SWORD_CLIPS = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";

        /// <summary>The muscles a pose sets, in the order of every <c>float[]</c> here.</summary>
        public static readonly string[] Muscles =
        {
            "Left Shoulder Down-Up", "Left Shoulder Front-Back", "Left Arm Down-Up", "Left Arm Front-Back", "Left Arm Twist In-Out",
            "Left Forearm Stretch", "Left Forearm Twist In-Out", "Left Hand Down-Up", "Left Hand In-Out",
        };

        /// <summary>What a fit aims at, in the character's space (x right, y up, z forward; metres, degrees).</summary>
        public struct Target
        {
            public Vector3 Grip;        // where the shield's grip sits
            public float FaceYaw;       // 0 = the shield faces the character's front, negative = toward its left
            public float WristLimit;    // largest |Left Hand Down-Up| / |Left Hand In-Out| allowed
            public float PositionWeight; // cost of 1 cm of grip error, against 1 for 1 degree of facing or tilt
        }

        /// <summary>Reads how the shield stands in a pose: facing, tilt and grip, in the character's space.</summary>
        public struct Reading
        {
            public float FaceYaw, FacePitch, Tilt;
            public Vector3 Grip, Elbow, Hand;
            public override string ToString() => string.Format(CultureInfo.InvariantCulture,
                "face yaw {0:F0} pitch {1:F0}, {2:F0} from upright, grip ({3:F2} {4:F2} {5:F2}), elbow ({6:F2} {7:F2} {8:F2}), hand ({9:F2} {10:F2} {11:F2})",
                FaceYaw, FacePitch, Tilt, Grip.x, Grip.y, Grip.z, Elbow.x, Elbow.y, Elbow.z, Hand.x, Hand.y, Hand.z);
        }

        /// <summary>
        /// Coordinate descent from <paramref name="start"/> (null = all zero) on the arm, forearm and hand muscles (the two
        /// shoulder muscles keep their start values) over frame 0 of <paramref name="clipPath"/>. Returns the report: the
        /// fitted values as code lines, then the shield's reading over each clip of <paramref name="checkClips"/>.
        /// </summary>
        public static string Fit(string clipPath, Target target, float[] start = null, string[] checkClips = null,
            string shield = "Shield_RoundWoodShield")
        {
            var report = new StringBuilder();
            using (var rig = new Rig(shield, false))
            {
                AnimationClip clip = LoadClip(clipPath);
                var best = start != null ? (float[])start.Clone() : new float[Muscles.Length];
                Vector3 faceDir = Quaternion.Euler(0f, target.FaceYaw, 0f) * Vector3.forward;
                Func<float[], float> cost = values =>
                {
                    rig.Pose(clip, 0f, values);
                    float face = Vector3.Angle(rig.Drawn.forward, faceDir), tilt = Vector3.Angle(rig.Drawn.up, Vector3.up);
                    float cm = (rig.Drawn.position - target.Grip).magnitude * 100f;
                    return face * face + tilt * tilt + target.PositionWeight * cm * cm;
                };
                float bestCost = cost(best), step = 0.4f;
                int evaluations = 1;
                while (step > 0.004f)
                {
                    bool improved = false;
                    for (int i = 2; i < best.Length; i++) // 0, 1 = shoulder: fitting them drove Down-Up to -1 (torch fit)
                    {
                        float limit = i >= 7 ? target.WristLimit : 1f;
                        foreach (float delta in new[] { step, -step })
                        {
                            var trial = (float[])best.Clone();
                            trial[i] = Mathf.Clamp(trial[i] + delta, -limit, limit);
                            float c = cost(trial);
                            evaluations++;
                            if (c < bestCost - 0.01f) { best = trial; bestCost = c; improved = true; }
                        }
                    }
                    if (!improved) step *= 0.5f;
                }
                rig.Pose(clip, 0f, best);
                report.AppendLine(string.Format(CultureInfo.InvariantCulture, "fit ({0} evaluations, cost {1:F0}): {2}", evaluations, bestCost, rig.Read()));
                for (int i = 0; i < Muscles.Length; i++)
                    report.AppendLine(string.Format(CultureInfo.InvariantCulture, "            (\"{0}\", {1:F3}f),", Muscles[i], best[i]));
                report.AppendLine("values: " + string.Join(", ", Array.ConvertAll(best, v => v.ToString("F3", CultureInfo.InvariantCulture) + "f")));
                if (checkClips != null) report.Append(Sweep(rig, best, checkClips));
            }
            return report.ToString();
        }

        /// <summary>The shield's reading with <paramref name="values"/> (null = the clip's own arm) over each clip, min..max over the loop.</summary>
        public static string Check(float[] values, string[] clips, string shield = "Shield_RoundWoodShield")
        {
            using (var rig = new Rig(shield, false)) return Sweep(rig, values, clips);
        }

        /// <summary>
        /// Renders <c>{tag}_{front|left|threequarter}.png</c> into <paramref name="outDir"/>: the base hero with the sword and
        /// the shield at <paramref name="normalizedTime"/> of the clip, <paramref name="values"/> on the left arm (null = the
        /// clip's own arm). One pose per call: several poses rendered in one editor frame draw stale skinning.
        /// </summary>
        public static string Capture(string outDir, string tag, string clipPath, float normalizedTime, float[] values,
            string shield = "Shield_RoundWoodShield", int size = 560)
        {
            using (var rig = new Rig(shield, true))
            {
                AnimationClip clip = LoadClip(clipPath);
                rig.Pose(clip, normalizedTime * clip.length, values);
                rig.Render(outDir, tag, size);
                return tag + ": " + rig.Read();
            }
        }

        private static string Sweep(Rig rig, float[] values, string[] clips)
        {
            var report = new StringBuilder();
            foreach (string path in clips)
            {
                AnimationClip clip = LoadClip(path);
                float yawMin = 999f, yawMax = -999f, pitchMin = 999f, pitchMax = -999f, tilt = 0f, low = 999f, high = -999f;
                int samples = Mathf.Max(1, Mathf.RoundToInt(clip.length * 10f));
                for (int k = 0; k < samples; k++)
                {
                    rig.Pose(clip, clip.length * k / samples, values);
                    Reading r = rig.Read();
                    yawMin = Mathf.Min(yawMin, r.FaceYaw); yawMax = Mathf.Max(yawMax, r.FaceYaw);
                    pitchMin = Mathf.Min(pitchMin, r.FacePitch); pitchMax = Mathf.Max(pitchMax, r.FacePitch);
                    tilt = Mathf.Max(tilt, r.Tilt);
                    low = Mathf.Min(low, r.Grip.y); high = Mathf.Max(high, r.Grip.y);
                }
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  {0}: face yaw {1:F0}..{2:F0}, pitch {3:F0}..{4:F0}, at most {5:F0} from upright, grip height {6:F2}..{7:F2}",
                    clip.name, yawMin, yawMax, pitchMin, pitchMax, tilt, low, high));
            }
            return report.ToString();
        }

        private static AnimationClip LoadClip(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) return clip;
            throw new InvalidOperationException($"OffhandArmPoseFit: no clip in {path}");
        }

        /// <summary>The base hero in a preview scene with the shield (and, for a render, the sword, lights and a camera).</summary>
        private sealed class Rig : IDisposable
        {
            private readonly UnityEngine.SceneManagement.Scene _scene;
            private readonly Animator _animator;
            private readonly AvatarMask _mask;
            private readonly AnimationClip _armClip;
            public Transform Drawn { get; }

            public Rig(string shieldName, bool forRender)
            {
                _scene = EditorSceneManager.NewPreviewScene();
                _armClip = new AnimationClip { frameRate = 30f };
                try
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
                    if (prefab == null) throw new InvalidOperationException($"OffhandArmPoseFit: no prefab at {PREFAB}");
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
                    foreach (var behaviour in go.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                    _animator = go.GetComponentInChildren<Animator>();
                    if (_animator == null || _animator.avatar == null || !_animator.avatar.isHuman)
                        throw new InvalidOperationException("OffhandArmPoseFit: the base hero has no humanoid Animator");
                    _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    _animator.applyRootMotion = false;
                    foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        smr.forceMatrixRecalculationPerRender = true;
                        smr.updateWhenOffscreen = true;
                    }
                    _mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(OffhandArmLayerBuilder.MASK_PATH);
                    if (_mask == null) throw new InvalidOperationException($"OffhandArmPoseFit: no mask at {OffhandArmLayerBuilder.MASK_PATH}");
                    Transform right = null, left = null;
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "WeaponSocket") right = t;
                        if (t.name == "LeftWeaponSocket") left = t;
                    }
                    if (left == null || right == null) throw new InvalidOperationException("OffhandArmPoseFit: hand sockets not found");

                    var shield = AssetDatabase.LoadAssetAtPath<ShieldSO>(SHIELDS + shieldName + ".asset");
                    if (shield == null || shield.equipVisualPrefab == null)
                        throw new InvalidOperationException($"OffhandArmPoseFit: no shield / visual prefab for {shieldName}");
                    Drawn = Attach(shield.equipVisualPrefab, left);
                    shield.heldPose.ApplyTo(Drawn);
                    if (!forRender) return;

                    var sword = AssetDatabase.LoadAssetAtPath<WeaponSO>(SWORD);
                    if (sword != null && sword.equipVisualPrefab != null)
                    {
                        Transform blade = Attach(sword.equipVisualPrefab, right);
                        if (sword.archetype != null) sword.archetype.drawnPose.ApplyTo(blade);
                    }
                    foreach (var rotation in new[] { Quaternion.Euler(30f, 160f, 0f), Quaternion.Euler(-20f, -20f, 0f), Quaternion.Euler(20f, -90f, 0f) })
                    {
                        var lightGo = new GameObject("CaptureLight");
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, _scene);
                        var light = lightGo.AddComponent<Light>();
                        light.type = LightType.Directional;
                        light.intensity = 1f;
                        lightGo.transform.rotation = rotation;
                    }
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            private static Transform Attach(GameObject visualPrefab, Transform socket)
            {
                var visual = (GameObject)UnityEngine.Object.Instantiate(visualPrefab, socket);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                Transform drawn = visual.transform.Find("Drawn");
                if (drawn == null) throw new InvalidOperationException($"OffhandArmPoseFit: {visualPrefab.name} has no 'Drawn' child");
                drawn.gameObject.SetActive(true);
                Transform sheathed = visual.transform.Find("Sheathed");
                if (sheathed != null) sheathed.gameObject.SetActive(false);
                return drawn;
            }

            /// <summary>Base clip at <paramref name="time"/> (Foot IK on, as the locomotion state plays it), the arm values on top.</summary>
            public void Pose(AnimationClip baseClip, float time, float[] values)
            {
                _armClip.ClearCurves();
                if (values != null)
                    for (int i = 0; i < Muscles.Length; i++)
                        AnimationUtility.SetEditorCurve(_armClip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), Muscles[i]),
                            AnimationCurve.Constant(0f, 1f, values[i]));
                _animator.enabled = true;
                _animator.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var graph = PlayableGraph.Create("OffhandArmPoseFit");
                try
                {
                    var output = AnimationPlayableOutput.Create(graph, "out", _animator);
                    var basePlayable = AnimationClipPlayable.Create(graph, baseClip);
                    basePlayable.SetApplyFootIK(true);
                    basePlayable.SetTime(time);
                    var mixer = AnimationLayerMixerPlayable.Create(graph, 2);
                    graph.Connect(basePlayable, 0, mixer, 0);
                    mixer.SetInputWeight(0, 1f);
                    if (values != null)
                    {
                        var armPlayable = AnimationClipPlayable.Create(graph, _armClip);
                        graph.Connect(armPlayable, 0, mixer, 1);
                        mixer.SetInputWeight(1, 1f);
                        mixer.SetLayerMaskFromAvatarMask(1, _mask);
                    }
                    output.SetSourcePlayable(mixer);
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    graph.Evaluate(0f);
                }
                finally
                {
                    graph.Destroy();
                    _animator.enabled = false;
                }
            }

            public Reading Read()
            {
                Vector3 face = Drawn.forward;
                return new Reading
                {
                    FaceYaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg,
                    FacePitch = Mathf.Asin(Mathf.Clamp(face.y, -1f, 1f)) * Mathf.Rad2Deg,
                    Tilt = Vector3.Angle(Drawn.up, Vector3.up),
                    Grip = Drawn.position,
                    Elbow = _animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).position,
                    Hand = _animator.GetBoneTransform(HumanBodyBones.LeftHand).position,
                };
            }

            public void Render(string outDir, string tag, int size)
            {
                Directory.CreateDirectory(outDir);
                var camGo = new GameObject("CaptureCamera");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, _scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = _scene;
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.3f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.35f, 0.4f, 0.45f);
                var rt = new RenderTexture(size, size, 24);
                cam.targetTexture = rt;
                try
                {
                    Transform root = _animator.transform;
                    Vector3 center = root.position + Vector3.up * 0.95f;
                    var views = new List<(string name, Vector3 dir)>
                    {
                        ("front", root.forward), ("left", -root.right), ("threequarter", (root.forward - root.right).normalized),
                    };
                    foreach (var view in views)
                    {
                        cam.transform.position = center + view.dir * 4.2f;
                        cam.transform.LookAt(center, Vector3.up);
                        cam.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                        try
                        {
                            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                            tex.Apply();
                            File.WriteAllBytes(Path.Combine(outDir, $"{tag}_{view.name}.png"), tex.EncodeToPNG());
                        }
                        finally
                        {
                            UnityEngine.Object.DestroyImmediate(tex);
                        }
                    }
                }
                finally
                {
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(rt);
                }
            }

            public void Dispose()
            {
                if (_armClip != null) UnityEngine.Object.DestroyImmediate(_armClip);
                EditorSceneManager.ClosePreviewScene(_scene);
            }
        }
    }
}
