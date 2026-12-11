using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Clans.Client {
    // Where a player stood before going over to an island (a clan hall, a World Boss arena), kept in the character's
    // data for each world, so the way back still works after a logout.
    internal static class ReturnPoint {
        private static string KeyFor(string prefix) => prefix + (ZNet.instance != null ? ZNet.instance.GetWorldUID() : 0L);

        internal static void Set(Player player, string prefix, Vector3 position, float yaw) {
            player.m_customData[KeyFor(prefix)] = string.Join(";", new[] { position.x, position.y, position.z, yaw }.Select(v => v.ToString("R", CultureInfo.InvariantCulture)));
        }

        internal static bool TryGet(Player player, string prefix, out Vector3 position, out float yaw) {
            position = Vector3.zero;
            yaw = 0f;
            if (player.m_customData.TryGetValue(KeyFor(prefix), out string text) == false) { return false; }
            string[] parts = (text ?? "").Split(';');
            if (parts.Length != 4) { return false; }
            float[] values = new float[4];
            for (int i = 0; i < 4; i++) {
                if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) == false) { return false; }
            }
            position = new Vector3(values[0], values[1], values[2]);
            yaw = values[3];
            return true;
        }

        internal static void Clear(Player player, string prefix) => player.m_customData.Remove(KeyFor(prefix));
    }
}
