using EternalHall;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Compat {
    // An island Eternal Hall holds, as Clans needs it.
    internal sealed class HallIsland {
        internal int Id;
        internal string Type = "";
        internal string OwnerKey = "";
        internal Vector3 Center;
        internal Vector3 ArrivalPoint;
        internal float LandRadius;
    }

    // The Eternal Hall calls Clans needs (the clan hall islands). Every call into Eternal Hall is in this class, through
    // Eternal Hall's own reflection wrapper (EternalHallIslandAPI.cs, copied from Eternal Hall), so Clans runs with or
    // without Eternal Hall installed and a change to its API only touches these two files.
    //
    // Requesting and releasing islands works on the server only; reading them and travel work on every machine, as
    // Eternal Hall syncs its island list to clients.
    internal static class EternalHallApi {
        // Clans' owner keys: "clans:<clan id>".
        internal const string KeyPrefix = "clans:";

        private const int MinApiVersion = 1;

        private static bool resolved;
        private static bool available;

        internal static string ClanKey(long clanId) => KeyPrefix + clanId;

        // Eternal Hall is installed and its API is one Clans knows.
        internal static bool Available {
            get {
                if (resolved) { return available; }
                resolved = true;
                if (IslandAPI.IsAvailable == false) { return false; }
                int version = Guard(() => IslandAPI.ApiVersion, 0, "ApiVersion");
                available = version >= MinApiVersion;
                if (available == false) {
                    Logger.LogWarning($"Eternal Hall's island API is version {version}; Clans needs {MinApiVersion}. Clan halls are not available.");
                }
                return available;
            }
        }

        // This machine has the world's island list.
        internal static bool IsReady => Available && Guard(() => IslandAPI.IsReady, false, "IsReady");

        // The island types that can be requested (biome names); empty without Eternal Hall.
        internal static List<string> IslandTypes() {
            return Available ? Guard(() => IslandAPI.GetIslandTypes(), new List<string>(), "GetIslandTypes").ToList() : new List<string>();
        }

        // Server only. The key's island of this type, created when the key has none. error is Eternal Hall's code
        // (EHIslandErrors: "no_room", "unknown_type", "owner_has_other_type"...) when there is no island, and island is
        // then null.
        internal static HallIsland RequestIsland(string islandType, string ownerKey, string ownerName, out string error) {
            if (Available == false) { error = EHIslandErrors.NotInstalled; return null; }
            EHIslandRequestResult result = Guard(() => IslandAPI.RequestIsland(islandType, ownerKey, ownerName), null, "RequestIsland");
            if (result == null) { error = "no_answer"; return null; }
            error = result.Error ?? "";
            if (result.Success == false) {
                if (error.Length == 0) { error = "refused"; }
                return null;
            }
            return ToIsland(result.Island);
        }

        // Server only. The key gives up its island, which stays in the world with no owner.
        internal static bool ReleaseIsland(string ownerKey) {
            return Available && Guard(() => IslandAPI.ReleaseIsland(ownerKey), false, "ReleaseIsland");
        }

        // The key's island, or null.
        internal static HallIsland GetIsland(string ownerKey) {
            return Available ? ToIsland(Guard(() => IslandAPI.GetIsland(ownerKey), null, "GetIsland")) : null;
        }

        // Every island held by a key starting with the prefix.
        internal static List<HallIsland> GetIslands(string ownerKeyPrefix) {
            if (Available == false) { return new List<HallIsland>(); }
            return Guard(() => IslandAPI.GetIslands(ownerKeyPrefix), new List<EHIsland>(), "GetIslands").Select(ToIsland).Where(i => i != null).ToList();
        }

        // The island whose slot (its sea included) holds the position, or null.
        internal static HallIsland GetIslandAt(Vector3 position) {
            return Available ? ToIsland(Guard(() => IslandAPI.GetIslandAt(position), null, "GetIslandAt")) : null;
        }

        // Client. Teleports the local player to the key's island; checks nothing about what they carry.
        internal static bool TravelTo(string ownerKey) {
            return Available && Guard(() => IslandAPI.TravelTo(ownerKey), false, "TravelTo");
        }

        // Every island's monument sends its user back to the Sacrificial Stones unless a handler takes the use: onUse
        // gets the island's key and returns true when it dealt with the use, refusals included.
        internal static void RegisterMonumentHandler(string ownerKeyPrefix, string useText, Func<string, bool> onUse) {
            if (Available == false) { return; }
            Guard(() => { IslandAPI.RegisterMonumentHandler(ownerKeyPrefix, useText, onUse); return true; }, false, "RegisterMonumentHandler");
        }

        // The wrapper invokes Eternal Hall by reflection and lets its exceptions through; one must not break Clans.
        private static T Guard<T>(Func<T> call, T fallback, string name) {
            try {
                return call();
            } catch (Exception e) {
                Logger.LogWarning($"Eternal Hall {name} failed: {e.InnerException?.Message ?? e.Message}");
                return fallback;
            }
        }

        private static HallIsland ToIsland(EHIsland island) {
            if (island == null) { return null; }
            return new HallIsland {
                Id = island.Id,
                Type = island.Type ?? "",
                OwnerKey = island.OwnerKey ?? "",
                Center = island.Center,
                ArrivalPoint = island.ArrivalPoint,
                LandRadius = island.LandRadius,
            };
        }
    }
}
