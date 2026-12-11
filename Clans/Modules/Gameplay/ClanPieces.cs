using Clans.Client;
using HarmonyLib;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Clans.Gameplay {
    // Building pieces only clan members may build (clan banners, the Guild Hall's pieces). Each has a rule: whether the
    // hammer lists it for this player, and why it cannot be placed at a spot (null when it can). The menu follows the
    // player's clan, rank and hall, and placing asks the rule again, should a ghost outlast a change.
    //
    // Guild Hall pieces are also kept from harm: neither weapons and creatures nor wear (lost support, ash, snow)
    // damage them, and only the ranks that tend the clan's hearth may take them down. What is in them lives in the
    // clan's record, not in the piece.
    internal static class ClanPieces {
        private sealed class Rule {
            internal Piece Piece;
            internal Func<bool> Listed;
            internal Func<Vector3, string> Refuse;
            // Why it cannot be placed while it is not listed (a ghost that outlasted a change).
            internal Func<string> Unlisted;
            internal bool Protected;
        }

        private static readonly List<Rule> rules = new List<Rule>();
        private static readonly HashSet<string> protectedPrefabs = new HashSet<string>();
        private static string menuState = "";

        private static readonly AccessTools.FieldRef<Player, GameObject> Ghost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");

        internal static void Init() {
            ClanClient.DirectoryChanged += RefreshMenu;
            ClanClient.AccountChanged += RefreshMenu;
            ClanClient.DetailChanged += RefreshMenu;
        }

        // protect: a Guild Hall piece (no damage, removed only by the clan's hearth tenders).
        internal static void Add(Piece piece, Func<bool> listed, Func<Vector3, string> refuse, bool protect, Func<string> unlisted = null) {
            if (piece == null) { return; }
            rules.Add(new Rule { Piece = piece, Listed = listed, Refuse = refuse, Unlisted = unlisted, Protected = protect });
            if (protect) { protectedPrefabs.Add(piece.gameObject.name); }
        }

        private static Rule Of(Piece piece) {
            if (piece == null) { return null; }
            foreach (Rule rule in rules) {
                if (rule.Piece == piece) { return rule; }
            }
            return null;
        }

        internal static bool IsProtected(GameObject go) => go != null && protectedPrefabs.Contains(Utils.GetPrefabName(go));

        internal static void RefreshMenu() {
            if (rules.Count == 0 || GUIManager.IsHeadless()) { return; }
            StringBuilder state = new StringBuilder();
            foreach (Rule rule in rules) { state.Append(rule.Listed() ? '1' : '0'); }
            string now = state.ToString();
            if (now == menuState) { return; }
            menuState = now;
            Player player = Player.m_localPlayer;
            if (player != null) { player.UpdateAvailablePiecesList(); }
        }

        [HarmonyPatch(typeof(PieceTable), nameof(PieceTable.UpdateAvailable))]
        private static class MenuPatch {
            private static void Postfix(PieceTable __instance) {
                foreach (Rule rule in rules) {
                    if (rule.Listed()) { continue; }
                    if (__instance.m_availablePieces.Remove(rule.Piece) == false) { continue; }
                    foreach (List<Piece> category in __instance.m_availablePiecesByCategory) { category.Remove(rule.Piece); }
                }
            }
        }

        // Also keeps every piece off the World Boss arenas: the fight's totem is the server's, and an island shared by
        // every clan's raids is no place for a base.
        [HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
        private static class PlacePatch {
            private static bool Prefix(Player __instance, Piece piece, ref bool __result) {
                GameObject ghost = Ghost(__instance);
                Vector3 at = ghost != null ? ghost.transform.position : __instance.transform.position;
                Rule rule = Of(piece);
                string refusal = OnArena(at) ? "$clans_arena_no_building"
                    : rule == null ? null
                    : rule.Listed() ? rule.Refuse(at) : rule.Unlisted?.Invoke() ?? "$clans_piece_need_clan";
                if (refusal == null) { return true; }
                __instance.Message(MessageHud.MessageType.Center, refusal);
                __result = false;
                return false;
            }
        }

        private static bool OnArena(Vector3 at) {
            string key = Compat.EternalHallApi.GetIslandAt(at)?.OwnerKey;
            return key != null && key.StartsWith(Server.ArenaService.KeyPrefix, StringComparison.Ordinal);
        }

        [HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
        private static class RemovePatch {
            private static bool Prefix(Player __instance, Piece piece, ref bool __result) {
                if (piece == null || IsProtected(piece.gameObject) == false || GuildHall.MayTend(piece)) { return true; }
                __instance.Message(MessageHud.MessageType.Center, "$clans_piece_cannot_remove");
                __result = false;
                return false;
            }
        }

        // Runs on the piece's owner, where damage is applied.
        [HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
        private static class DamagePatch {
            private static bool Prefix(WearNTear __instance) => IsProtected(__instance.gameObject) == false;
        }

        // Wear (lost support, ash and lava, heavy snow) damages a piece without an RPC.
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.ApplyDamage))]
        private static class WearPatch {
            private static bool Prefix(WearNTear __instance, ref bool __result) {
                if (IsProtected(__instance.gameObject) == false) { return true; }
                __result = false;
                return false;
            }
        }
    }
}
