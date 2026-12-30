using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// Keeps a room dug under the water's level dry. The valley's water is one box: every place under its top counts as water, however
    /// much rock lies between. This splits the box, its surface and its Not Walkable volumes into the parts round a rectangle, on the same object and
    /// with the same top, so that swimming is as before everywhere else (<c>PlayerSwimming</c> takes the highest surface of the boxes it touches).
    /// </summary>
    public static class WaterPocket
    {
        internal const string SUFFIX = " (round ";   // what a split part is called after: "Surface (round FortDungeon) 1"
        private const float SLIVER = 0.000001f;       // of a box a thousand metres wide: a millimetre, what rounding leaves
        private const float EDGE = 0.01f;             // metres of overlap that only come from rounding: a valley box is a thousand wide

        /// <summary>The rectangles left of <paramref name="outer"/> once <paramref name="pocket"/> is cut out: at most four, none overlapping. The whole one when they don't meet.</summary>
        public static List<Rect> Around(Rect outer, Rect pocket)
        {
            var parts = new List<Rect>();
            float x0 = Mathf.Max(outer.xMin, pocket.xMin), x1 = Mathf.Min(outer.xMax, pocket.xMax), y0 = Mathf.Max(outer.yMin, pocket.yMin), y1 = Mathf.Min(outer.yMax, pocket.yMax);
            if (x1 <= x0 || y1 <= y0)
            {
                parts.Add(outer);
                return parts;
            }
            void Add(float a, float b, float c, float d)
            {
                if (b - a > SLIVER && d - c > SLIVER) parts.Add(Rect.MinMaxRect(a, c, b, d));
            }
            Add(outer.xMin, outer.xMax, y1, outer.yMax);
            Add(outer.xMin, outer.xMax, outer.yMin, y0);
            Add(outer.xMin, x0, y0, y1);
            Add(x1, outer.xMax, y0, y1);
            return parts;
        }

        /// <summary>True when no box of the water reaches into the pocket (world x, z): it was split round it before, or never covered it.</summary>
        internal static bool IsDry(Transform water, Rect pocket)
        {
            Vector3 origin = water.position, scale = water.lossyScale;
            foreach (BoxCollider box in water.GetComponents<BoxCollider>())
            {
                var covered = new Rect(origin.x + (box.center.x - box.size.x * 0.5f) * scale.x, origin.z + (box.center.z - box.size.z * 0.5f) * scale.z, box.size.x * scale.x, box.size.z * scale.z);
                if (Mathf.Min(covered.xMax, pocket.xMax) - Mathf.Max(covered.xMin, pocket.xMin) > EDGE && Mathf.Min(covered.yMax, pocket.yMax) - Mathf.Max(covered.yMin, pocket.yMin) > EDGE) return false;
            }
            return true;
        }

        /// <summary>
        /// Cuts the pocket (world x, z) out of a <c>Water_Volume</c>: unturned, a unit box scaled to its size. False, with nothing changed, when
        /// the object isn't that. The first part of each thing stays on the object it was on. No undo: reload the scene instead.
        /// </summary>
        internal static bool Cut(Transform water, Rect pocket, string name, out string problem)
        {
            problem = null;
            var boxes = water.GetComponents<BoxCollider>();
            Transform surface = water.Find("Surface");
            if (boxes.Length != 1 || surface == null || Quaternion.Angle(water.rotation, Quaternion.identity) > 0.01f || boxes[0].center != Vector3.zero || boxes[0].size != Vector3.one)
            {
                problem = $"'{water.name}' is not one unturned unit box with a 'Surface': its water can't be split (split for another pocket already? put the whole box back first)";
                return false;
            }
            Vector3 origin = water.position, scale = water.lossyScale;
            Rect Local(Rect world) => Rect.MinMaxRect((world.xMin - origin.x) / scale.x, (world.yMin - origin.z) / scale.z, (world.xMax - origin.x) / scale.x, (world.yMax - origin.z) / scale.z);
            Rect hole = Local(pocket);

            List<Rect> parts = Around(new Rect(-0.5f, -0.5f, 1f, 1f), hole);
            if (parts.Count == 0 || IsDry(water, pocket))
            {
                problem = $"the pocket {(parts.Count == 0 ? "covers all" : "doesn't reach")} of '{water.name}'";
                return false;
            }
            var volumes = new List<NavMeshModifierVolume>();
            foreach (NavMeshModifierVolume found in water.GetComponentsInChildren<NavMeshModifierVolume>())
            {
                if (!found.enabled) continue;
                Transform on = found.transform;
                bool plain = on.parent == water && on.localPosition == Vector3.zero && on.localScale == Vector3.one && Quaternion.Angle(on.localRotation, Quaternion.identity) < 0.01f;
                if (!plain || Around(Flat(found), hole).Count == 0)
                {
                    problem = $"'{found.name}' under '{water.name}' is not a volume on an unmoved child that the pocket only cuts into: it can't be split";
                    return false;
                }
                volumes.Add(found);
            }

            for (int i = 0; i < parts.Count; i++)
            {
                BoxCollider box = i == 0 ? boxes[0] : water.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(parts[i].center.x, 0f, parts[i].center.y);
                box.size = new Vector3(parts[i].width, 1f, parts[i].height);

                Transform sheet = i == 0 ? surface : Copy(surface, $"Surface{SUFFIX}{name}) {i}");
                sheet.localPosition = new Vector3(parts[i].center.x, surface.localPosition.y, parts[i].center.y);
                sheet.localScale = new Vector3(parts[i].width, parts[i].height, 1f);   // the quad lies on its back: its y is the world's z
                PrefabUtility.RecordPrefabInstancePropertyModifications(sheet);
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            }

            foreach (NavMeshModifierVolume volume in volumes)
            {
                List<Rect> left = Around(Flat(volume), hole);
                for (int i = 0; i < left.Count; i++)
                {
                    NavMeshModifierVolume part = i == 0 ? volume : Copy(volume.transform, $"{volume.name}{SUFFIX}{name}) {i}").GetComponent<NavMeshModifierVolume>();
                    part.center = new Vector3(left[i].center.x, volume.center.y, left[i].center.y);
                    part.size = new Vector3(left[i].width, volume.size.y, left[i].height);
                    EditorUtility.SetDirty(part);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
            }
            return true;
        }

        private static Rect Flat(NavMeshModifierVolume volume) => new Rect(volume.center.x - volume.size.x * 0.5f, volume.center.z - volume.size.z * 0.5f, volume.size.x, volume.size.z);

        private static Transform Copy(Transform source, string name)
        {
            GameObject copy = Object.Instantiate(source.gameObject, source.parent, false);
            copy.name = name;
            return copy.transform;
        }
    }
}
