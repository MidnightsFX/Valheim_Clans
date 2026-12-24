using Clans.Core;
using Clans.Gameplay;
using Clans.Net;
using Clans.Settings;
using Clans.UI;
using HarmonyLib;

namespace Clans.Client {
    // Guild portals as this player finds them: who may go through, set the tag, take one down, and switch one between
    // public and their clan's with alt-use. Each client checks its own player, as with tombstones; the server checks a
    // switch (Server.PortalService). The rules are in GuildPortal.
    internal static class PortalLock {
        private static long MyClan => ClanClient.Me.ClanId;

        private static bool Manages => ClanClient.HasPermission(ClanPermission.ManagePortals);

        internal static bool ClanGone(long clanId) => ClanClient.HasDirectory && ClanClient.Clan(clanId) == null;

        private static long ClanOf(ZDO portal) => GuildPortal.ClanOf(portal, ClanGone);

        private static ZDO ZdoOf(TeleportWorld portal) {
            ZNetView view = portal != null ? portal.m_nview : null;
            return view != null && view.IsValid() ? view.GetZDO() : null;
        }

        private static string ClanName(long clanId) => ClanClient.Clan(clanId)?.Name ?? "?";

        private static bool MayChange(ZDO portal) => GuildPortal.MayChange(ClanOf(portal), MyClan, Manages);

        // What the portal is for this player to switch it to: true their clan's, false public, null neither.
        private static bool? Next(long portalClan) {
            if (portalClan != 0) { return GuildPortal.MayChange(portalClan, MyClan, Manages) ? false : (bool?)null; }
            return GuildPortal.MayClaim(portalClan, MyClan, Manages) ? true : (bool?)null;
        }

        // For a player who may not use it, or may but not change it.
        private static string Refusal(long portalClan) {
            return GuildPortal.MayUse(portalClan, MyClan)
                ? UiBind.Loc("$clans_err_no_permission")
                : UiBind.Loc("$clans_portal_locked", ClanName(portalClan));
        }

        // The clan that keeps this player from going through, 0 when none does. Both ends count: a public portal can
        // lead to its builder's guild one.
        private static long Barrier(TeleportWorld portal, bool linked = true) {
            ZDO zdo = ZdoOf(portal);
            long near = ClanOf(zdo);
            if (GuildPortal.MayUse(near, MyClan) == false) { return near; }
            if (linked == false || zdo == null) { return 0L; }
            long far = ClanOf(ZDOMan.instance.GetZDO(zdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal)));
            return GuildPortal.MayUse(far, MyClan) ? 0L : far;
        }

        private static bool Refuse(Humanoid player, long portalClan) {
            player.Message(MessageHud.MessageType.Center, Refusal(portalClan));
            return false;
        }

        private static void Switch(TeleportWorld portal, bool guild) {
            ZDOID id = ZdoOf(portal).m_uid;
            ClanRequests.Send(Op.SetGuildPortal, pkg => {
                pkg.Write(id);
                pkg.Write(guild);
            }, result => {
                if (result.Ok == false) {
                    ClanNotices.ShowError(result.Message());
                    return;
                }
                string text = guild ? UiBind.Loc("$clans_portal_guild", ClanName(MyClan)) : UiBind.Loc("$clans_portal_public");
                if (result.Extra.ReadBool()) { text += "\n" + UiBind.Loc("$clans_portal_unlinked"); }
                if (Player.m_localPlayer != null) { Player.m_localPlayer.Message(MessageHud.MessageType.Center, text); }
            });
        }

        [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.GetHoverText))]
        private static class HoverPatch {
            private static void Postfix(TeleportWorld __instance, ref string __result) {
                ZDO zdo = ZdoOf(__instance);
                if (zdo == null || ClansConfig.EnableGuildPortals.Value == false) { return; }
                long clan = ClanOf(zdo);
                if (MayChange(zdo) == false) {
                    string prompt = "\n" + Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $piece_portal_settag");
                    __result = __result.Replace(prompt, "");
                }
                if (clan != 0) { __result += Line(UiBind.Loc("$clans_portal_guild", ClanName(clan))); }
                if (GuildPortal.SwitchHandled) { return; }
                if (clan == 0) { __result += Line(UiBind.Loc("$clans_portal_public")); }
                bool? next = Next(clan);
                if (next == null) { return; }
                // The same key vanilla's hover texts name for alt-use.
                string alt = ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive() ? "$KEY_AltKeys" : "$KEY_AltPlace";
                string make = next.Value ? "$clans_portal_make_guild" : "$clans_portal_make_public";
                __result += Localization.instance.Localize($"\n[<color=yellow><b>{alt} + $KEY_Use</b></color>] {make}");
            }

            private static string Line(string text) => "\n<color=#B4B4B4>" + text + "</color>";
        }

        [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Interact))]
        private static class InteractPatch {
            private static bool Prefix(TeleportWorld __instance, Humanoid human, bool hold, bool alt, ref bool __result) {
                // A ward turns strangers away first, with vanilla's own message.
                if (hold || human != Player.m_localPlayer || PrivateArea.CheckAccess(__instance.transform.position, 0f, false) == false) { return true; }
                ZDO zdo = ZdoOf(__instance);
                if (MayChange(zdo) == false) {
                    __result = true;
                    return Refuse(human, ClanOf(zdo));
                }
                bool? next = alt && zdo != null && GuildPortal.SwitchHandled == false ? Next(ClanOf(zdo)) : null;
                if (next == null) { return true; }
                Switch(__instance, next.Value);
                __result = true;
                return false;
            }
        }

        // It can become a clan's while the tag is being typed.
        [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.SetText))]
        private static class SetTextPatch {
            private static bool Prefix(TeleportWorld __instance) {
                ZDO zdo = ZdoOf(__instance);
                return MayChange(zdo) || Refuse(Player.m_localPlayer, ClanOf(zdo));
            }
        }

        [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Teleport))]
        private static class TeleportPatch {
            private static bool Prefix(TeleportWorld __instance, Player player) {
                if (player != Player.m_localPlayer) { return true; }
                long barrier = Barrier(__instance);
                return barrier == 0 || Refuse(player, barrier);
            }
        }

        // Keeps the portal dark for a player it will not take, and stops mods that ask this before they charge for a
        // trip (Adjustable Portals' fuel): BepInEx's Harmony runs their Teleport prefixes even when ours refuses.
        // A mod that answers in vanilla's place (Adjustable Portals' destination pickers) sends the player somewhere
        // other than the linked portal, so then only this end counts.
        [HarmonyPatch(typeof(TeleportWorld), "TargetFound")]
        private static class TargetFoundPatch {
            private static void Postfix(TeleportWorld __instance, bool __runOriginal, ref bool __result) {
                if (__result && Player.m_localPlayer != null && Barrier(__instance, linked: __runOriginal) != 0) { __result = false; }
            }
        }

        // Otherwise a stranger could take the portal down and build their own in its place.
        [HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
        private static class RemovePatch {
            private static bool Prefix(Player __instance, Piece piece, ref bool __result) {
                if (piece == null || __instance != Player.m_localPlayer) { return true; }
                ZDO zdo = ZdoOf(piece.GetComponent<TeleportWorld>());
                if (MayChange(zdo)) { return true; }
                __result = false;
                return Refuse(__instance, ClanOf(zdo));
            }
        }
    }
}
