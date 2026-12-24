using Clans.Settings;
using System;

namespace Clans.Gameplay {
    // A portal a clan has made its own: the rules the client (Client.PortalLock) and the server (Server.PortalService)
    // share. Its members go through it, and its ranks with ManagePortals change it: its tag, whose it is and taking it
    // down. Any other portal is public here. Portals kept to their builder are Adjustable Portals' business.
    internal static class GuildPortal {
        private static readonly int ClanHash = ClansPrefabs.ClanKey.GetStableHashCode();

        // Set by a mod with its own kinds of portal (Clans.API.HandlePortalSwitch).
        private static Func<bool> switchHandled;

        internal static void HandleSwitch(Func<bool> handled) => switchHandled = handled;

        internal static bool SwitchHandled => switchHandled != null && switchHandled();

        // The clan the portal belongs to, 0 for a public one. When the clan is gone it is public again.
        internal static long ClanOf(ZDO portal, Func<long, bool> clanGone) {
            if (portal == null || ClansConfig.EnableGuildPortals.Value == false) { return 0L; }
            long clanId = portal.GetLong(ClanHash, 0L);
            return clanId != 0 && clanGone(clanId) == false ? clanId : 0L;
        }

        // By the world object's owner only.
        internal static void SetClan(ZDO portal, long clanId) => portal.Set(ClanHash, clanId);

        internal static bool MayUse(long portalClan, long userClan) => portalClan == 0 || portalClan == userClan;

        internal static bool MayChange(long portalClan, long userClan, bool managesPortals) {
            return portalClan == 0 || (portalClan == userClan && managesPortals);
        }

        // Make it their own clan's.
        internal static bool MayClaim(long portalClan, long userClan, bool managesPortals) {
            return userClan != 0 && managesPortals && ClansConfig.EnableGuildPortals.Value && MayUse(portalClan, userClan);
        }

        // Vanilla links any two portals with one tag, so a stranger's "home" could take the place of the clan's own.
        // A guild portal links only within its clan or to its builder's other portals.
        internal static bool MayLink(ZDO a, ZDO b, Func<long, bool> clanGone) {
            if (ClanOf(a, clanGone) == ClanOf(b, clanGone)) { return true; }
            long builder = a.GetLong(ZDOVars.s_creator, 0L);
            return builder != 0 && builder == b.GetLong(ZDOVars.s_creator, 0L);
        }
    }
}
