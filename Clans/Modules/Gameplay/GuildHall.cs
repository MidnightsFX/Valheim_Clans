using Clans.Client;
using Clans.Core;
using Clans.Net;
using Clans.Settings;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Clans.Gameplay {
    // The Guild Hall's pieces on this player's side: registering them, and where this player's hall is. The server
    // decides whether a hall is lit (Server.HearthService); clients follow the clan directory and their own clan's
    // detail.
    internal static class GuildHall {
        internal static void Register() {
            RegisterHearth();
            RegisterChest(ClansPrefabs.GuildChest, "piece_chest", "$clans_chest", "$clans_chest_description", coffer: false);
            RegisterChest(ClansPrefabs.GuildCoffer, "piece_chest_private", "$clans_coffer", "$clans_coffer_description", coffer: true);
            GuildKitchen.Register();
        }

        // A copy of a vanilla chest that opens the clan's storage, or its treasury. It holds nothing itself.
        private static void RegisterChest(string name, string vanilla, string displayName, string description, bool coffer) {
            CustomPiece piece = new CustomPiece(name, vanilla, "Hammer");
            if (piece.PiecePrefab == null || piece.Piece == null) {
                Logger.LogError($"Could not copy {vanilla} for {name}.");
                return;
            }
            piece.Piece.m_name = displayName;
            piece.Piece.m_description = description;
            foreach (Container container in piece.PiecePrefab.GetComponentsInChildren<Container>(true)) { Object.DestroyImmediate(container); }
            piece.PiecePrefab.AddComponent<GuildChest>().Coffer = coffer;
            PieceManager.Instance.AddPiece(piece);
            ClanPieces.Add(piece.Piece, coffer ? (System.Func<bool>)CanBuildInHall : CanBuildChest, RefuseOutsideHall, protect: true);
        }

        // The pieces that only work inside the clan's lit hall are built there.
        private static bool CanBuildInHall() => ClanClient.InClan && ClanClient.MyClan != null && ClanClient.MyClan.HasHearth;

        private static bool CanBuildChest() => ClansConfig.EnableStorage.Value && CanBuildInHall();

        internal static string RefuseOutsideHall(Vector3 point) => InMyLitHall(point) ? null : "$clans_err_outside_hall";

        // A copy of the vanilla hearth that burns by itself while its hall is lit, and goes out when it is not.
        private static void RegisterHearth() {
            CustomPiece piece = new CustomPiece(ClansPrefabs.GuildHearth, "hearth", "Hammer");
            if (piece.PiecePrefab == null || piece.Piece == null) {
                Logger.LogError("Could not copy the vanilla hearth for the Guild Hearth.");
                return;
            }
            piece.Piece.m_name = "$clans_hearth";
            piece.Piece.m_description = "$clans_hearth_description";
            GuildHearth hearth = piece.PiecePrefab.AddComponent<GuildHearth>();
            Fireplace fire = piece.PiecePrefab.GetComponent<Fireplace>();
            if (fire != null) {
                hearth.TakeFire(fire);
                Object.DestroyImmediate(fire);
            }
            UseHearthModel(piece);
            PieceManager.Instance.AddPiece(piece);
            ClanPieces.Add(piece.Piece, CanBuildHearth, _ => null, protect: true, unlisted: WhyNoHearth);
        }

        // The forged hearth in place of vanilla's stones. Its fire, warmth, light and sound stay. Vanilla's stones go
        // (new, worn and broken stay empty, as WearNTear switches between them), and so do the logs and ash bed in its
        // fire, its fragments, box collider, snap points and LOD group.
        private static void UseHearthModel(CustomPiece piece) {
            Transform root = piece.PiecePrefab.transform;
            if (ClanModels.Add(ClanModels.GuildHearth, root) == null) { return; }
            foreach (string path in new[] { "new", "worn", "broken", "_enabled", "_enabled_high/ashbed" }) {
                ClanModels.ClearMeshes(root.Find(path));
            }
            for (int i = root.childCount - 1; i >= 0; i--) {
                Transform child = root.GetChild(i);
                if (child.name == "collider" || child.name == "HearthNew_Destruction" || child.name.StartsWith("$hud_snappoint")) {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
            LODGroup lods = root.GetComponent<LODGroup>();
            if (lods != null) { Object.DestroyImmediate(lods); }
            WearNTear wear = root.GetComponent<WearNTear>();
            if (wear != null) { wear.m_fragmentRoots = new GameObject[0]; }
            try {
                piece.Piece.m_icon = RenderManager.Instance.Render(piece.PiecePrefab, RenderManager.IsometricRotation);
            } catch (System.Exception e) {
                Logger.LogWarning($"Could not draw the Guild Hearth's icon; it keeps vanilla's: {e.Message}");
            }
        }

        private static bool CanBuildHearth() {
            return ClanClient.InClan && ClanClient.HasPermission(ClanPermission.UpgradeClan) && (ClanClient.MyClan == null || ClanClient.MyClan.HasHearth == false);
        }

        private static string WhyNoHearth() {
            if (ClanClient.InClan == false) { return "$clans_piece_need_clan"; }
            if (ClanClient.HasPermission(ClanPermission.UpgradeClan) == false) { return "$clans_err_no_permission"; }
            return "$clans_err_hearth_exists";
        }

        internal static float MyRadius {
            get {
                ClanDetailInfo clan = ClanClient.MyClan;
                return clan != null ? ClansSettings.Levels.Get(clan.Level).Radius : 0f;
            }
        }

        // Whether the point is inside this player's lit hall, as far as their client knows.
        internal static bool InMyLitHall(Vector3 point) {
            ClanDetailInfo clan = ClanClient.MyClan;
            if (clan == null || clan.HasHearth == false || clan.HallLit == false) { return false; }
            float radius = MyRadius;
            Vector3 at = clan.HearthPosition;
            return Utils.DistanceXZ(at, point) <= radius && Mathf.Abs(at.y - point.y) <= radius;
        }

        // Standing at this player's lit hearth, where activities start. A little nearer than the server allows, as the
        // position it knows can be two seconds old.
        internal static bool AtMyHearth(Vector3 point) {
            ClanDetailInfo clan = ClanClient.MyClan;
            return clan != null && clan.HasHearth && clan.HallLit && Vector3.Distance(clan.HearthPosition, point) <= 12f;
        }

        internal static long ClanOf(Component piece) {
            ZNetView view = piece != null ? piece.GetComponent<ZNetView>() : null;
            ZDO zdo = view != null && view.IsValid() ? view.GetZDO() : null;
            return zdo != null ? zdo.GetLong(ClansPrefabs.ClanKey, 0L) : 0L;
        }

        // Stamps a just-placed Guild Hall piece with its builder's clan; null when it has no world object.
        internal static ZDO StampBuildersClan(ZNetView view) {
            ZDO zdo = view != null ? view.GetZDO() : null;
            if (zdo != null) { zdo.Set(ClansPrefabs.ClanKey, ClanClient.Me.ClanId); }
            return zdo;
        }

        // Whether this player may take the piece down: the ranks that tend their clan's hearth, or anyone once the
        // piece's clan is gone (which the directory, once it has come, tells).
        internal static bool MayTend(Component piece) {
            long clanId = ClanOf(piece);
            if (clanId == 0) { return true; }
            if (ClanClient.Clan(clanId) == null) { return ClanClient.HasDirectory; }
            return clanId == ClanClient.Me.ClanId && ClanClient.HasPermission(ClanPermission.UpgradeClan);
        }

        internal static string PieceName(string prefab) {
            GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
            Piece piece = go != null ? go.GetComponent<Piece>() : null;
            return piece != null && string.IsNullOrEmpty(piece.m_name) == false ? Localization.instance.Localize(piece.m_name) : prefab;
        }
    }
}
