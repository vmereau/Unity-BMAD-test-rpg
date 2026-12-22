using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Animations;
using Game.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Puts the climber's hands and feet on the ladder (spec-ladder-climb-contacts), for <see cref="ClimbClipBuilder"/>. Works
    /// on a run of poses with the travel of the body and a list of <see cref="Hold"/>s: while a limb holds, it is moved so
    /// that the palm is round the bar (or the sole on it) and stays there; between two holds the correction is eased from one to
    /// the next. Posed on the player's own rig, two-bone solve per limb, read back as humanoid muscles: every character
    /// shares that avatar, so the contacts are the same for all.
    /// </summary>
    internal sealed class ClimbContactBaker : IDisposable
    {
        internal enum Limb { LeftHand, RightHand, LeftFoot, RightFoot }
        internal enum Grip { Rung, Pole, Deck, Free }

        /// <summary>A limb on the ladder from one frame to another. <see cref="Height"/> is the bar's middle (hands) or the
        /// surface under the sole (feet), in metres above where the body's root was at frame 0.</summary>
        internal struct Hold
        {
            public Limb Limb;
            public int From, To;
            public float Height;
            public Grip Grip;
            public Hold(Limb limb, int from, int to, float height, Grip grip) { Limb = limb; From = from; To = to; Height = height; Grip = grip; }
        }

        private const string PREFAB = "Assets/_Game/Prefabs/Player/Player.prefab";
        private const string STAND = "Assets/_Game/Art/Characters/Humanoids/Animations/Idle.fbx";
        // Where along a rung each limb goes, metres from the middle: inside the stringers, hands a shoulder apart.
        private const float HAND_X = 0.13f, FOOT_X = 0.15f, POLE_X = 0.3f;

        private readonly GameObject _instance;
        private readonly Animator _animator;
        private readonly HumanPoseHandler _handler;
        private readonly Transform[][] _chains = new Transform[4][];
        private readonly Vector3[] _ankleSole = new Vector3[2], _toeSole = new Vector3[2]; // on the sole, in the foot bone's space
        private readonly float _bodyDistance;
        private HumanPose _pose;

        public ClimbContactBaker(float bodyDistance)
        {
            _bodyDistance = bodyDistance;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB) ?? throw new InvalidOperationException($"nothing at {PREFAB}");
            _instance = Object.Instantiate(prefab);
            _instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                foreach (MonoBehaviour behaviour in _instance.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                if (_instance.TryGetComponent(out CharacterController controller)) controller.enabled = false;
                _instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                _animator = _instance.GetComponentInChildren<Animator>();
                _animator.applyRootMotion = false;
                _animator.fireEvents = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Chain(Limb.LeftHand, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                Chain(Limb.RightHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
                Chain(Limb.LeftFoot, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
                Chain(Limb.RightFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
                // On the skeleton's own parent: given the player's root, one level up, the handler finds no bone and says nothing.
                _handler = new HumanPoseHandler(_animator.avatar, _animator.GetBoneTransform(HumanBodyBones.Hips).parent);

                // The soles, from a standing pose: what lies on the floor under the ankle and under the toes.
                SampleClip(ClimbClipBuilder.LoadClip(STAND), 0f, true);
                for (int side = 0; side < 2; side++)
                {
                    Transform foot = _chains[2 + side][2], toes = Toes(side);
                    _ankleSole[side] = foot.InverseTransformPoint(new Vector3(foot.position.x, 0f, foot.position.z));
                    _toeSole[side] = foot.InverseTransformPoint(new Vector3(toes.position.x, 0f, toes.position.z));
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            _handler?.Dispose();
            if (_instance != null) Object.DestroyImmediate(_instance);
        }

        private void Chain(Limb limb, params HumanBodyBones[] bones) => _chains[(int)limb] = bones.Select(_animator.GetBoneTransform).ToArray();
        private Transform Toes(int side) => _animator.GetBoneTransform(side == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);

        // ---------------------------------------------------------------------------------- poses

        private void SampleClip(AnimationClip clip, float time, bool footIK)
        {
            PlayableGraph graph = PlayableGraph.Create("ClimbContactBaker");
            try
            {
                var output = AnimationPlayableOutput.Create(graph, "out", _animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(footIK);
                playable.SetTime(time);
                output.SetSourcePlayable(playable);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                graph.Evaluate(0f);
            }
            finally { graph.Destroy(); }
        }

        // Fingers closed as the hand layers show them while climbing, so the hollow of the fist can be measured.
        private void CloseHands()
        {
            _handler.GetHumanPose(ref _pose);
            HandPoseBuilder.ApplyToMuscles(HandPose.Fist, true, _pose.muscles);
            HandPoseBuilder.ApplyToMuscles(HandPose.Fist, false, _pose.muscles);
            _handler.SetHumanPose(ref _pose);
        }

        private void Show(Dictionary<string, float[]> run, int frame)
        {
            _handler.GetHumanPose(ref _pose); // sizes the muscle array
            float At(string property) => run[property][frame];
            _pose.bodyPosition = new Vector3(At("RootT.x"), At("RootT.y"), At("RootT.z"));
            _pose.bodyRotation = new Quaternion(At("RootQ.x"), At("RootQ.y"), At("RootQ.z"), At("RootQ.w")).normalized;
            for (int m = 0; m < _pose.muscles.Length; m++)
                _pose.muscles[m] = run.TryGetValue(HumanTrait.MuscleName[m], out float[] values) ? values[frame] : 0f;
            HandPoseBuilder.ApplyToMuscles(HandPose.Fist, true, _pose.muscles);
            HandPoseBuilder.ApplyToMuscles(HandPose.Fist, false, _pose.muscles);
            _handler.SetHumanPose(ref _pose);
        }

        // The whole pose goes back, not only the limbs: the body's position is its centre of mass, which moved with them.
        private void Store(Dictionary<string, float[]> run, int frame)
        {
            _handler.GetHumanPose(ref _pose);
            for (int m = 0; m < _pose.muscles.Length; m++)
                if (run.TryGetValue(HumanTrait.MuscleName[m], out float[] values)) values[frame] = _pose.muscles[m];
            (run["RootT.x"][frame], run["RootT.y"][frame], run["RootT.z"][frame]) = (_pose.bodyPosition.x, _pose.bodyPosition.y, _pose.bodyPosition.z);
            Quaternion q = _pose.bodyRotation;
            if (frame > 0 && run["RootQ.x"][frame - 1] * q.x + run["RootQ.y"][frame - 1] * q.y
                + run["RootQ.z"][frame - 1] * q.z + run["RootQ.w"][frame - 1] * q.w < 0f)
                q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            (run["RootQ.x"][frame], run["RootQ.y"][frame], run["RootQ.z"][frame], run["RootQ.w"][frame]) = (q.x, q.y, q.z, q.w);
        }

        // ---------------------------------------------------------------------------------- contacts

        private static bool IsHand(Limb limb) => limb <= Limb.RightHand;
        private static float Side(Limb limb) => limb == Limb.LeftHand || limb == Limb.LeftFoot ? -1f : 1f;

        private static readonly HumanBodyBones[] LeftFingers = Fingers(HumanBodyBones.LeftIndexProximal);
        private static readonly HumanBodyBones[] RightFingers = Fingers(HumanBodyBones.RightIndexProximal);
        // Index, middle, ring and little, three bones each: they follow one another in the enum.
        private static HumanBodyBones[] Fingers(HumanBodyBones first) => Enumerable.Range(0, 12).Select(i => first + i).ToArray();

        /// <summary>Middle of the closed fist, where a bar goes through.</summary>
        private Vector3 GripPoint(Limb limb)
        {
            Vector3 sum = Vector3.zero;
            foreach (HumanBodyBones bone in limb == Limb.LeftHand ? LeftFingers : RightFingers) sum += _animator.GetBoneTransform(bone).position;
            return sum / 12f;
        }

        /// <summary>Along the knuckles, little finger to index: the way a held bar runs.</summary>
        private Vector3 Knuckles(Limb limb)
        {
            HumanBodyBones[] fingers = limb == Limb.LeftHand ? LeftFingers : RightFingers;
            return (_animator.GetBoneTransform(fingers[0]).position - _animator.GetBoneTransform(fingers[9]).position).normalized;
        }

        /// <summary>The point of the sole over the rungs' plane, or in the middle of the foot on a deck.</summary>
        private Vector3 SolePoint(Limb limb, float planeZ, bool onDeck)
        {
            int side = limb == Limb.LeftFoot ? 0 : 1;
            Transform foot = _chains[(int)limb][2];
            Vector3 heel = foot.TransformPoint(_ankleSole[side]), toe = foot.TransformPoint(_toeSole[side]);
            float t = onDeck || Mathf.Abs(toe.z - heel.z) < 0.01f ? 0.5f : Mathf.Clamp((planeZ - heel.z) / (toe.z - heel.z), 0f, 1.3f);
            return Vector3.LerpUnclamped(heel, toe, t);
        }

        private static Vector3 BarAxis(Limb limb, Grip grip) => grip == Grip.Pole ? Vector3.up : Vector3.right * -Side(limb);

        // How far the end bone has to move for this hold, in the pose shown.
        private Vector3 Correction(Hold hold, Vector3 root, float deckZ)
        {
            Transform end = _chains[(int)hold.Limb][2];
            float planeZ = _bodyDistance - root.z;
            if (IsHand(hold.Limb))
            {
                Quaternion align = Quaternion.FromToRotation(Knuckles(hold.Limb), BarAxis(hold.Limb, hold.Grip));
                Vector3 grip = end.position + align * (GripPoint(hold.Limb) - end.position);
                float x = Side(hold.Limb) * (hold.Grip == Grip.Pole ? POLE_X : HAND_X);
                return new Vector3(x, hold.Height - root.y, planeZ) - grip;
            }
            bool onDeck = hold.Grip == Grip.Deck;
            Vector3 sole = SolePoint(hold.Limb, planeZ, onDeck);
            return new Vector3(Side(hold.Limb) * FOOT_X - sole.x, hold.Height - root.y - sole.y, deckZ - root.z - end.position.z);
        }

        /// <summary>
        /// Moves the limbs of every frame onto their holds. <paramref name="root"/> is where the body's root is at a frame.
        /// Before a limb's first hold and after its last the pose is left alone or keeps that hold's correction: give it a
        /// <see cref="Grip.Free"/> hold to let go of it.
        /// </summary>
        public void Bake(Dictionary<string, float[]> run, Func<int, Vector3> root, IReadOnlyList<Hold> holds)
        {
            int count = run["RootT.x"].Length;
            var byLimb = new List<Hold>[4];
            for (int limb = 0; limb < 4; limb++)
                byLimb[limb] = holds.Where(h => (int)h.Limb == limb && h.To >= 0 && h.From < count).OrderBy(h => h.From).ToList();

            // First pass: where each planted foot stands, front to back (its mean over the hold), and each hold's correction at
            // its first and last frame.
            var feetZ = new Dictionary<Hold, (float sum, int n)>();
            for (int f = 0; f < count; f++)
            {
                Show(run, f);
                for (int limb = 2; limb < 4; limb++)
                    foreach (Hold hold in byLimb[limb])
                    {
                        if (f < hold.From || f > hold.To) continue;
                        feetZ.TryGetValue(hold, out (float sum, int n) z);
                        feetZ[hold] = (z.sum + _chains[limb][2].position.z + root(f).z, z.n + 1);
                    }
            }
            float DeckZ(Hold hold) => feetZ.TryGetValue(hold, out (float sum, int n) z) ? z.sum / z.n : 0f;
            Vector3 CorrectionAt(Hold hold, int frame)
            {
                if (hold.Grip == Grip.Free) return Vector3.zero;
                Show(run, frame);
                return Correction(hold, root(frame), DeckZ(hold));
            }
            var edges = new Dictionary<Hold, (Vector3 first, Vector3 last)>();
            foreach (Hold hold in byLimb.SelectMany(h => h))
                edges[hold] = (CorrectionAt(hold, Mathf.Clamp(hold.From, 0, count - 1)), CorrectionAt(hold, Mathf.Clamp(hold.To, 0, count - 1)));

            // Second pass, on a copy: the first frames' new poses must not feed the later ones.
            var baked = run.ToDictionary(e => e.Key, e => (float[])e.Value.Clone());
            for (int f = 0; f < count; f++)
            {
                Show(run, f);
                var targets = new (Vector3 position, Quaternion rotation)[4];
                for (int limb = 0; limb < 4; limb++)
                {
                    Transform end = _chains[limb][2];
                    targets[limb] = (end.position, end.rotation);
                    List<Hold> own = byLimb[limb];
                    if (own.Count == 0) continue;
                    int next = own.FindIndex(h => h.To >= f);
                    Hold after = next < 0 ? own[own.Count - 1] : own[next];
                    bool holding = next >= 0 && f >= after.From;
                    Vector3 move;
                    Quaternion turn = Turn(after);
                    if (holding) move = after.Grip == Grip.Free ? Vector3.zero : Correction(after, root(f), DeckZ(after));
                    else if (next < 0) move = edges[after].last;
                    else if (next == 0) move = edges[after].first;
                    else
                    {
                        Hold before = own[next - 1];
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(before.To, after.From, f));
                        move = Vector3.Lerp(edges[before].last, edges[after].first, t);
                        turn = Quaternion.Slerp(Turn(before), turn, t);
                    }
                    targets[limb] = (end.position + move, turn * end.rotation);

                    Quaternion Turn(Hold hold) => !IsHand(hold.Limb) || hold.Grip == Grip.Free
                        ? Quaternion.identity : Quaternion.FromToRotation(Knuckles(hold.Limb), BarAxis(hold.Limb, hold.Grip));
                }
                for (int limb = 0; limb < 4; limb++) Reach(_chains[limb], targets[limb].position, targets[limb].rotation);
                Store(baked, f);
            }
            foreach (string key in run.Keys.ToList()) run[key] = baked[key];
        }

        // Two bones reaching for a point, the elbow or knee staying on its side.
        private static void Reach(Transform[] chain, Vector3 target, Quaternion rotation)
        {
            Transform upper = chain[0], lower = chain[1], end = chain[2];
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, end.position);
            Vector3 to = target - upper.position;
            float reach = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.002f);
            Vector3 direction = to.normalized;

            // The bend stays in the plane it was in, carried along by the turn of the whole limb.
            Vector3 was = (end.position - upper.position).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(lower.position - upper.position, was);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(lower.right, was);
            bend = Vector3.ProjectOnPlane(Quaternion.FromToRotation(was, direction) * bend, direction).normalized;

            float along = (a * a - b * b + reach * reach) / (2f * reach);
            Vector3 joint = upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, joint - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, upper.position + direction * reach - lower.position) * lower.rotation;
            end.rotation = rotation;
        }

        // ---------------------------------------------------------------------------------- measuring

        internal struct Error
        {
            public float Contact, Slide;
            public string Where;
        }

        /// <summary>
        /// Plays a finished clip and returns, per limb, its worst distance from the bar or surface while it holds, and how far
        /// it slides along it. <paramref name="offset"/> is the run's frame the clip starts at. Four samples a frame.
        /// </summary>
        public Dictionary<Limb, Error> Measure(AnimationClip clip, int offset, Func<float, Vector3> root, IReadOnlyList<Hold> holds, StringBuilder report = null)
        {
            var errors = new Dictionary<Limb, Error>();
            int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
            foreach (Hold hold in holds)
            {
                if (hold.Grip == Grip.Free) continue;
                int from = Mathf.Max(hold.From, offset), to = Mathf.Min(hold.To, offset + frames);
                if (to <= from) continue;
                float worst = 0f, at = 0f, low = float.MaxValue, high = float.MinValue;
                for (int i = 0; i <= (to - from) * 4; i++)
                {
                    float frame = from + i * 0.25f;
                    SampleClip(clip, Mathf.Min((frame - offset) / clip.frameRate, clip.length - 0.0001f), false); // the very end wraps to the start
                    CloseHands();
                    Vector3 body = root(frame);
                    float planeZ = _bodyDistance - body.z, error, along;
                    if (IsHand(hold.Limb))
                    {
                        Vector3 off = GripPoint(hold.Limb) - new Vector3(Side(hold.Limb) * POLE_X, hold.Height - body.y, planeZ);
                        bool pole = hold.Grip == Grip.Pole;
                        error = pole ? new Vector2(off.x, off.z).magnitude : new Vector2(off.y, off.z).magnitude;
                        along = pole ? off.y : off.x;
                    }
                    else
                    {
                        error = Mathf.Abs(SolePoint(hold.Limb, planeZ, hold.Grip == Grip.Deck).y - (hold.Height - body.y));
                        along = _chains[(int)hold.Limb][2].position.z + body.z;
                    }
                    if (error > worst) { worst = error; at = frame - offset; }
                    low = Mathf.Min(low, along);
                    high = Mathf.Max(high, along);
                }
                report?.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0,-9} {1,-4} frames {2}-{3}: off {4:F3} (frame {5:F1}), slides {6:F3}",
                    hold.Limb, hold.Grip, from - offset, to - offset, worst, at, high - low));
                errors.TryGetValue(hold.Limb, out Error old);
                errors[hold.Limb] = new Error
                {
                    Contact = Mathf.Max(old.Contact, worst), Slide = Mathf.Max(old.Slide, high - low),
                    Where = worst > old.Contact || old.Where == null ? $"{hold.Grip} at frame {at:F1}" : old.Where
                };
            }
            return errors;
        }

        /// <summary>Largest jump of a hand, foot or the hips between two moments of two clips.</summary>
        public float Jump(AnimationClip a, float timeA, AnimationClip b, float timeB, Vector3 shift)
        {
            Transform[] bones = { _chains[0][2], _chains[1][2], _chains[2][2], _chains[3][2], _animator.GetBoneTransform(HumanBodyBones.Hips) };
            SampleClip(a, timeA, false);
            Vector3[] first = bones.Select(t => t.position).ToArray();
            SampleClip(b, timeB, false);
            return bones.Select((t, i) => Vector3.Distance(first[i], t.position + shift)).Max();
        }
    }
}
