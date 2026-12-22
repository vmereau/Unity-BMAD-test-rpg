using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>
    /// Gives a fitted outfit the base hero v2 hands (spec-base-body-regen). Outfit meshes come from Meshy with their
    /// own bare hands (fused or misplaced fingers), weighted to the old three-finger rig. The graft drops the outfit's
    /// hand skin past the cuff, appends the v2 body's hand as the last submesh (body material) from just inside the cuff,
    /// Bare-hand outfits only: "hand skin" is Hand + finger weight, so gloves or gauntlets past the wrist would be cut too.
    /// and returns the mesh in the v2 bone order and bind poses, so outfit hands bend exactly like the body's.
    /// </summary>
    public static class OutfitHandGraft
    {
        /// <summary>Hand + finger weight from which an outfit vertex counts as hand skin (the outfit skin masks use 0.3-0.6).</summary>
        private const float SkinWeight = .45f;
        /// <summary>Hand skin lies past this |x| (metres, rest pose); the wrist joint is at ~0.725.</summary>
        private const float HandMinX = .70f;
        /// <summary>The body hand starts this far inside the outfit's cut, tucked under the cuff.</summary>
        private const float Tuck = .008f;
        /// <summary>The most Hand weight a cuff keeps (as fit_company_worker.py, HAND_CLOTH_MAX).</summary>
        private const float ClothHandWeight = .30f;
        /// <summary>Length of the hand start that a tight sleeve narrows; the cuff covers it.</summary>
        private const float WristTaper = .045f;

        /// <summary>Material for submesh 1 (the grafted hands).</summary>
        public static Material HandMaterial => AssetDatabase.LoadAssetAtPath<Material>(BaseHeroV2Applier.MATERIAL)
            ?? throw new InvalidOperationException($"{BaseHeroV2Applier.MATERIAL} is missing: run Apply Base Hero V2 Body first.");

        /// <summary>
        /// <paramref name="outfit"/> is baked onto the old canonical rig (<paramref name="outfitBones"/> = its bone
        /// names, in bind-pose order). Returns a new mesh (caller owns it) and the v2 bone names it is bound to.
        /// <paramref name="isSkin"/> (a UV of the outfit's texture shows skin) also drops the flaps of the old hand that
        /// were weighted as cloth and are still joined to the cuff; <paramref name="wristScale"/> narrows the start of
        /// the new hand, inside the sleeve, for a sleeve too tight for it.
        /// </summary>
        public static Mesh Graft(Mesh outfit, IReadOnlyList<string> outfitBones, out string[] boneNames,
            Func<Vector2, bool> isSkin = null, float wristScale = 1f)
        {
            var v2 = AssetDatabase.LoadAssetAtPath<GameObject>(BaseHeroV2Applier.V2_FBX).GetComponentInChildren<SkinnedMeshRenderer>();
            var body = AssetDatabase.LoadAssetAtPath<Mesh>(BaseHeroV2Applier.BODY_ASSET);
            if (v2 == null || body == null) throw new InvalidOperationException("Run Apply Base Hero V2 Body first.");
            boneNames = Array.ConvertAll(v2.bones, b => b.name);
            var index = new Dictionary<string, int>();
            for (int i = 0; i < boneNames.Length; i++) index[boneNames[i]] = i;
            // base_hero_body_baked holds the old canonical body until the applier has run: grafting from it would mix
            // the old bone order into v2 names silently.
            if (body.bindposes.Length != boneNames.Length || !index.ContainsKey("mixamorig:LeftHandRing1"))
                throw new InvalidOperationException($"{BaseHeroV2Applier.BODY_ASSET} is not the v2 body: run Apply Base Hero V2 Body first.");
            if (outfit.uv.Length != outfit.vertexCount || outfit.normals.Length != outfit.vertexCount)
                throw new InvalidOperationException($"{outfit.name} needs UV0 and normals.");
            int leftHand = index["mixamorig:LeftHand"], rightHand = index["mixamorig:RightHand"];
            int leftForeArm = index["mixamorig:LeftForeArm"], rightForeArm = index["mixamorig:RightForeArm"];

            // Outfit weights -> v2 indices. Old finger bones have other bind poses: their weight joins the hand.
            var map = new int[outfitBones.Count];
            var handLike = new bool[outfitBones.Count];
            for (int i = 0; i < map.Length; i++)
            {
                string name = outfitBones[i];
                handLike[i] = name.EndsWith("Hand") || BaseHeroV2Applier.IsFingerBone(name);
                if (BaseHeroV2Applier.IsFingerBone(name)) map[i] = name.Contains("Left") ? leftHand : rightHand;
                else if (!index.TryGetValue(name, out map[i])) throw new InvalidOperationException($"v2 rig lacks {name}.");
            }
            var oPos = outfit.vertices;
            var oCounts = outfit.GetBonesPerVertex();
            var oWeights = outfit.GetAllBoneWeights();
            var oStart = new int[oPos.Length];
            var skin = new bool[oPos.Length];
            for (int v = 0, c = 0; v < oPos.Length; v++)
            {
                oStart[v] = c;
                float hand = 0;
                for (int k = 0; k < oCounts[v]; k++, c++) if (handLike[oWeights[c].boneIndex]) hand += oWeights[c].weight;
                skin[v] = hand >= SkinWeight && Mathf.Abs(oPos[v].x) > HandMinX;
            }

            // Drop outfit triangles made only of hand skin; the cut per side is the innermost dropped vertex. Each outfit
            // submesh stays its own submesh (its own material); the hands are appended as the last one.
            var outfitSubs = new List<List<int>>();
            float cutL = float.PositiveInfinity, cutR = float.PositiveInfinity;
            for (int s = 0; s < outfit.subMeshCount; s++)
            {
                var outfitTris = new List<int>();
                outfitSubs.Add(outfitTris);
                var tris = outfit.GetTriangles(s);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    if (skin[a] && skin[b] && skin[c])
                    {
                        foreach (int v in new[] { a, b, c })
                            if (oPos[v].x > 0) cutR = Mathf.Min(cutR, oPos[v].x);
                            else cutL = Mathf.Min(cutL, -oPos[v].x);
                        continue;
                    }
                    outfitTris.Add(a); outfitTris.Add(b); outfitTris.Add(c);
                }
            }
            if (float.IsInfinity(cutL) || float.IsInfinity(cutR)) throw new InvalidOperationException("No outfit hand skin found on one side.");
            if (isSkin != null)
            {
                DropSkinFaces(outfitSubs, oPos, outfit.uv, isSkin);
                TrimSpikes(outfitSubs, oPos);
            }
            DropLooseHandPieces(outfitSubs, oPos, cutL, cutR);

            // Body hand triangles (submesh 0 only: the neck band is submesh 1) past the cut minus the tuck.
            var bPos = body.vertices;
            var bodyTris = new List<int>();
            var bt = body.GetTriangles(0);
            for (int t = 0; t < bt.Length; t += 3)
            {
                bool inHand = true;
                for (int j = 0; j < 3 && inHand; j++)
                {
                    var p = bPos[bt[t + j]];
                    inHand = p.x > 0 ? p.x > cutR - Tuck : -p.x > cutL - Tuck;
                }
                if (inHand) { bodyTris.Add(bt[t]); bodyTris.Add(bt[t + 1]); bodyTris.Add(bt[t + 2]); }
            }

            if (wristScale < 1f) NarrowWrist(bPos, bodyTris, cutL - Tuck, cutR - Tuck, wristScale);

            var mesh = new Mesh { name = outfit.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var pos = new List<Vector3>(); var nrm = new List<Vector3>(); var tan = new List<Vector4>(); var uv = new List<Vector2>();
            var counts = new List<byte>(); var weights = new List<BoneWeight1>();
            var oN = outfit.normals; var oT = outfit.tangents; var oUv = outfit.uv;
            var bN = body.normals; var bT = body.tangents; var bUv = body.uv;
            var bCounts = body.GetBonesPerVertex(); var bWeights = body.GetAllBoneWeights();
            var bStart = new int[bPos.Length];
            for (int v = 0, c = 0; v < bPos.Length; v++) { bStart[v] = c; c += bCounts[v]; }

            int[] Compact(List<int> tris, Dictionary<int, int> remap, Func<int, int> add)
            {
                var result = new int[tris.Count];
                for (int i = 0; i < tris.Count; i++)
                {
                    if (!remap.TryGetValue(tris[i], out int m)) { m = add(tris[i]); remap.Add(tris[i], m); }
                    result[i] = m;
                }
                return result;
            }

            void AddWeights(IEnumerable<BoneWeight1> source)
            {
                var merged = new Dictionary<int, float>();
                foreach (var w in source) merged[w.boneIndex] = (merged.TryGetValue(w.boneIndex, out var x) ? x : 0) + w.weight;
                var list = new List<BoneWeight1>();
                foreach (var kv in merged) list.Add(new BoneWeight1 { boneIndex = kv.Key, weight = kv.Value });
                list.Sort((a, b) => b.weight.CompareTo(a.weight)); // Unity requires descending weights
                if (list.Count > 4) list.RemoveRange(4, list.Count - 4);
                float sum = 0;
                foreach (var w in list) sum += w.weight;
                if (sum <= 0f) throw new InvalidOperationException("A grafted vertex has no bone weight.");
                for (int i = 0; i < list.Count; i++) list[i] = new BoneWeight1 { boneIndex = list[i].boneIndex, weight = list[i].weight / sum };
                counts.Add((byte)list.Count);
                weights.AddRange(list);
            }

            var outfitRemap = new Dictionary<int, int>(); // shared across outfit submeshes
            var outfitIdx = outfitSubs.ConvertAll(tris => Compact(tris, outfitRemap, v =>
            {
                pos.Add(oPos[v]); nrm.Add(oN[v]); tan.Add(oT.Length == oPos.Length ? oT[v] : new Vector4(1, 0, 0, 1)); uv.Add(oUv[v]);
                var src = new List<BoneWeight1>();
                for (int k = 0; k < oCounts[v]; k++)
                {
                    var w = oWeights[oStart[v] + k];
                    src.Add(new BoneWeight1 { boneIndex = map[w.boneIndex], weight = w.weight });
                }
                // What is left of the cuff moves as cloth: a corner tied to the hand is pulled out in a spike.
                if (isSkin != null && skin[v]) CapHandWeight(src, oPos[v].x < 0 ? leftHand : rightHand, oPos[v].x < 0 ? leftForeArm : rightForeArm);
                AddWeights(src);
                return pos.Count - 1;
            }));
            var handIdx = Compact(bodyTris, new Dictionary<int, int>(), v =>
            {
                pos.Add(bPos[v]); nrm.Add(bN[v]); tan.Add(bT.Length == bPos.Length ? bT[v] : new Vector4(1, 0, 0, 1)); uv.Add(bUv[v]);
                var src = new List<BoneWeight1>();
                for (int k = 0; k < bCounts[v]; k++) src.Add(bWeights[bStart[v] + k]);
                AddWeights(src);
                return pos.Count - 1;
            });

            mesh.SetVertices(pos); mesh.SetNormals(nrm); mesh.SetTangents(tan); mesh.SetUVs(0, uv);
            mesh.subMeshCount = outfitIdx.Count + 1;
            for (int s = 0; s < outfitIdx.Count; s++) mesh.SetTriangles(outfitIdx[s], s, false);
            mesh.SetTriangles(handIdx, outfitIdx.Count, false);
            using (var c = new NativeArray<byte>(counts.ToArray(), Allocator.Temp))
            using (var w = new NativeArray<BoneWeight1>(weights.ToArray(), Allocator.Temp))
                mesh.SetBoneWeights(c, w);
            mesh.bindposes = body.bindposes; // v2 order; non-finger poses equal the old rig's (BaseHeroV2Applier)
            if (oT.Length != oPos.Length || bT.Length != bPos.Length) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Drops the outfit faces past the wrist whose texture is skin, whatever their weights say.</summary>
        private static void DropSkinFaces(List<List<int>> subs, Vector3[] pos, Vector2[] uv, Func<Vector2, bool> isSkin)
        {
            foreach (var tris in subs)
            {
                var kept = new List<int>(tris.Count);
                for (int t = 0; t < tris.Count; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    if (Mathf.Abs(pos[a].x + pos[b].x + pos[c].x) / 3f > HandMinX && isSkin((uv[a] + uv[b] + uv[c]) / 3f)) continue;
                    kept.Add(a); kept.Add(b); kept.Add(c);
                }
                tris.Clear();
                tris.AddRange(kept);
            }
        }

        /// <summary>Leaves a cuff vertex at most <see cref="ClothHandWeight"/> of hand; the forearm takes the rest.</summary>
        private static void CapHandWeight(List<BoneWeight1> weights, int hand, int foreArm)
        {
            float total = 0, onHand = 0;
            foreach (var w in weights) { total += w.weight; if (w.boneIndex == hand) onHand += w.weight; }
            float excess = onHand - ClothHandWeight * total;
            if (excess <= 0) return;
            for (int i = 0; i < weights.Count; i++)
                if (weights[i].boneIndex == hand)
                    weights[i] = new BoneWeight1 { boneIndex = hand, weight = weights[i].weight * (1f - excess / onHand) };
            weights.Add(new BoneWeight1 { boneIndex = foreArm, weight = excess });
        }

        /// <summary>
        /// Drops the faces past the wrist that hold on by one edge only (or none), again and again until the cut edge
        /// has none: such a face is a spike, and a bent wrist stretches it away from the cuff.
        /// </summary>
        private static void TrimSpikes(List<List<int>> subs, Vector3[] pos)
        {
            var ids = new Dictionary<Vector3, int>();
            var id = new int[pos.Length];
            for (int v = 0; v < pos.Length; v++)
            {
                if (!ids.TryGetValue(pos[v], out id[v])) { id[v] = ids.Count; ids.Add(pos[v], id[v]); }
            }
            (int, int) Edge(int a, int b) => id[a] < id[b] ? (id[a], id[b]) : (id[b], id[a]);
            bool PastWrist(int a, int b, int c) => Mathf.Abs(pos[a].x + pos[b].x + pos[c].x) / 3f > HandMinX;

            bool trimmed = true;
            while (trimmed)
            {
                trimmed = false;
                var faces = new Dictionary<(int, int), int>();
                foreach (var tris in subs)
                    for (int t = 0; t < tris.Count; t++)
                    {
                        var edge = Edge(tris[t], tris[t % 3 == 2 ? t - 2 : t + 1]);
                        faces[edge] = (faces.TryGetValue(edge, out int n) ? n : 0) + 1;
                    }
                foreach (var tris in subs)
                {
                    var kept = new List<int>(tris.Count);
                    for (int t = 0; t < tris.Count; t += 3)
                    {
                        int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                        int joined = (faces[Edge(a, b)] > 1 ? 1 : 0) + (faces[Edge(b, c)] > 1 ? 1 : 0) + (faces[Edge(c, a)] > 1 ? 1 : 0);
                        if (joined < 2 && PastWrist(a, b, c)) { trimmed = true; continue; }
                        kept.Add(a); kept.Add(b); kept.Add(c);
                    }
                    tris.Clear();
                    tris.AddRange(kept);
                }
            }
        }

        /// <summary>
        /// Scales the first <see cref="WristTaper"/> of the body hand round its own axis, from <paramref name="scale"/>
        /// at the cut to nothing at the end, so that it does not come through the sleeve behind the cuff.
        /// </summary>
        private static void NarrowWrist(Vector3[] pos, List<int> handTris, float startL, float startR, float scale)
        {
            var hand = new HashSet<int>(handTris);
            foreach (float side in new[] { -1f, 1f })
            {
                float start = side < 0 ? startL : startR;
                var axis = Vector3.zero;
                int ring = 0;
                foreach (int v in hand)
                    if (pos[v].x * side > 0 && pos[v].x * side < start + WristTaper / 3f) { axis += pos[v]; ring++; }
                if (ring == 0) continue;
                axis /= ring;
                foreach (int v in hand)
                {
                    if (pos[v].x * side <= 0) continue;
                    float along = (pos[v].x * side - start) / WristTaper;
                    if (along >= 1f) continue;
                    float s = Mathf.SmoothStep(scale, 1f, along);
                    pos[v] = new Vector3(pos[v].x, axis.y + (pos[v].y - axis.y) * s, axis.z + (pos[v].z - axis.z) * s);
                }
            }
        }

        /// <summary>
        /// Drops the outfit pieces that lie wholly past the hand cut and touch nothing else: scraps of the outfit's own
        /// hand that its fit took for cloth (too little Hand weight for the skin test). They would hang by the grafted
        /// fingers. A cuff reaching over the hand is kept: it is joined to the sleeve.
        /// </summary>
        private static void DropLooseHandPieces(List<List<int>> subs, Vector3[] pos, float cutL, float cutR)
        {
            // Pieces are joined by position, not by index: UV seams split vertices of one surface.
            var parent = new int[pos.Length];
            var first = new Dictionary<Vector3, int>();
            for (int v = 0; v < pos.Length; v++)
            {
                if (first.TryGetValue(pos[v], out int same)) parent[v] = same;
                else { parent[v] = v; first.Add(pos[v], v); }
            }
            int Find(int v)
            {
                while (parent[v] != v) v = parent[v] = parent[parent[v]];
                return v;
            }
            foreach (var tris in subs)
                for (int t = 0; t < tris.Count; t += 3)
                {
                    parent[Find(tris[t])] = Find(tris[t + 1]);
                    parent[Find(tris[t + 1])] = Find(tris[t + 2]);
                }
            var joined = new HashSet<int>();
            foreach (var tris in subs)
                foreach (int v in tris)
                    if (pos[v].x > 0 ? pos[v].x <= cutR : -pos[v].x <= cutL) joined.Add(Find(v));
            foreach (var tris in subs)
            {
                var kept = new List<int>(tris.Count);
                for (int t = 0; t < tris.Count; t += 3)
                    if (joined.Contains(Find(tris[t]))) { kept.Add(tris[t]); kept.Add(tris[t + 1]); kept.Add(tris[t + 2]); }
                tris.Clear();
                tris.AddRange(kept);
            }
        }

        /// <summary>Points an outfit visual prefab at a grafted mesh: v2 bone names, outfit + hand materials.</summary>
        public static void ApplyToVisual(string prefabPath, Mesh mesh, string[] boneNames)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var part = root.GetComponentInChildren<Game.Inventory.SkinnedBodyPart>(true);
                if (part == null || part.Renderer == null)
                    throw new InvalidOperationException($"{prefabPath}: no SkinnedBodyPart with a renderer.");
                var renderer = part.Renderer;
                // Outfit materials (one per outfit submesh, a re-graft drops the previous hand slot), then the hands.
                var materials = new List<Material>(renderer.sharedMaterials);
                int outfitSlots = mesh.subMeshCount - 1;
                if (materials.Count < outfitSlots)
                    throw new InvalidOperationException($"{prefabPath}: {materials.Count} materials for {outfitSlots} outfit submeshes.");
                materials.RemoveRange(outfitSlots, materials.Count - outfitSlots);
                materials.Add(HandMaterial);
                renderer.sharedMesh = mesh;
                renderer.sharedMaterials = materials.ToArray();
                part.EditorSetup(renderer, boneNames, part.RootBoneName);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
