using System;
using System.Collections.Generic;
using System.Linq;
using Game.AI;
using Game.Animations;
using Game.Core;
using Game.NPC;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Bakes the mowing loop <c>work reap scythe.anim</c> (spec-pim-reaps-the-strips) and the tool that goes with it. The Mixamo clip
    /// ("Harvesting", <see cref="SOURCE"/>) walks a metre a loop and holds its shaft like a long sword, so only its turn of the body is
    /// used: one stroke, there (the cut, right to left along the ground) and back. The feet stay planted, the scythe swings on a drawn
    /// path and both hands hold its grips. Writes the clip, <c>Tool_Scythe</c> with its pose in the hand and the catalog's Reap entry;
    /// run <c>Tools/Characters/Build Activity Clips</c> afterwards. Rerun it whenever the scythe or a number here changes.
    /// </summary>
    public static class ReapClipBaker
    {
        private const string TAG = "[ReapClipBaker]";
        private const string SOURCE = ActivityClipBuilder.FOLDER + "/Sources/harvesting.fbx";
        private const string CLIP = ActivityClipBuilder.FOLDER + "/work reap scythe.anim";
        private const string MODEL = "Assets/_Game/Art/Environment/Camp/models/quest props/ScytheHeld.fbx";
        private const string TOOL = "Assets/_Game/Prefabs/World/Tools/Tool_Scythe.prefab";
        private const string BODY = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
        private const string CATALOG = "Assets/_Game/Data/Config/NpcActivityCatalog.asset";
        private const float FPS = 30f;

        // --- The stroke (seconds, metres, degrees; the mower stands at the origin and looks along +Z) ---
        public static float CutSeconds = 1.0f, BackSeconds = 1.4f;
        public static float SourceFrom = 0.37f, SourceTo = 0.57f;  // the source's stroke: hands right → hands left
        public static float SwingRight = 24f, SwingLeft = -42f;    // the scythe's turn round the mower
        public static float HeelRadius = 1.42f, HeelAngle = 20f;    // the blade's heel in the middle of the stroke
        public static float SnathYaw = 37f;                        // the snath points this far right of straight ahead then
        public static float BladeHeight = 0.05f, BackLift = 0.10f;
        public static float Lean = 14f, HipLean = 15f, HipDrop = 0.13f, HipForward = 0.01f, Sway = 0.05f;
        /// <summary>build_quest_props.py HELD_SLOPE: the blade lies level when the snath comes down this steeply.</summary>
        private const float SLOPE = 50f;
        private const float GIRDLE = 16f;
        /// <summary>The middle of a closed fist, from the wrist: along the fingers, out of the palm.</summary>
        private static readonly Vector2 InFist = new Vector2(0.088f, 0.036f);

        // Points of the scythe in its mesh: -X down the snath to the blade, -Z toward the blade's tip, +Y up (ScytheHeld.fbx).
        private static readonly Vector3 Heel = new Vector3(-0.785f, 0.03f, 0f);
        private static readonly Vector3 LowerGrip = new Vector3(0.14f, 0.05f, 0.075f), UpperGrip = new Vector3(0.51f, 0.05f, 0.138f);
        private static readonly Vector3 GripOut = new Vector3(0.12f, 0.21f, 0.97f); // along both grips, away from the snath

        // What the last run measured: a stroke is good when both arms reach (under 1) and the left hand stays in front of the chest.
        public static float WorstRight, WorstLeft, Clear;
        public static bool MeasureOnly;

        [MenuItem("Tools/Characters/Bake Reaping Clip")]
        private static void BakeFromMenu()
        {
            try { GameLog.Info(TAG, Bake()); }
            catch (Exception exception) { GameLog.Error(TAG, exception.ToString()); }
        }

        private sealed class Limb
        {
            public Transform Upper, Lower, End, Girdle;
            public float Reach => Vector3.Distance(Upper.position, Lower.position) + Vector3.Distance(Lower.position, End.position);
        }

        /// <summary>Returns the measured reach of both arms; throws on a missing asset.</summary>
        public static string Bake()
        {
            AnimationClip source = ImportSource();
            var prefab = Load<GameObject>(BODY);
            GameObject body = Object.Instantiate(prefab.GetComponentInChildren<Animator>(true).gameObject);
            body.hideFlags = HideFlags.HideAndDontSave;
            HumanPoseHandler handler = null;
            try
            {
                body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (MonoBehaviour behaviour in body.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                var animator = body.GetComponent<Animator>();
                handler = new HumanPoseHandler(animator.avatar, animator.GetBoneTransform(HumanBodyBones.Hips).parent);
                Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);
                Limb Of(HumanBodyBones a, HumanBodyBones b, HumanBodyBones c) => new Limb { Upper = Bone(a), Lower = Bone(b), End = Bone(c) };
                Limb rightArm = Of(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
                Limb leftArm = Of(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                rightArm.Girdle = Bone(HumanBodyBones.RightShoulder);
                leftArm.Girdle = Bone(HumanBodyBones.LeftShoulder);
                Limb leftLeg = Of(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
                Limb rightLeg = Of(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
                Transform hips = Bone(HumanBodyBones.Hips), spine = Bone(HumanBodyBones.Spine);
                Transform socket = body.GetComponentsInChildren<Transform>(true).First(t => t.name == "WeaponSocket");

                source.SampleAnimation(body, 0.2f);
                Vector3 leftFoot = leftLeg.End.position, rightFoot = rightLeg.End.position;
                Quaternion leftFootTurn = leftLeg.End.rotation, rightFootTurn = rightLeg.End.rotation;
                float hipHeight = hips.position.y;
                Basis right = HandBasis(animator, true), left = HandBasis(animator, false);
                // The third axis is the palm's side on the right hand and the back's on the left.
                Vector3 rightPoint = new Vector3(InFist.x, 0f, InFist.y), leftPoint = new Vector3(InFist.x, 0f, -InFist.y);
                Quaternion rightBasisToBone = Quaternion.Inverse(right.Rotation) * rightArm.End.rotation;
                Quaternion leftBasisToBone = Quaternion.Inverse(left.Rotation) * leftArm.End.rotation;

                float duration = CutSeconds + BackSeconds;
                int frames = Mathf.RoundToInt(duration * FPS);
                var curves = new SortedDictionary<string, float[]>();
                void Put(string name, int frame, float value)
                {
                    if (!curves.TryGetValue(name, out float[] values)) curves[name] = values = new float[frames + 1];
                    values[frame] = value;
                }

                // The right hand's place on the scythe is fixed (the tool hangs on its socket): taken in the middle of the cut. The
                // left one turns about its grip as the arm asks.
                Pose InScythe(Limb arm, Vector3 grip, Vector3 thumbward, Vector3 point, Quaternion toBone, Pose scythe)
                {
                    Vector3 gripWorld = scythe.position + scythe.rotation * grip;
                    Vector3 thumb = scythe.rotation * thumbward;
                    Vector3 along = Vector3.ProjectOnPlane(gripWorld - arm.Upper.position, thumb).normalized; // fingers follow the arm
                    Quaternion basis = new Basis(along, thumb).Rotation;
                    return new Pose(gripWorld - basis * point, basis * toBone);
                }

                void ShowBody(float s, float turn)
                {
                    source.SampleAnimation(body, Mathf.Lerp(SourceFrom, SourceTo, s));
                    hips.position = new Vector3(Mathf.Lerp(Sway, -Sway, s), hipHeight - HipDrop, HipForward);
                    Vector3 across = Quaternion.Euler(0f, turn, 0f) * Vector3.right;
                    hips.rotation = Quaternion.AngleAxis(HipLean, across) * hips.rotation;
                    spine.rotation = Quaternion.AngleAxis(Lean, across) * spine.rotation;
                    Solve(leftLeg, leftFoot, leftFootTurn, body.transform.forward * 0.9f - body.transform.right * 0.3f);
                    Solve(rightLeg, rightFoot, rightFootTurn, body.transform.forward * 0.9f + body.transform.right * 0.3f);
                }

                Pose middle = Scythe(0f, BladeHeight);
                ShowBody(0.5f, 0f);
                Pose hold = InScythe(rightArm, LowerGrip, -GripOut.normalized, rightPoint, rightBasisToBone, middle);
                // The tool hangs on the socket, a child of the hand: where the scythe is, seen from there.
                Quaternion handToScythe = Quaternion.Inverse(hold.rotation) * middle.rotation;
                Vector3 scytheInHand = Quaternion.Inverse(hold.rotation) * (middle.position - hold.position);
                Quaternion socketInHand = Quaternion.Inverse(rightArm.End.rotation) * socket.rotation;
                Vector3 socketAtHand = Quaternion.Inverse(rightArm.End.rotation) * (socket.position - rightArm.End.position);
                var tool = new Pose(Quaternion.Inverse(socketInHand) * (scytheInHand - socketAtHand), Quaternion.Inverse(socketInHand) * handToScythe);
                Pose handInScythe = new Pose(Quaternion.Inverse(middle.rotation) * (hold.position - middle.position), Quaternion.Inverse(middle.rotation) * hold.rotation);

                var pose = new HumanPose();
                float worstRight = 0f, worstLeft = 0f, clear = float.MaxValue;
                Quaternion lastTurn = Quaternion.identity;
                for (int frame = 0; frame <= frames; frame++)
                {
                    float time = (frame % frames) / FPS;
                    bool cutting = time < CutSeconds;
                    float phase = cutting ? time / CutSeconds : (time - CutSeconds) / BackSeconds;
                    float s = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI);
                    float lift = cutting ? 0f : BackLift * Mathf.Sin(phase * Mathf.PI);
                    if (!cutting) s = 1f - s;
                    float turn = Mathf.Lerp(SwingRight, SwingLeft, s);
                    ShowBody(s, turn);
                    Pose scythe = Scythe(turn, BladeHeight + lift);
                    Vector3 rightWrist = scythe.position + scythe.rotation * handInScythe.position;
                    Stretch(rightArm, rightWrist);
                    worstRight = Mathf.Max(worstRight, Vector3.Distance(rightWrist, rightArm.Upper.position) / rightArm.Reach);
                    Solve(rightArm, rightWrist, scythe.rotation * handInScythe.rotation, new Vector3(0.7f, -0.3f, -0.6f));
                    Pose leftHand = InScythe(leftArm, UpperGrip, GripOut.normalized, leftPoint, leftBasisToBone, scythe);
                    // In front of the chest, not in it.
                    Vector3 chest = (leftArm.Upper.position + rightArm.Upper.position) * 0.5f;
                    Vector3 ahead = Vector3.Cross(rightArm.Upper.position - leftArm.Upper.position, Vector3.up).normalized;
                    clear = Mathf.Min(clear, Vector3.Dot(leftHand.position - chest, ahead));
                    worstLeft = Mathf.Max(worstLeft, Vector3.Distance(leftHand.position, leftArm.Upper.position) / leftArm.Reach);
                    Solve(leftArm, leftHand.position, leftHand.rotation, new Vector3(-0.7f, -0.8f, 0f));

                    handler.GetHumanPose(ref pose);
                    HandPoseBuilder.ApplyToMuscles(HandPose.OneHandGrip, true, pose.muscles);
                    HandPoseBuilder.ApplyToMuscles(HandPose.OneHandGrip, false, pose.muscles);
                    for (int m = 0; m < pose.muscles.Length; m++) Put(CurveName(HumanTrait.MuscleName[m]), frame, pose.muscles[m]);
                    Quaternion q = pose.bodyRotation;
                    if (frame > 0 && Quaternion.Dot(lastTurn, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    lastTurn = q;
                    Put("RootT.x", frame, pose.bodyPosition.x); Put("RootT.y", frame, pose.bodyPosition.y); Put("RootT.z", frame, pose.bodyPosition.z);
                    Put("RootQ.x", frame, q.x); Put("RootQ.y", frame, q.y); Put("RootQ.z", frame, q.z); Put("RootQ.w", frame, q.w);
                }
                (WorstRight, WorstLeft, Clear) = (worstRight, worstLeft, clear);
                if (MeasureOnly) return null;
                SaveClip(curves);
                GameObject prop = SaveTool(tool);
                SaveEntry(prop);
                AssetDatabase.SaveAssets();
                return $"baked {CLIP} ({duration:F1} s), arms at most {worstRight:P0} (right) and {worstLeft:P0} (left) of their reach, left wrist {clear:F2} m ahead of the shoulders";
            }
            finally
            {
                handler?.Dispose();
                Object.DestroyImmediate(body);
            }
        }

        // Where the scythe's mesh is, turned round the mower: the blade level, its tip to his left.
        private static Pose Scythe(float turn, float bladeHeight)
        {
            Quaternion yaw = Quaternion.Euler(0f, turn, 0f);
            Vector3 outward = yaw * Quaternion.Euler(0f, SnathYaw, 0f) * Vector3.forward;
            float c = Mathf.Cos(SLOPE * Mathf.Deg2Rad), s = Mathf.Sin(SLOPE * Mathf.Deg2Rad);
            Vector3 rightward = Vector3.Cross(Vector3.up, outward), up = s * outward + c * Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(rightward, up);
            Vector3 heel = yaw * Quaternion.Euler(0f, HeelAngle, 0f) * Vector3.forward * HeelRadius + Vector3.up * bladeHeight;
            return new Pose(heel - rotation * Heel, rotation);
        }

        // x = along the fingers, y = toward the thumb, z = Cross(x, y): the palm's side on the right hand, the back's on the left.
        private readonly struct Basis
        {
            public readonly Quaternion Rotation;
            public Basis(Vector3 fingers, Vector3 thumb)
            {
                Vector3 third = Vector3.Cross(fingers, thumb).normalized;
                Rotation = Quaternion.LookRotation(third, Vector3.Cross(third, fingers));
            }
            public Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(Rotation) * world;
        }

        private static Basis HandBasis(Animator animator, bool right)
        {
            Vector3 At(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
            Vector3 hand = At(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            Vector3 middle = At(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
            Vector3 index = At(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
            Vector3 little = At(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
            return new Basis((middle - hand).normalized, (index - little).normalized);
        }

        // The shoulder girdle follows a far reach, up to GIRDLE degrees.
        private static void Stretch(Limb arm, Vector3 target)
        {
            Vector3 now = arm.Upper.position - arm.Girdle.position, wanted = target - arm.Girdle.position;
            Quaternion turn = Quaternion.FromToRotation(now, wanted);
            arm.Girdle.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, GIRDLE) * arm.Girdle.rotation;
        }

        // Two-bone reach: the joint bends toward hint; a target out of reach leaves the limb straight.
        private static void Solve(Limb limb, Vector3 target, Quaternion endRotation, Vector3 hint)
        {
            float a = Vector3.Distance(limb.Upper.position, limb.Lower.position), b = Vector3.Distance(limb.Lower.position, limb.End.position);
            Vector3 root = limb.Upper.position, to = target - root;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.001f, (a + b) * 0.999f);
            Vector3 along = to.normalized, side = Vector3.ProjectOnPlane(hint, along).normalized;
            float x = (a * a - b * b + d * d) / (2f * d);
            Vector3 joint = root + along * x + side * Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            // Keep the joint's hinge with the bend: turn the old bend plane onto the new one.
            Vector3 oldUp = (limb.Lower.position - root).normalized, oldLow = (limb.End.position - limb.Lower.position).normalized;
            Vector3 newUp = (joint - root).normalized, newLow = (root + along * d - joint).normalized;
            Vector3 oldHinge = Vector3.Cross(oldUp, oldLow), newHinge = Vector3.Cross(newUp, newLow);
            Quaternion lower = limb.Lower.rotation;
            if (oldHinge.sqrMagnitude > 1e-6f && newHinge.sqrMagnitude > 1e-6f)
            {
                limb.Upper.rotation = Quaternion.LookRotation(newUp, newHinge) * Quaternion.Inverse(Quaternion.LookRotation(oldUp, oldHinge)) * limb.Upper.rotation;
                limb.Lower.rotation = Quaternion.LookRotation(newLow, newHinge) * Quaternion.Inverse(Quaternion.LookRotation(oldLow, oldHinge)) * lower;
            }
            else
            {
                limb.Upper.rotation = Quaternion.FromToRotation(oldUp, newUp) * limb.Upper.rotation;
                limb.Lower.rotation = Quaternion.FromToRotation(limb.End.position - limb.Lower.position, newLow) * limb.Lower.rotation;
            }
            limb.End.rotation = endRotation;
        }

        // HumanTrait's "Left Index 1 Stretched" is "LeftHand.Index.1 Stretched" in a clip; the body's muscles keep their name.
        internal static string CurveName(string muscle)
        {
            foreach (string finger in HandPoseBuilder.Fingers)
                foreach (string side in new[] { "Left", "Right" })
                {
                    string prefix = $"{side} {finger} ";
                    if (muscle.StartsWith(prefix)) return HandPoseBuilder.Muscle(side == "Left", finger, muscle.Substring(prefix.Length));
                }
            return muscle;
        }

        private static void SaveClip(SortedDictionary<string, float[]> curves)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(CLIP);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, CLIP);
            }
            clip.ClearCurves();
            clip.frameRate = FPS;
            foreach (KeyValuePair<string, float[]> pair in curves)
            {
                float[] v = pair.Value;
                int last = v.Length - 1;
                var keys = new Keyframe[v.Length];
                for (int i = 0; i <= last; i++)
                {
                    float slope = (v[i == last ? 1 : i + 1] - v[i == 0 ? last - 1 : i - 1]) * FPS * 0.5f; // round the loop's seam
                    keys[i] = new Keyframe(i / FPS, v[i], slope, slope);
                }
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key), new AnimationCurve(keys));
            }
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        private static GameObject SaveTool(Pose inSocket)
        {
            var root = new GameObject("Tool_Scythe");
            try
            {
                var drawn = new GameObject("Drawn").transform;
                drawn.SetParent(root.transform, false);
                drawn.SetLocalPositionAndRotation(inSocket.position, inSocket.rotation);
                MeshRenderer model = Load<GameObject>(MODEL).GetComponentInChildren<MeshRenderer>();
                var mesh = new GameObject("Mesh");
                mesh.transform.SetParent(drawn, false);
                mesh.AddComponent<MeshFilter>().sharedMesh = model.GetComponent<MeshFilter>().sharedMesh;
                mesh.AddComponent<MeshRenderer>().sharedMaterials = model.sharedMaterials;
                return PrefabUtility.SaveAsPrefabAsset(root, TOOL);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void SaveEntry(GameObject prop)
        {
            var catalog = Load<NpcActivityCatalogSO>(CATALOG);
            if (!catalog.TryGetWork(NpcWorkKind.Reap, out NpcActivityCatalogSO.WorkEntry entry))
            {
                entry = new NpcActivityCatalogSO.WorkEntry { kind = NpcWorkKind.Reap };
                catalog.work = catalog.work.Append(entry).ToArray();
            }
            entry.stateName = NpcActivityCatalogSO.STATE_PREFIX + "work reap scythe";
            entry.heldProp = prop;
            entry.grip = HandPose.OneHandGrip;
            entry.clipFingers = true;
            EditorUtility.SetDirty(catalog);
        }

        private static AnimationClip ImportSource()
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(DialogueGestureBuilder.AVATAR_PATH).OfType<Avatar>().First();
            DialogueGestureBuilder.ConfigureImport(SOURCE, "harvesting", avatar);
            return DialogueGestureBuilder.LoadClip(SOURCE);
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"nothing at {path}");
    }
}
