using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Editor.World
{
    /// <summary>
    /// The footbridge's parts file (Art/Environment/Wilds/models/footbridge/Footbridge.json, written by
    /// build_footbridge.py, the only source of its sizes). Frame: x along the deck, y up, the origin on the deck's top
    /// at the layout's point. Pure but for reading the file.
    /// </summary>
    public sealed class FootbridgeParts
    {
        public const int VERSION = 1;
        public struct Leg { public float X, Z, Radius, Top, Bottom; }

        public float OverWater, Width, DeckFrom, DeckTo, Thickness, RampLength;
        public int Triangles;
        public readonly List<Leg> Legs = new List<Leg>();

        public static bool TryLoad(string assetPath, out FootbridgeParts parts, out string problem)
        {
            parts = null;
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            if (!File.Exists(full)) { problem = assetPath; return false; }
            return TryRead(File.ReadAllText(full), out parts, out problem);
        }

        /// <summary>False with what is wrong; never throws.</summary>
        public static bool TryRead(string json, out FootbridgeParts parts, out string problem)
        {
            parts = null;
            try
            {
                JObject o = JObject.Parse(json ?? "");
                if ((int?)o["version"] != VERSION) { problem = $"footbridge parts file: version must be {VERSION}"; return false; }
                var p = new FootbridgeParts
                {
                    OverWater = (float)o["overWater"], Width = (float)o["width"], Triangles = (int)o["total"],
                    DeckFrom = (float)o["deck"]["from"], DeckTo = (float)o["deck"]["to"], Thickness = (float)o["deck"]["thickness"],
                    RampLength = (float)o["ramp"]["length"],
                };
                foreach (JToken l in (JArray)o["legs"])
                    p.Legs.Add(new Leg { X = (float)l["x"], Z = (float)l["z"], Radius = (float)l["radius"], Top = (float)l["top"], Bottom = (float)l["bottom"] });
                if (Mathf.Abs((float)o["ramp"]["hinge"] - p.DeckFrom) > 0.001f) { problem = "footbridge parts file: the ramp's hinge must be the deck's west end"; return false; }
                if (p.DeckTo - p.DeckFrom < 2f || p.Width < 0.5f || p.Thickness <= 0f || p.RampLength < 1f || p.OverWater < 0.3f || p.OverWater > 1.5f)
                { problem = "footbridge parts file: a size is out of range"; return false; }
                parts = p;
                problem = null;
                return true;
            }
            catch (Exception e)
            {
                problem = $"footbridge parts file is unusable ({e.GetType().Name})";
                return false;
            }
        }
    }
}
