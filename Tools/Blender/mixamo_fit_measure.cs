// Unity MCP execute_code body (edit mode): a one-handed clip on the Player rig, sampled twice - Foot IK on and off
// (spec-sword-combo-mocap-fit). Metres, world axes with the player at the origin facing +Z. With Foot IK on the feet
// land where the source clip has them (what Tools/Blender/mixamo_motion_fit.py fits); off, the Humanoid retarget moves
// them (this pack: a stance 14 cm shorter, a planted foot wandering 5-9 cm).
// Columns: t | root x z | hips x y z | LFoot x y z | RFoot x y z | (IK on only) blade tip relative to the root, speed.
// Events: time the hit window on the tip speed peak and on the tip passing in front (tip z > 0.8).
string dir = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";
string file = "sword cut fit.fbx";
int stride = 2;            // frames (30 fps) between rows
float bladeLength = 0.9f;  // grip to tip
var arch = AssetDatabase.LoadAssetAtPath<Game.Inventory.WeaponArchetypeSO>("Assets/_Game/Data/Items/Weapons/Archetypes/Archetype_OneHandedSword.asset");
Quaternion dq = Quaternion.Euler(arch.drawnPose.localEulerAngles); Vector3 dp = arch.drawnPose.localPosition;
var sb = new System.Text.StringBuilder();
AnimationClip clip = null;
foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + file)) { var c = o as AnimationClip; if (c != null && !c.name.StartsWith("__preview")) clip = c; }
if (clip == null) return "no clip in " + dir + file;
sb.AppendLine(System.FormattableString.Invariant($"{clip.name} len {clip.length:F3}"));
foreach (var e in AnimationUtility.GetAnimationEvents(clip)) sb.AppendLine(System.FormattableString.Invariant($"  event {e.functionName} {e.time:F3}s"));
var rows = new System.Collections.Generic.List<string>[2];
for (int mode = 0; mode < 2; mode++) {
  rows[mode] = new System.Collections.Generic.List<string>();
  var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab"));
  go.hideFlags = HideFlags.HideAndDontSave;
  try {
    // Without the OnAnimatorMove owner the Animator applies the clip's root motion to the transform itself.
    var arm = go.GetComponent<Game.Player.ActionRootMotion>(); if (arm != null) UnityEngine.Object.DestroyImmediate(arm);
    var cc = go.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
    var anim = go.GetComponentInChildren<Animator>(); anim.fireEvents = false; anim.applyRootMotion = true;
    Transform socket = null; foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == "WeaponSocket") socket = t;
    if (socket == null) return "WeaponSocket missing";
    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    var graph = UnityEngine.Playables.PlayableGraph.Create("s");
    try {
      var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
      var p = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); p.SetApplyFootIK(mode == 1);
      UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, p);
      anim.feetPivotActive = 0f;
      int frames = Mathf.RoundToInt(clip.length * 30f);
      UnityEngine.Playables.PlayableExtensions.SetTime(p, 0.0); graph.Evaluate(0f);
      go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
      Vector3 prevTip = Vector3.zero;
      for (int f = 0; f <= frames; f++) {
        if (f > 0) graph.Evaluate(1f / 30f);
        Vector3 lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot).position, rf = anim.GetBoneTransform(HumanBodyBones.RightFoot).position;
        Vector3 r = go.transform.position, hips = anim.GetBoneTransform(HumanBodyBones.Hips).position;
        Vector3 tip = socket.TransformPoint(dp) + socket.rotation * dq * Vector3.up * bladeLength;
        float sp = f > 0 ? (tip - prevTip).magnitude * 30f : 0f; prevTip = tip;
        string s = System.FormattableString.Invariant($"{f / 30f:F2} | {r.x:F2} {r.z:F2} | {hips.x:F2} {hips.y:F2} {hips.z:F2} | {lf.x:F2} {lf.y:F2} {lf.z:F2} | {rf.x:F2} {rf.y:F2} {rf.z:F2}");
        if (mode == 1) s += System.FormattableString.Invariant($" | {tip.x - r.x:F2} {tip.y:F2} {tip.z - r.z:F2} {sp:F0} m/s");
        if (f % stride == 0 || f == frames) rows[mode].Add(s);
      }
    } finally { graph.Destroy(); }
  } finally { UnityEngine.Object.DestroyImmediate(go); }
}
sb.AppendLine("--- Foot IK on"); foreach (var s in rows[1]) sb.AppendLine(s);
sb.AppendLine("--- Foot IK off"); foreach (var s in rows[0]) sb.AppendLine(s);
return sb.ToString();
