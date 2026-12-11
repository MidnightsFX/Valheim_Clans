using Clans.Compat;
using Clans.Core;
using Clans.Net;
using Clans.Settings;
using Clans.UI;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Client {
    // The clan hall on this player's side: whether halls exist here, what the server sells, being at Hildir, and the
    // teleports to the hall and back with what may be carried each way (ClansConfig.HallTeleportTo and
    // HallTeleportFrom). Buying is the server's (Server.HallService); where the island is, and the trip there, are
    // Eternal Hall's (Compat.EternalHallApi).
    internal static class ClanHallClient {
        // Where the player stood before going to the hall, per world, in the character's save.
        private const string ReturnKey = "Clans.HallReturn.";
        private const float HildirRange = 15f;
        private const int NamesShown = 4;

        internal sealed class HallOffer {
            internal bool Open;
            internal int Cost;
            internal List<string> Types = new List<string>();
        }

        // Null until the server has answered.
        internal static HallOffer Offer { get; private set; }

        internal static event Action OfferChanged;

        internal static void Init() {
            // Every island's monument sends its user to the Sacrificial Stones with no item checks; on clan halls it
            // leaves the hall under the same rules as the Return button instead.
            EternalHallApi.RegisterMonumentHandler(EternalHallApi.KeyPrefix, "$clans_hall_leave", ownerKey => {
                string refusal = Leave(Player.m_localPlayer);
                if (refusal != null) { Player.m_localPlayer?.Message(MessageHud.MessageType.Center, refusal); }
                return true;
            });
        }

        // Clan halls exist on this server: it runs Eternal Hall (which every player then has too) with halls switched on.
        internal static bool Available => ClanClient.Welcomed && ClansConfig.EnableClanHalls.Value && EternalHallApi.Available
            && (ClanClient.ServerCapabilities & ModPresence.Capability.EternalHall) != 0;

        internal static void ReadOffer(ZPackage pkg) {
            HallOffer offer = new HallOffer { Open = pkg.ReadBool(), Cost = pkg.ReadInt() };
            int count = pkg.ReadInt();
            for (int i = 0; i < count; i++) { offer.Types.Add(pkg.ReadString()); }
            Offer = offer;
            OfferChanged?.Invoke();
        }

        internal static void Reset() {
            Offer = null;
        }

        // An island type (a biome name) as players read it.
        internal static string TypeName(string type) => UiBind.Loc(Server.HallService.TypeToken(type));

        internal static bool IsHildir(Trader trader) {
            return trader != null && (trader.m_name == "$npc_hildir" || Utils.GetPrefabName(trader.gameObject) == "Hildir");
        }

        // Standing by Hildir, where clan halls are sold.
        // The Hall tab asks every second; a nearby Hildir is looked for at most every few seconds.
        internal static bool AtHildir() {
            Player player = Player.m_localPlayer;
            if (player == null) { return false; }
            if (Time.time < hildirCheckedAt + 3f) { return atHildir; }
            hildirCheckedAt = Time.time;
            Vector3 position = player.transform.position;
            atHildir = UnityEngine.Object.FindObjectsByType<Trader>(FindObjectsSortMode.None)
                .Any(t => IsHildir(t) && Vector3.Distance(t.transform.position, position) <= HildirRange);
            return atHildir;
        }

        private static float hildirCheckedAt = float.MinValue;
        private static bool atHildir;

        // Whether this player may buy their clan a hall right now, the place aside.
        internal static bool CanBuy => Available && ClanClient.MyClan != null && ClanClient.MyClan.HasHall == false
            && ClanClient.HasPermission(ClanPermission.ClanHall);

        internal static bool HasHall => Available && ClanClient.MyClan != null && ClanClient.MyClan.HasHall;

        private static string MyKey => EternalHallApi.ClanKey(ClanClient.MyClan?.Id ?? 0);

        // On the clan's own hall island (anywhere in its slot, its sea included).
        internal static bool OnHall(Player player) {
            if (player == null || HasHall == false) { return false; }
            return EternalHallApi.GetIslandAt(player.transform.position)?.OwnerKey == MyKey;
        }

        // Teleports the player to the clan hall, remembering where they were. Returns a message saying why not, or null.
        internal static string GoToHall() {
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead() || player.IsTeleporting()) { return UiBind.Loc("$clans_hall_cannot_now"); }
            if (HasHall == false || EternalHallApi.GetIsland(MyKey) == null) { return UiBind.Loc("$clans_hall_none"); }
            if (OnHall(player)) { return UiBind.Loc("$clans_hall_already_there"); }
            string blocked = Blocked(player, ClansConfig.HallTeleportTo.Value);
            if (blocked != null) { return UiBind.Loc("$clans_hall_blocked_to", blocked); }

            Vector3 from = player.transform.position;
            float yaw = player.transform.rotation.eulerAngles.y;
            if (EternalHallApi.TravelTo(MyKey) == false) { return UiBind.Loc("$clans_hall_cannot_now"); }
            ReturnPoint.Set(player, ReturnKey, from, yaw);
            player.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_hall_traveling"));
            return null;
        }

        // The Return button: from the clan's own hall back to where the player came from, or their spawn point.
        // Returns a message saying why not, or null.
        internal static string LeaveHall() {
            Player player = Player.m_localPlayer;
            if (player != null && OnHall(player) == false) { return UiBind.Loc("$clans_hall_not_there"); }
            return Leave(player);
        }

        // Leaving a clan hall, by the Return button or the island's monument (any clan's, for a visitor).
        private static string Leave(Player player) {
            if (player == null || player.IsDead() || player.IsTeleporting()) { return UiBind.Loc("$clans_hall_cannot_now"); }
            string blocked = Blocked(player, ClansConfig.HallTeleportFrom.Value);
            if (blocked != null) { return UiBind.Loc("$clans_hall_blocked_from", blocked); }

            Vector3 target;
            Quaternion facing;
            if (ReturnPoint.TryGet(player, ReturnKey, out Vector3 back, out float yaw)) {
                target = back;
                facing = Quaternion.Euler(0f, yaw, 0f);
            } else if (TryGetSpawnPoint(out Vector3 spawn)) {
                target = spawn;
                facing = player.transform.rotation;
            } else {
                return UiBind.Loc("$clans_hall_no_return");
            }
            if (player.TeleportTo(target, facing, distantTeleport: true) == false) { return UiBind.Loc("$clans_hall_cannot_now"); }
            ReturnPoint.Clear(player, ReturnKey);
            player.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_hall_returning"));
            return null;
        }

        // What the rule does not let the player carry, as a short list of names; null when everything may go.
        internal static string Blocked(Player player, HallItemRule rule) {
            if (rule == HallItemRule.AllItems) { return null; }
            bool teleportAll = ZoneSystem.instance != null && ZoneSystem.instance.GetGlobalKey(GlobalKeys.TeleportAll);
            List<string> names = new List<string>();
            foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems()) {
                bool allowed = item.m_shared.m_teleportable || teleportAll;
                if (rule == HallItemRule.EquipmentAndFood) { allowed &= IsEquipmentOrFood(item); }
                if (allowed) { continue; }
                string name = Localization.instance != null ? Localization.instance.Localize(item.m_shared.m_name) : item.m_shared.m_name;
                if (names.Contains(name) == false) { names.Add(name); }
            }
            if (names.Count == 0) { return null; }
            string shown = string.Join(", ", names.Take(NamesShown));
            return names.Count > NamesShown ? UiBind.Loc("$clans_hall_blocked_more", shown, names.Count - NamesShown) : shown;
        }

        // Weapons, armor and the rest of what a player wears or wields (ammo and tools included), food and potions.
        private static bool IsEquipmentOrFood(ItemDrop.ItemData item) {
            return item.IsEquipable() || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable;
        }

        // Where the player spawns: their bed, or the Sacrificial Stones.
        private static bool TryGetSpawnPoint(out Vector3 point) {
            point = Vector3.zero;
            PlayerProfile profile = Game.instance != null ? Game.instance.GetPlayerProfile() : null;
            if (profile != null && profile.HaveCustomSpawnPoint()) {
                point = profile.GetCustomSpawnPoint();
                return true;
            }
            if (ZoneSystem.instance != null && Game.instance != null && ZoneSystem.instance.GetLocationIcon(Game.instance.m_StartLocation, out Vector3 temple)) {
                point = temple + Vector3.up * 2f;
                return true;
            }
            return false;
        }

        // Members who may buy the clan a hall see it on Hildir, and alt-use on her opens the Hall tab.
        private static bool OffersHall(Trader trader) => IsHildir(trader) && CanBuy;

        [HarmonyPatch(typeof(Trader), nameof(Trader.GetHoverText))]
        private static class HoverPatch {
            private static void Postfix(Trader __instance, ref string __result) {
                if (OffersHall(__instance) == false) { return; }
                // The same key vanilla's hover texts name for alt-use.
                string alt = ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive() ? "$KEY_AltKeys" : "$KEY_AltPlace";
                __result += Localization.instance.Localize($"\n[<color=yellow><b>{alt} + $KEY_Use</b></color>] $clans_hall_hildir_hover");
            }
        }

        [HarmonyPatch(typeof(Trader), nameof(Trader.Interact))]
        private static class InteractPatch {
            private static bool Prefix(Trader __instance, bool hold, bool alt) {
                if (hold || alt == false || OffersHall(__instance) == false) { return true; }
                ClansWindow.Open("hall");
                return false;
            }
        }
    }
}
