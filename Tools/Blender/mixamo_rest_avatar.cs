// Unity MCP execute_code body (edit mode): give Mixamo "without skin" clips an avatar built on the file's real T-pose
// (spec-sword-drawn-animation-polish). Input: the tables written by Tools/Blender/mixamo_rest_pose.py.
// Per file: instantiate the model (its default pose is the clip's first frame), check that pose against Blender's
// (a mismatch skips the file), turn every bone to the rest pose, put the toes on the ground, and write the result as
// the importer's explicit skeleton with the human mapping the current avatar already has. Clips and events are kept.
// Afterwards run mixamo_feet_measure.cs: in stance both feet should show the same pitch, toes at or above the ground.
string dir = "Assets/_Game/Art/Characters/Humanoids/Animations/Combat/one handed/sword and shield/";
string tables = "D:/Temp/rest/"; // <out_dir> given to mixamo_rest_pose.py, with a trailing slash
string[] names = { "sword and shield run", "sword and shield run (2)", "sword and shield walk", "sword and shield walk (2)",
                   "sword and shield strafe", "sword and shield strafe (2)", "sword and shield strafe (3)", "sword and shield strafe (4)" };
var ci = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder();
var tool = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AvatarSetupTool"); // internal: GetSkeletonBones(Transform)
foreach (var n in names) {
  string file = n + ".fbx";
  var q = new System.Collections.Generic.Dictionary<string, Quaternion>();
  var posePos = new System.Collections.Generic.Dictionary<string, Vector3>();
  var restPos = new System.Collections.Generic.Dictionary<string, Vector3>();
  foreach (var line in System.IO.File.ReadAllLines(tables + n + ".txt")) {
    var p = line.Split('|'); if (p.Length < 4) continue;
    var a = p[1].Split(' '); var b = p[2].Split(' '); var c = p[3].Split(' ');
    q[p[0]] = new Quaternion(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci), float.Parse(a[3], ci));
    posePos[p[0]] = new Vector3(float.Parse(b[0], ci), float.Parse(b[1], ci), float.Parse(b[2], ci));
    restPos[p[0]] = new Vector3(float.Parse(c[0], ci), float.Parse(c[1], ci), float.Parse(c[2], ci));
  }
  Avatar av = null;
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + file)) if (o is Avatar a) av = a;
  if (av == null) { sb.AppendLine(n + ": no avatar - skipped"); continue; }
  var human = av.humanDescription.human;
  var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir + file));
  go.hideFlags = HideFlags.HideAndDontSave;
  try {
    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    var all = go.GetComponentsInChildren<Transform>(true); // parents before children
    float poseErr = 0f;
    foreach (var t in all) if (posePos.ContainsKey(t.name)) poseErr = Mathf.Max(poseErr, (t.position - posePos[t.name]).magnitude);
    // File units: this pack's figure is ~16 mm tall, so 0.00002 = 2 mm on the Player.
    if (poseErr > 0.00002f) { sb.AppendLine(System.FormattableString.Invariant($"{n}: default pose differs from Blender's first frame by {poseErr:F6} - skipped")); continue; }
    var target = new System.Collections.Generic.Dictionary<Transform, Quaternion>();
    foreach (var t in all) if (q.ContainsKey(t.name)) target[t] = q[t.name] * t.rotation; // all read before any bone moves
    float lift = -Mathf.Min(restPos["mixamorig:LeftToeBase"].y, restPos["mixamorig:RightToeBase"].y);
    foreach (var t in all) {
      if (!target.ContainsKey(t)) continue;
      t.rotation = target[t];
      if (t.name == "mixamorig:Hips") t.position = restPos[t.name] + Vector3.up * lift;
    }
    float worst = 0f;
    foreach (var t in all) if (restPos.ContainsKey(t.name)) worst = Mathf.Max(worst, (t.position - (restPos[t.name] + Vector3.up * lift)).magnitude);
    var skel = (SkeletonBone[])tool.GetMethod("GetSkeletonBones").Invoke(null, new object[] { go.transform });
    var imp = (ModelImporter)AssetImporter.GetAtPath(dir + file);
    var clips = imp.clipAnimations;
    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    var hd = imp.humanDescription; hd.human = human; hd.skeleton = skel; imp.humanDescription = hd;
    imp.clipAnimations = clips;
    imp.SaveAndReimport();
    bool ok = false; foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + file)) if (o is Avatar a2) ok = a2.isValid && a2.isHuman;
    sb.AppendLine(System.FormattableString.Invariant($"{n}: rest pose error {worst:F6}, human {human.Length}, skeleton {skel.Length}, avatar ok {ok}"));
  } finally { UnityEngine.Object.DestroyImmediate(go); }
}
return sb.ToString();
