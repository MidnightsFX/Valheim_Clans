using Clans.Compat;
using Clans.Net;
using Clans.Server;
using Clans.UI;
using UnityEngine;

namespace Clans.Client {
    // World Boss raids on arena islands, on this player's side: going over when the fight begins (or through the raid
    // gate while it runs), and coming back by the island's monument to where they left, which is the gate.
    internal static class ArenaClient {
        private const string ReturnKey = "Clans.ArenaReturn.";

        internal static void Init() {
            ClanNet.RegisterClient(Op.ArenaTravel, OnTravel);
            // Every island's monument sends its user to the Sacrificial Stones; on an arena it goes back to the gate.
            EternalHallApi.RegisterMonumentHandler(ArenaService.KeyPrefix, "$clans_arena_leave", ownerKey => Leave(Player.m_localPlayer));
        }

        private static void OnTravel(uint reqId, ZPackage body) {
            body.ReadLong();
            Enter(body.ReadString());
        }

        // Over to the arena, remembering where the player stood (the raid gate) to come back to.
        internal static void Enter(string arenaKey) {
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead() || player.IsTeleporting() || string.IsNullOrEmpty(arenaKey)) { return; }
            if (EternalHallApi.GetIslandAt(player.transform.position)?.OwnerKey != arenaKey) {
                ReturnPoint.Set(player, ReturnKey, player.transform.position, player.transform.rotation.eulerAngles.y);
            }
            if (EternalHallApi.TravelTo(arenaKey) == false) {
                player.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_hall_cannot_now"));
                return;
            }
            player.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_arena_entering"));
        }

        // Whether the player went back; when not, the monument does what it does on any island.
        private static bool Leave(Player player) {
            if (player == null || player.IsDead() || player.IsTeleporting()) { return false; }
            if (ReturnPoint.TryGet(player, ReturnKey, out Vector3 back, out float yaw) == false) { return false; }
            if (player.TeleportTo(back, Quaternion.Euler(0f, yaw, 0f), distantTeleport: true) == false) { return false; }
            ReturnPoint.Clear(player, ReturnKey);
            player.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_arena_returning"));
            return true;
        }
    }
}
