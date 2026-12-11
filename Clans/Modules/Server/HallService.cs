using Clans.Compat;
using Clans.Core;
using Clans.Net;
using Clans.Server.Model;
using Clans.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Server {
    // Clan halls: a clan buys one Eternal Hall island at Hildir, paid from its treasury. Eternal Hall holds the island
    // for the clan's key (clans:<id>, Compat.EternalHallApi.ClanKey) and knows where it is; the clan's record says it
    // paid for one and of which type. One hall per clan, given back to Eternal Hall when the clan disbands.
    internal static class HallService {
        // Hildir's camp, the location she stands in.
        private const string HildirLocation = "Hildir_camp";

        // Whether the saved halls were checked against Eternal Hall this session (done once it is ready).
        private static bool reconciled;

        internal static void Register() {
            ClanNet.RegisterServer(Op.HallOffer, OnHallOffer);
            ClanNet.RegisterServer(Op.BuyHall, OnBuyHall);
        }

        internal static void Reset() {
            reconciled = false;
        }

        internal static bool Open => ClansConfig.EnableClanHalls.Value && EternalHallApi.IsReady;

        internal static void Housekeeping(long now) {
            if (reconciled == false && EternalHallApi.IsReady) {
                reconciled = true;
                Reconcile();
            }
        }

        // Brings the clans' records and Eternal Hall's islands into line, once per session: a hall Eternal Hall lost is
        // asked for again (the clan paid for it), and an island held for a clan without a record becomes its hall. An
        // island held for a clan that no longer exists is only reported: a clans file that failed to load looks the
        // same, and giving those islands back would take every clan's hall.
        private static void Reconcile() {
            Dictionary<string, HallIsland> held = EternalHallApi.GetIslands(EternalHallApi.KeyPrefix)
                .GroupBy(i => i.OwnerKey).ToDictionary(g => g.Key, g => g.First());
            foreach (ClanRecord clan in ClanStore.State.Clans.Values) {
                string key = EternalHallApi.ClanKey(clan.Id);
                held.TryGetValue(key, out HallIsland island);
                held.Remove(key);
                if (clan.Hall == null) {
                    if (island == null) { continue; }
                    clan.Hall = new ClanHallRecord { IslandId = island.Id, Type = island.Type };
                    Logger.LogWarning($"Eternal Hall holds a {island.Type} island for clan '{clan.Name}', which had no hall on record; it is now the clan's hall.");
                } else if (island == null) {
                    island = EternalHallApi.RequestIsland(clan.Hall.Type, key, clan.Name, out string error);
                    if (island == null) {
                        Logger.LogWarning($"Eternal Hall holds no island for clan '{clan.Name}', and could not give it another {clan.Hall.Type} island ({error}). The clan keeps its hall on record.");
                        continue;
                    }
                    Logger.LogWarning($"Eternal Hall held no island for clan '{clan.Name}'; it was given another {island.Type} island.");
                    clan.Hall.IslandId = island.Id;
                } else {
                    clan.Hall.IslandId = island.Id;
                    clan.Hall.Type = island.Type;
                }
                Broadcaster.MarkDetail(clan.Id);
                ClanStore.MarkDirty();
            }
            foreach (HallIsland orphan in held.Values) {
                Logger.LogWarning($"Eternal Hall holds island {orphan.Id} for {orphan.OwnerKey}, a clan this world's clans file does not have. It was left as it is.");
            }
        }

        internal static void OnClanDisbanded(ClanRecord clan) {
            if (clan.Hall != null) { EternalHallApi.ReleaseIsland(EternalHallApi.ClanKey(clan.Id)); }
        }

        // Whether the player is at Hildir's camp, as far as the server can tell. A world without the camp has no
        // Hildir to buy from.
        private static bool AtHildir(ClanSender sender) {
            if (ZoneSystem.instance == null) { return false; }
            Vector3 position = sender.Position;
            return ZoneSystem.instance.FindClosestLocation(HildirLocation, position, out ZoneSystem.LocationInstance camp)
                && Utils.DistanceXZ(camp.m_position, position) <= ClansConfig.ClanHallHildirRange.Value;
        }

        // What can be bought: open (bool), cost (int), then the island types.
        private static void OnHallOffer(ServerRequest request) {
            bool open = Open;
            List<string> types = open ? EternalHallApi.IslandTypes() : new List<string>();
            request.Ok(pkg => {
                pkg.Write(open);
                pkg.Write(ClansConfig.ClanHallCost.Value);
                pkg.Write(types.Count);
                foreach (string type in types) { pkg.Write(type); }
            });
        }

        private static void OnBuyHall(ServerRequest request) {
            string requested = request.Body.ReadString();
            if (ClansConfig.EnableClanHalls.Value == false) { request.Fail("$clans_err_hall_off"); return; }
            if (EternalHallApi.IsReady == false) { request.Fail("$clans_err_hall_unavailable"); return; }
            ClanRecord clan = ClanRules.ClanOf(request.Sender.Account);
            if (clan == null) { request.Fail("$clans_err_not_in_clan"); return; }
            if (ClanRules.Can(clan, request.Sender.Account, ClanPermission.ClanHall) == false) { request.Fail("$clans_err_no_permission"); return; }
            if (clan.Hall != null) { request.Fail("$clans_err_hall_owned"); return; }
            string type = EternalHallApi.IslandTypes().FirstOrDefault(t => string.Equals(t, requested, StringComparison.OrdinalIgnoreCase));
            if (type == null) { request.Fail("$clans_err_hall_no_such_type", requested ?? ""); return; }
            int cost = ClansConfig.ClanHallCost.Value;
            if (clan.Treasury < cost) { request.Fail("$clans_err_treasury_low", clan.Treasury.ToString()); return; }
            if (AtHildir(request.Sender) == false) { request.Fail("$clans_err_hall_not_at_hildir"); return; }

            HallIsland island = EternalHallApi.RequestIsland(type, EternalHallApi.ClanKey(clan.Id), clan.Name, out string error);
            if (island == null) {
                Logger.LogWarning($"Eternal Hall gave clan '{clan.Name}' no {type} island: {error}");
                request.Fail(error == "no_room" ? "$clans_err_hall_no_room" : "$clans_err_hall_failed", error ?? "");
                return;
            }
            string buyer = request.Sender.CharacterName;
            if (cost > 0) { ClanRules.AddTreasury(clan, -cost); }
            clan.Hall = new ClanHallRecord { IslandId = island.Id, Type = island.Type, BoughtBy = buyer, BoughtUtc = ClanStore.Now };
            ClanRules.Log(clan, "$clans_log_hall_bought", buyer, TypeToken(island.Type), cost.ToString());
            ClanService.NotifyClan(clan, request.Sender.Account, "$clans_notice_hall_bought", buyer, TypeToken(island.Type));
            Broadcaster.MarkDetail(clan.Id);
            ClanStore.MarkDirty();
            Logger.LogInfo($"{buyer} bought clan '{clan.Name}' a {island.Type} hall (island {island.Id}) for {cost} coins.");
            request.Ok();
        }

        // An island type (a biome name) as a token players' games translate, for logs and notices.
        internal static string TypeToken(string type) {
            return Enum.TryParse(type, true, out Heightmap.Biome biome) ? "$biome_" + biome.ToString().ToLowerInvariant() : type ?? "";
        }

        // Takes a clan's hall away and gives its island back to Eternal Hall (clans-admin hall).
        internal static void Remove(ClanRecord clan, string byName) {
            if (clan.Hall == null) { return; }
            EternalHallApi.ReleaseIsland(EternalHallApi.ClanKey(clan.Id));
            clan.Hall = null;
            ClanRules.Log(clan, "$clans_log_hall_removed", byName ?? "");
            Broadcaster.MarkDetail(clan.Id);
            ClanStore.MarkDirty();
        }
    }
}
