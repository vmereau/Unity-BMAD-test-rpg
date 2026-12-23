using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Every sleeper of StartingTown has a bed he can lie in. The scene is read as text: a world builder that replaces a
    /// site leaves the routine's bed empty, and the man then stands by it all night with one console warning. No place has two men either.
    /// </summary>
    public class NpcBedDataTests
    {
        private const string SCENE = "Assets/_Game/Scenes/StartingTown.unity";
        private const string ROUTINE = "Assets/_Game/Scripts/AI/NPC/NpcRoutine.cs";
        private const int SLEEP = (int)Game.AI.NpcActivity.Sleep;

        [Test]
        public void EverySleepBlock_HasABedWithBothNpcPoints()
        {
            Dictionary<string, string> objects = SceneObjects();
            string routine = AssetDatabase.AssetPathToGUID(ROUTINE);
            int sleepers = 0;
            var wrong = new List<string>();
            foreach (KeyValuePair<string, string> entry in objects)
            {
                if (!entry.Value.Contains($"guid: {routine}") || !entry.Value.Contains("m_Script:")) continue;
                foreach (Match block in Regex.Matches(entry.Value, @"- label: ([^\r\n]*)(?:(?!- label:)[\s\S])*"))
                {
                    if (!Regex.IsMatch(block.Value, $@"activity: {SLEEP}\r?\n")) continue;
                    sleepers++;
                    string bed = Regex.Match(block.Value, @"\n\s+bed: \{fileID: (-?\d+)").Groups[1].Value;
                    if (!objects.TryGetValue(bed, out string found)) { wrong.Add($"NpcRoutine &{entry.Key}: no bed"); continue; }
                    // A bed of a prefab instance keeps its two points as overrides on that instance.
                    string holder = Regex.Match(found, @"m_PrefabInstance: \{fileID: (-?\d+)").Groups[1].Value;
                    string target = Regex.Match(found, @"m_CorrespondingSourceObject: \{fileID: (-?\d+)").Groups[1].Value;
                    if (!objects.TryGetValue(holder, out string instance)) instance = found;
                    // The interior kit's beds have both points in their prefab: no override then, unless one was moved by hand.
                    string source = Regex.Match(found, @"m_CorrespondingSourceObject: \{fileID: -?\d+, guid: ([0-9a-f]+)").Groups[1].Value;
                    if (source.Length > 0 && !instance.Contains("propertyPath: _npc") && HasOwnPoints(source)) continue;
                    foreach (string point in new[] { "_npcApproach", "_npcSleepAnchor" })
                    {
                        string at = holder == "0" || instance == found
                            ? Regex.Match(found, point + @": \{fileID: (-?\d+)").Groups[1].Value
                            : Regex.Match(instance, $@"fileID: {target},[^\n]*\n\s+propertyPath: {point}\r?\n[^\n]*\n\s+objectReference: \{{fileID: (-?\d+)").Groups[1].Value;
                        if (!objects.ContainsKey(at)) wrong.Add($"NpcRoutine &{entry.Key}: bed &{bed} has no {point}");
                    }
                }
            }
            Assert.Greater(sleepers, 20, "the scene's sleepers were found");
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Nobody finds his bed, seat or spot taken: no place belongs to two men at the same hour, over the whole camp.</summary>
        [Test]
        public void NoBedSeatOrSpot_IsBookedByTwoMenAtTheSameHour()
        {
            string routine = AssetDatabase.AssetPathToGUID(ROUTINE);
            var booked = new Dictionary<(string place, int hour), string>();
            var wrong = new List<string>();
            int men = 0;
            foreach (KeyValuePair<string, string> entry in SceneObjects())
            {
                if (!entry.Value.Contains($"guid: {routine}") || !entry.Value.Contains("m_Script:")) continue;
                men++;
                foreach (Match block in Regex.Matches(entry.Value, @"- label: ([^\r\n]*)(?:(?!- label:)[\s\S])*"))
                {
                    int Number(string field) => int.Parse(Regex.Match(block.Value, field + @": (\d+)").Groups[1].Value);
                    var activity = (Game.AI.NpcActivity)Number("activity");
                    // A field the activity does not read may keep an old reference.
                    string fields = activity == Game.AI.NpcActivity.Sleep ? "bed"
                        : activity == Game.AI.NpcActivity.Sit || activity == Game.AI.NpcActivity.Eat ? "seat"
                        : activity == Game.AI.NpcActivity.Patrol ? null : "spot";
                    if (fields == null) continue;
                    // His own seat only: "otherSeats" are the table's places he falls back on, shared by design.
                    string place = Regex.Match(block.Value, $@"\n\s+{fields}: \{{fileID: (-?\d+)").Groups[1].Value;
                    if (place == "0" || place == "") continue;
                    int start = Number("startHour"), length = (Number("endHour") - start + 23) % 24 + 1;
                    for (int i = 0; i < length; i++)
                    {
                        var key = (place, (start + i) % 24);
                        if (booked.TryGetValue(key, out string first) && first != entry.Key)
                            wrong.Add($"{fields} &{place} at {key.Item2}h: NpcRoutine &{first} and &{entry.Key}");
                        booked[key] = entry.Key;
                    }
                }
            }
            Assert.Greater(men, 60, "the camp's routines were found");
            Assert.Greater(booked.Count, 800, "their places were read");
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private static Dictionary<string, string> SceneObjects()
        {
            var objects = new Dictionary<string, string>();
            foreach (string part in Regex.Split(File.ReadAllText(SCENE), @"^--- !u!\d+ &", RegexOptions.Multiline))
            {
                Match id = Regex.Match(part, @"^-?\d+");
                if (id.Success) objects[id.Value] = part;
            }
            return objects;
        }

        private static bool HasOwnPoints(string prefabGuid)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(prefabGuid));
            var bed = prefab == null ? null : prefab.GetComponentInChildren<Game.World.Bed>(true);
            return bed != null && bed.IsNpcBed;
        }
    }
}
