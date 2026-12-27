using System;
using System.IO;
using System.Collections.Generic;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Characters
{
    /// <summary>Rebuilds the Company outfit from its fitted canonical-rig FBX.</summary>
    public static class CompanyGruntArmorBuilder
    {
        public const string Folder = "Assets/_Game/Art/Characters/Humanoids/models/Company/Grunt armor/";
        public const string VisualPath = "Assets/_Game/Prefabs/Items/Armors/CompanyGruntArmor_Visual.prefab";
        public const string WorldPath = "Assets/_Game/Prefabs/Items/Armors/CompanyGruntArmor_World.prefab";
        public const string ItemPath = "Assets/_Game/Data/Items/Armor_CompanyGrunt.asset";
        private const string TextureStem = "Meshy_AI_Armored_Medieval_Guard_20261111_texture";

        public static string Build()
        {
            var mesh = BakeOutfit(Folder + "CompanyGrunt_Fitted.fbx", "CompanyGrunt_baked", Folder + "CompanyGrunt_baked.asset",
                out var names, out var target);

            string materialPath = Folder + "M_CompanyGrunt.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material,materialPath); }
            var normalImporter = (TextureImporter)AssetImporter.GetAtPath(Folder + TextureStem + "_normal.png");
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + TextureStem + ".png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + TextureStem + "_normal.png"));
            material.SetFloat("_BumpScale", .65f);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", .15f);
            EditorUtility.SetDirty(material);
            var leather = AssetDatabase.LoadAssetAtPath<ArmorSO>("Assets/_Game/Data/Items/Armor_TestArmor.asset");
            var visual = SaveVisual(leather, mesh, material, names, target.rootBone.name, "CompanyGruntArmor_Visual", VisualPath);
            var item = AssetDatabase.LoadAssetAtPath<ArmorSO>(ItemPath);
            if (item == null) { item = ScriptableObject.CreateInstance<ArmorSO>(); AssetDatabase.CreateAsset(item, ItemPath); }
            item.itemName = "Company Guard Armor";
            item.description = "An issued leather breastpiece over a charcoal padded jack, marked with the Company's barred passage. Faded ochre shoulders identify its wearer at every gate.";
            item.maxStacks = 1;
            item.slot = EquipmentSlot.Armor;
            item.defense = leather.defense;
            item.enduranceBonus = leather.enduranceBonus;
            item.buyValue = leather.buyValue;
            item.sellValue = leather.sellValue;
            item.equipVisualPrefab = visual;
            item.icon = CropIcon(Folder + "grunt armor.png", Folder + "CompanyGrunt_Icon.png", .405f, .405f, .20f, .43f);
            item.worldItemPrefab = SaveWorld(leather, item, mesh, material, "CompanyGruntArmor_World", "Folded Company Jack",
                WorldPath, Folder + "CompanyGrunt_Pickup.asset");
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssets();
            Game.Editor.Save.ItemCatalogAutoSync.SyncItemCatalog();
            return $"Built Company armor: {mesh.vertexCount} vertices, {mesh.bindposes.Length} v2 bones (v2 hands grafted). Leather-equivalent provisional stats/prices.";
        }

        /// <summary>
        /// Imports a fitted canonical-rig outfit FBX, bakes it into the base body's mesh space, validates bind space,
        /// neck UVs, extents and shading frames, grafts the v2 hands and saves the mesh at <paramref name="bakedPath"/>.
        /// Shared by the Company outfits (grunt armor, worker clothes). <paramref name="names"/> = v2 bone names;
        /// <paramref name="isSkin"/> and <paramref name="wristScale"/> go to <see cref="OutfitHandGraft.Graft"/>.
        /// </summary>
        internal static Mesh BakeOutfit(string model, string bakedName, string bakedPath, out string[] names,
            out SkinnedMeshRenderer target, Func<Vector2, bool> isSkin = null, float wristScale = 1f, float collarTop = 1.63f)
        {
            AssetDatabase.ImportAsset(model, ImportAssetOptions.ForceUpdate);
            var importer = (ModelImporter)AssetImporter.GetAtPath(model);
            importer.globalScale = 100;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = false;
            importer.isReadable = true;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
            target = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Art/Characters/Humanoids/models/test base hero/rigged test hero with textures.fbx")
                .GetComponentInChildren<SkinnedMeshRenderer>();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(model).GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = SkinnedMeshBaker.Bake(source, target, null, bakedName, out string error);
            if (mesh == null) throw new InvalidOperationException(error);
            names = Array.ConvertAll(target.bones, b => b.name);
            var report = SkinnedNeckValidator.ValidateBindSpace(mesh, names, target.sharedMesh, names);
            if (!report.IsValid) { UnityEngine.Object.DestroyImmediate(mesh); throw new InvalidOperationException(string.Join("; ", report.Errors)); }
            // Calculate at canonical scale before UV repair duplicates corners;
            // RepairNeckUV copies these smooth normals onto its new vertices.
            mesh.RecalculateNormals();
            SkinnedNeckBaker.RepairNeckUV(mesh,1.48f,1.62f,.17f);
            var uvReport = SkinnedNeckValidator.ValidateNeckUV(mesh,1.48f,1.62f,.17f);
            if (!uvReport.IsValid) { UnityEngine.Object.DestroyImmediate(mesh); throw new InvalidOperationException(string.Join("; ", uvReport.Errors)); }
            if (mesh.bounds.min.y < -.03f || mesh.bounds.max.y < 1.5f || mesh.bounds.max.y > collarTop)
            { UnityEngine.Object.DestroyImmediate(mesh); throw new InvalidOperationException("Company outfit extent is outside canonical feet/collar limits."); }
            try
            {
                // A few collapsed-UV corners have cancelling normals before
                // splitting. Recover those from the isolated faces, retaining
                // every usable smooth normal copied by the UV repair.
                var smoothNormals = mesh.normals;
                mesh.RecalculateNormals();
                var repairedNormals = mesh.normals;
                for (int i = 0; i < smoothNormals.Length; i++)
                    if (smoothNormals[i].sqrMagnitude > .5f) repairedNormals[i] = smoothNormals[i];
                mesh.normals = repairedNormals;
                // Tangents must follow final UVs, including repaired corners.
                mesh.RecalculateTangents();
                ValidateShadingFrames(mesh);
                // The outfit's fused bare hands are replaced by the base hero v2 hands (v2 bone order from here on).
                var grafted = OutfitHandGraft.Graft(mesh, names, out names, isSkin, wristScale);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = grafted;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(mesh);
                throw;
            }
            return SkinnedMeshBaker.SaveMesh(mesh, bakedPath);
        }

        /// <summary>Saves an outfit visual prefab cloned from the leather armor's (skinned body part, outfit + hand materials).</summary>
        internal static GameObject SaveVisual(ArmorSO leather, Mesh mesh, Material material, string[] names, string rootBone,
            string name, string path)
        {
            var template = UnityEngine.Object.Instantiate(leather.equipVisualPrefab);
            try
            {
                template.name = name;
                var renderer = template.GetComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = mesh;
                renderer.sharedMaterials = new[] { material, OutfitHandGraft.HandMaterial };
                template.GetComponent<SkinnedBodyPart>().EditorSetup(renderer,names,rootBone);
                // The leather template carries conservative root-space bounds.
                // Setting localBounds on an intentionally skeleton-less SMR
                // asks Unity to evaluate absent bones and logs a bind error.
                return PrefabUtility.SaveAsPrefabAsset(template,path);
            }
            finally { UnityEngine.Object.DestroyImmediate(template); }
        }

        /// <summary>Saves a world pickup cloned from the leather armor's, showing the outfit's own textured torso.</summary>
        internal static GameObject SaveWorld(ArmorSO leather, ArmorSO item, Mesh mesh, Material material, string name,
            string garmentName, string path, string pickupMeshPath)
        {
            var world = UnityEngine.Object.Instantiate(leather.worldItemPrefab);
            try
            {
                world.name = name;
                world.GetComponent<ItemPickup>().Configure(item);
                // Keep the known pickup components, but use this outfit's actual
                // textured torso rather than applying its atlas to leather UVs.
                foreach (var renderer in world.GetComponentsInChildren<Renderer>()) UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                var garment = new GameObject(garmentName);
                garment.transform.SetParent(world.transform,false);
                garment.transform.localRotation = Quaternion.Euler(90,0,0);
                garment.transform.localScale = Vector3.one*.65f;
                garment.AddComponent<MeshFilter>().sharedMesh = MakePickupMesh(mesh, pickupMeshPath);
                garment.AddComponent<MeshRenderer>().sharedMaterial = material;
                foreach (var collider in world.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
                var bounds = garment.GetComponent<Renderer>().bounds;
                var box = world.AddComponent<BoxCollider>();
                box.center = bounds.center-world.transform.position;
                box.size = bounds.size;
                return PrefabUtility.SaveAsPrefabAsset(world,path);
            }
            finally { UnityEngine.Object.DestroyImmediate(world); }
        }

        private static void ValidateShadingFrames(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            if (normals.Length != vertices.Length || tangents.Length != vertices.Length)
                throw new InvalidOperationException("Company outfit needs complete normal and tangent channels.");

            var triangles = mesh.triangles;
            var referenced = new bool[vertices.Length];
            double totalArea = 0, opposedArea = 0;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                referenced[a] = referenced[b] = referenced[c] = true;
                var face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                float area = face.magnitude;
                if (!IsFinite(area)) throw new InvalidOperationException("Company outfit has a non-finite triangle.");
                // Ignore zero-area remnants; do not let tiny folded triangles
                // outweigh the visible garment surface in the agreement check.
                if (area <= 1e-12f) continue;
                totalArea += area;
                if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0)
                    opposedArea += area;
            }
            for (int i = 0; i < vertices.Length; i++)
            {
                var normal = normals[i];
                var tangent = tangents[i];
                var direction = new Vector3(tangent.x, tangent.y, tangent.z);
                if (!IsFinite(normal.x) || !IsFinite(normal.y) || !IsFinite(normal.z) ||
                    !IsFinite(tangent.x) || !IsFinite(tangent.y) || !IsFinite(tangent.z) || !IsFinite(tangent.w))
                    throw new InvalidOperationException($"Company outfit has a non-finite shading frame at vertex {i}.");
                // UV repair leaves unused original corners. They need no frame.
                if (!referenced[i]) continue;
                if (Mathf.Abs(normal.sqrMagnitude - 1) > .05f || Mathf.Abs(direction.sqrMagnitude - 1) > .05f ||
                    Mathf.Abs(Vector3.Dot(normal, direction)) > .05f || Mathf.Abs(Mathf.Abs(tangent.w) - 1) > .001f)
                    throw new InvalidOperationException($"Company outfit has an unusable shading frame at vertex {i}.");
            }
            // Permit small folded/degenerate details, but reject broad fallback
            // directions (the broken import opposed roughly 51% of the area).
            if (totalArea <= 0 || opposedArea / totalArea > .01)
                throw new InvalidOperationException("Company outfit normals disagree with more than 1% of its surface area.");
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static Mesh MakePickupMesh(Mesh source, string path)
        {
            var vertices = source.vertices;
            var triangles = source.triangles;
            var kept = new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                bool include = true;
                for(int j=0;j<3;j++)
                {
                    var p = vertices[triangles[i+j]];
                    include &= p.y > .78f && Mathf.Abs(p.x) < .27f;
                }
                if(include) { kept.Add(triangles[i]); kept.Add(triangles[i+1]); kept.Add(triangles[i+2]); }
            }
            // Compact indices so limb vertices cannot inflate pickup bounds.
            var remap = new Dictionary<int,int>();
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var sourceNormals=source.normals; var sourceTangents=source.tangents; var sourceUvs=source.uv;
            for(int i=0;i<kept.Count;i++)
            {
                int old=kept[i];
                if(!remap.TryGetValue(old,out int mapped))
                {
                    mapped=positions.Count; remap.Add(old,mapped);
                    positions.Add(vertices[old]-new Vector3(0,1.17f,0));
                    normals.Add(sourceNormals[old]); tangents.Add(sourceTangents[old]); uvs.Add(sourceUvs[old]);
                }
                kept[i]=mapped;
            }
            var mesh = new Mesh { name=Path.GetFileNameWithoutExtension(path),indexFormat=source.indexFormat };
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetTangents(tangents); mesh.SetUVs(0,uvs);
            mesh.triangles=kept.ToArray();
            MeshUtility.Optimize(mesh);
            mesh.RecalculateBounds();
            return SkinnedMeshBaker.SaveMesh(mesh,path);
        }

        /// <summary>Crops an icon from a concept image (normalized rect, origin bottom-left) and imports it as a sprite.</summary>
        internal static Sprite CropIcon(string concept, string path, float nx, float ny, float nw, float nh)
        {
            var texture = new Texture2D(2,2);
            try
            {
                ImageConversion.LoadImage(texture,File.ReadAllBytes(concept));
                // Normalized crop of the supplied concept, for reproducibility.
                int x = Mathf.RoundToInt(texture.width*nx), y = Mathf.RoundToInt(texture.height*ny);
                int w = Mathf.RoundToInt(texture.width*nw), h = Mathf.RoundToInt(texture.height*nh);
                var crop = new Texture2D(w,h);
                try { crop.SetPixels(texture.GetPixels(x,y,w,h)); crop.Apply(); File.WriteAllBytes(path,crop.EncodeToPNG()); }
                finally { UnityEngine.Object.DestroyImmediate(crop); }
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
