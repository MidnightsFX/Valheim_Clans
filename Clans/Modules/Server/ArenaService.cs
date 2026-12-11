using Clans.Compat;
using Clans.Net;
using Clans.Server.Model;
using Clans.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Server {
    // World Boss raids on arena islands. With Eternal Hall, each boss biome has an arena island beyond the world's edge,
    // held under its own key (clansarena:<biome>, never the clan halls' "clans:" prefix). A fight there is begun at the
    // raid gate (the World Boss totem in the world): the fight's totem goes up on the island and the clan members by
    // the gate are sent over. One fight per arena at a time. Members leave by the island's monument, back to the gate.
    internal static class ArenaService {
        internal const string KeyPrefix = "clansarena:";
        private const string TombstonePrefab = "Player_tombstone";
        // A raid fails once none of its members has been on the island for this long, after this long to get there.
        private const long EmptySeconds = 90;
        private const long ArrivalSeconds = 120;

        // Arena key -> the activity fighting there.
        private static readonly Dictionary<string, long> reserved = new Dictionary<string, long>();
        // Activity id -> when one of its members was last seen on its island.
        private static readonly Dictionary<long, long> lastSeen = new Dictionary<long, long>();
        // Arena key -> the clan of the raid that just ended there, and until when: while its members are still on the
        // island (looting, leaving) no other clan's raid may begin there.
        private static readonly Dictionary<string, (long ClanId, long Until)> leaving = new Dictionary<string, (long, long)>();
        private const long LeavingSeconds = 600;

        internal static void Reset() {
            reserved.Clear();
            lastSeen.Clear();
            leaving.Clear();
        }

        internal static bool Ready => ClansConfig.WorldBossArenas.Value && EternalHallApi.IsReady;

        private static string KeyFor(Heightmap.Biome biome) => KeyPrefix + biome.ToString().ToLowerInvariant();

        // The biome's arena island, asked of Eternal Hall the first time. Null (and why) when there is none.
        internal static HallIsland Arena(Heightmap.Biome biome, out string error) {
            error = null;
            string key = KeyFor(biome);
            HallIsland island = EternalHallApi.GetIsland(key);
            if (island != null) { return island; }
            string type = EternalHallApi.IslandTypes().FirstOrDefault(t => string.Equals(t, biome.ToString(), StringComparison.OrdinalIgnoreCase));
            if (type == null) {
                error = "$clans_err_arena_none";
                return null;
            }
            island = EternalHallApi.RequestIsland(type, key, "$clans_arena_name", out string ehError);
            if (island == null) {
                Logger.LogWarning($"Eternal Hall gave no {type} arena island: {ehError}");
                error = "$clans_err_arena_none";
            }
            return island;
        }

        // Holds the arena for the clan's activity. Null when it is held, else why not.
        internal static string Reserve(ClanRecord clan, ActivityInstance activity, HallIsland island) {
            string key = island.OwnerKey;
            if (reserved.TryGetValue(key, out long holder) && holder != activity.Id && ActivityService.IsActiveId(holder)) {
                return "$clans_err_arena_busy";
            }
            if (leaving.TryGetValue(key, out (long ClanId, long Until) left)) {
                ClanRecord was = ClanRules.Clan(left.ClanId);
                if (was != null && was != clan && ClanStore.Now < left.Until && AnyMemberOn(was, key)) { return "$clans_err_arena_busy"; }
                leaving.Remove(key);
            }
            reserved[key] = activity.Id;
            lastSeen[activity.Id] = ClanStore.Now + ArrivalSeconds;
            return null;
        }

        // The fight is over: the arena is free again once the clan's members have left it, and tombstones left there are
        // brought back to the gate.
        internal static void Release(ClanRecord clan, ActivityInstance activity) {
            lastSeen.Remove(activity.Id);
            if (string.IsNullOrEmpty(activity.ArenaKey)) { return; }
            if (reserved.TryGetValue(activity.ArenaKey, out long holder) && holder == activity.Id) { reserved.Remove(activity.ArenaKey); }
            leaving[activity.ArenaKey] = (clan.Id, ClanStore.Now + LeavingSeconds);
            BringTombstonesBack(activity);
        }

        private static void BringTombstonesBack(ActivityInstance activity) {
            HallIsland island = EternalHallApi.GetIsland(activity.ArenaKey);
            if (island == null || ZDOMan.instance == null) { return; }
            int prefab = TombstonePrefab.GetStableHashCode();
            Vector3 gate = new Vector3(activity.GateX, activity.GateY, activity.GateZ);
            float reach = Mathf.Max(island.LandRadius, 100f) + 40f;
            foreach (ZDO zdo in ZDOMan.instance.m_objectsByID.Values.Where(z => z.GetPrefab() == prefab).ToList()) {
                if (Utils.DistanceXZ(zdo.GetPosition(), island.Center) > reach) { continue; }
                zdo.SetOwner(ZDOMan.GetSessionID());
                zdo.SetPosition(gate + new Vector3(UnityEngine.Random.Range(-2f, 2f), 1f, UnityEngine.Random.Range(-2f, 2f)));
                Logger.LogInfo($"Brought a tombstone left on arena {activity.ArenaKey} back to the raid gate.");
            }
        }

        internal static void SendTravel(ClanSender to, ActivityInstance activity) {
            if (to == null) { return; }
            ClanNet.Send(to, Op.ArenaTravel, 0, pkg => {
                pkg.Write(activity.Id);
                pkg.Write(activity.ArenaKey ?? "");
            });
        }

        private static bool AnyMemberOn(ClanRecord clan, string arenaKey) {
            foreach (string account in clan.Members.Keys) {
                ClanSender session = Sessions.Get(account);
                if (session != null && EternalHallApi.GetIslandAt(session.Position)?.OwnerKey == arenaKey) { return true; }
            }
            return false;
        }

        // Whether none of the raid's members has been on its island for a while; a raid nobody is at any more fails.
        internal static bool Abandoned(ClanRecord clan, ActivityInstance activity) {
            if (string.IsNullOrEmpty(activity.ArenaKey)) { return false; }
            long now = ClanStore.Now;
            if (AnyMemberOn(clan, activity.ArenaKey)) {
                lastSeen[activity.Id] = Math.Max(now, lastSeen.TryGetValue(activity.Id, out long seen) ? seen : 0);
                return false;
            }
            if (lastSeen.TryGetValue(activity.Id, out long last) == false) {
                lastSeen[activity.Id] = now;
                return false;
            }
            return now - last >= EmptySeconds;
        }
    }
}
