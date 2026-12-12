using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.QuestEditor
{
    /// <summary>Tracks hero and monster mini markers in Save &amp; Test mode (backported from Valkyrie Universalis).</summary>
    public static class TestMinisOverlay
    {
        public class MiniMarker
        {
            public string id;
            public bool isHero;
            public Vector2 position;
        }

        private static readonly Dictionary<string, MiniMarker> markers = new Dictionary<string, MiniMarker>();

        public static void PlaceMini(string id, bool isHero, Vector2 position)
        {
            if (string.IsNullOrEmpty(id)) return;
            markers[id] = new MiniMarker { id = id, isHero = isHero, position = position };
        }

        public static bool RemoveMini(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return markers.Remove(id);
        }

        public static List<MiniMarker> GetMinis()
        {
            return new List<MiniMarker>(markers.Values);
        }

        public static void Clear()
        {
            markers.Clear();
        }
    }
}
