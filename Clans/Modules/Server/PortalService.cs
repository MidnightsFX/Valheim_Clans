using Clans.Core;
using Clans.Gameplay;
using Clans.Net;
using Clans.Server.Model;
using Clans.Settings;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace Clans.Server {
    // Makes a portal a clan's or public again, and keeps vanilla from linking a guild portal to a stranger's
    // (GuildPortal).
    internal static class PortalService {
        // How far from the portal the sender may stand, allowing for a position up to two seconds old.
        private const float ChangeRange = 30f;

        internal static void Register() {
            ClanNet.RegisterServer(Op.SetGuildPortal, OnSetGuild);
        }

        // Vanilla links portals while the world loads, before the clans file is read: no clan is gone yet then.
        internal static bool ClanGone(long clanId) => ClanStore.State != null && ClanRules.Clan(clanId) == null;

        internal static bool IsPortal(ZDO zdo) {
            GameObject prefab = zdo != null ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null;
            return prefab != null && prefab.GetComponent<TeleportWorld>() != null;
        }

        private static void OnSetGuild(ServerRequest request) {
            ZDOID id = request.Body.ReadZDOID();
            bool guild = request.Body.ReadBool();
            ClanSender sender = request.Sender;
            ZDO zdo = ZDOMan.instance.GetZDO(id);
            if (IsPortal(zdo) == false || Vector3.Distance(zdo.GetPosition(), sender.Position) > ChangeRange) {
                request.Fail("$clans_err_portal_not_found");
                return;
            }
            ClanRecord clan = ClanRules.ClanOf(sender.Account);
            long clanId = clan?.Id ?? 0L;
            long portalClan = GuildPortal.ClanOf(zdo, ClanGone);
            bool manages = ClanRules.Can(clan, sender.Account, ClanPermission.ManagePortals);
            bool allowed = guild ? GuildPortal.MayClaim(portalClan, clanId, manages) : GuildPortal.MayChange(portalClan, clanId, manages);
            // The mod that has taken the switch over knows of portals that are neither public nor a clan's.
            if (allowed == false || GuildPortal.SwitchHandled || ClansConfig.EnableGuildPortals.Value == false) {
                request.Fail("$clans_err_no_permission");
                return;
            }
            bool unlinked = SetClan(zdo, guild ? clanId : 0L);
            Logger.LogInfo($"{sender} made the portal at {zdo.GetPosition()} {(guild ? clan.Name + "'s" : "public")}.");
            request.Ok(pkg => pkg.Write(unlinked));
        }

        // Returns whether that cost the portal its link. Vanilla finds both ends another within five seconds.
        internal static bool SetClan(ZDO zdo, long clanId) {
            zdo.SetOwner(ZDOMan.GetSessionID());
            GuildPortal.SetClan(zdo, clanId);
            // Portals are saved apart from the rest of the world, and only a changed link marks them for saving.
            ZDOMan.instance.SetDirtyPortals();
            ZDOMan.instance.ForceSendZDO(zdo.m_uid);
            ZDO other = ZDOMan.instance.GetZDO(zdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal));
            if (other == null || GuildPortal.MayLink(zdo, other, ClanGone)) { return false; }
            // A pair vanilla has only just made would be linked again on its next pass.
            Game.instance.ClearCurrentlyConnectingPortals();
            Game.instance.SetConnection(zdo, ZDOID.None, true);
            Game.instance.SetConnection(other, ZDOID.None, true);
            return true;
        }

        [HarmonyPatch(typeof(Game), "FindRandomUnconnectedPortal")]
        private static class LinkPatch {
            private static void Prefix(ref List<ZDO> portals, ZDO skip, string tag) {
                if (ClansConfig.EnableGuildPortals.Value == false) { return; }
                portals = portals.FindAll(p => p.GetString(ZDOVars.s_tag) == tag && GuildPortal.MayLink(skip, p, ClanGone));
            }
        }
    }
}
