// Unity MCP execute_code body (edit mode): how each foot stands in a clip, on the Player rig with Foot IK on
// (spec-sword-drawn-animation-polish). One row per clip, averaged over the frames where the foot is within 3 cm of its
// lowest height: yaw of the foot against the hips (degrees, + = toes out), pitch of ankle -> toes (a foot flat on the
// ground reads about -30 on this rig) and the toe height (below 0 = in the ground). Left and right should read alike
// in a forward clip; a foot with its own pitch or sunk toes points at an avatar built on a bad T-pose
// (mixamo_rest_pose.py + mixamo_rest_avatar.cs). Strafes and backward clips keep some yaw difference of their own.
string dir = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";
string[] files = { "sword and shield run.fbx", "sword and shield run (2).fbx", "sword and shield walk.fbx", "sword and shield walk (2).fbx",
                   "sword and shield strafe.fbx", "sword and shield strafe (2).fbx", "sword and shield strafe (3).fbx", "sword and shield strafe (4).fbx",
                   "sword and shield idle (4).fbx", "sword and shield block idle.fbx" };
var sb = new System.Text.StringBuilder();
sb.AppendLine("clip | L stance: yaw pitch toe-y | R stance: yaw pitch toe-y | hips yaw min..max");
var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab"));
go.hideFlags = HideFlags.HideAndDontSave;
try {
  var arm = go.GetComponent<Game.Player.ActionRootMotion>(); if (arm != null) UnityEngine.Object.DestroyImmediate(arm);
  var cc = go.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
  var anim = go.GetComponentInChildren<Animator>(); anim.fireEvents = false; anim.applyRootMotion = false;
  foreach (var file in files) {
    AnimationClip clip = null;
    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + file)) { var c = o as AnimationClip; if (c != null && !c.name.StartsWith("__preview")) clip = c; }
    if (clip == null) { sb.AppendLine(file + ": no clip"); continue; }
    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    var graph = UnityEngine.Playables.PlayableGraph.Create("feet");
    try {
      var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "o", anim);
      var p = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip); p.SetApplyFootIK(true);
      UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, p);
      int frames = Mathf.RoundToInt(clip.length * 30f);
      var fy = new float[2][]; var yaw = new float[2][]; var pitch = new float[2][]; var ty = new float[2][];
      for (int s = 0; s < 2; s++) { fy[s] = new float[frames + 1]; yaw[s] = new float[frames + 1]; pitch[s] = new float[frames + 1]; ty[s] = new float[frames + 1]; }
      float hmin = 999f, hmax = -999f;
      UnityEngine.Playables.PlayableExtensions.SetTime(p, 0.0); graph.Evaluate(0f);
      for (int f = 0; f <= frames; f++) {
        if (f > 0) graph.Evaluate(1f / 30f);
        float hy = Mathf.DeltaAngle(0f, anim.GetBoneTransform(HumanBodyBones.Hips).eulerAngles.y); hmin = Mathf.Min(hmin, hy); hmax = Mathf.Max(hmax, hy);
        for (int side = 0; side < 2; side++) {
          var ft = anim.GetBoneTransform(side == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
          var to = anim.GetBoneTransform(side == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position;
          Vector3 d = to - ft; Vector3 dl = Quaternion.Inverse(Quaternion.Euler(0f, hy, 0f)) * d;
          fy[side][f] = ft.y; ty[side][f] = to.y; pitch[side][f] = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
          float y = Mathf.Atan2(dl.x, dl.z) * Mathf.Rad2Deg; yaw[side][f] = side == 0 ? -y : y;
        }
      }
      string row = clip.name;
      for (int side = 0; side < 2; side++) {
        float min = 999f; foreach (var v in fy[side]) min = Mathf.Min(min, v);
        float sy = 0f, sp = 0f, st = 0f; int cnt = 0;
        for (int f = 0; f <= frames; f++) if (fy[side][f] <= min + 0.03f) { sy += yaw[side][f]; sp += pitch[side][f]; st += ty[side][f]; cnt++; }
        row += System.FormattableString.Invariant($" | {sy / cnt,4:F0} {sp / cnt,4:F0} {st / cnt,5:F2}");
      }
      sb.AppendLine(row + System.FormattableString.Invariant($" | {hmin:F0}..{hmax:F0}"));
    } finally { graph.Destroy(); }
  }
} finally { UnityEngine.Object.DestroyImmediate(go); }
return sb.ToString();
