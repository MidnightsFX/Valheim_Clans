using Clans.Client;
using Clans.Core;
using Clans.Net;
using Clans.Server;
using Clans.UI;
using UnityEngine;

namespace Clans.Gameplay {
    // A Guild Chest or the Guild Coffer (GuildHall.RegisterChest): opens the clan's storage, or its treasury as coins,
    // in vanilla's container panel, for members, while it stands in their lit hall. What it shows lives in the clan's
    // record on the server, not in the piece, so every Guild Chest of a clan opens the same tabs.
    internal sealed class GuildChest : MonoBehaviour, Hoverable, Interactable, IPlaced {
        [SerializeField] internal bool Coffer;

        private ZNetView view;

        private void Awake() {
            view = GetComponent<ZNetView>();
        }

        private long ClanId => GuildHall.ClanOf(this);

        private bool IsMine => ClanId != 0 && ClanId == ClanClient.Me.ClanId;

        public void OnPlaced() => GuildHall.StampBuildersClan(view);

        public string GetHoverName() => Localization.instance.Localize(Coffer ? "$clans_coffer" : "$clans_chest");

        public string GetHoverText() {
            string text = GetHoverName();
            ClanSummary clan = ClanClient.Clan(ClanId);
            if (clan == null) { return text + "\n" + UiBind.Loc("$clans_hall_piece_stray"); }
            if (IsMine == false) { return text + "\n" + clan.Name; }
            if (GuildHall.InMyLitHall(transform.position) == false) { return text + "\n" + UiBind.Loc("$clans_err_chest_hall_cold"); }
            if (Coffer && ClanClient.MyClan != null) { text += "\n" + UiBind.Loc("$clans_coffer_holds", ClanClient.MyClan.Treasury); }
            return text + "\n" + Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $piece_container_open");
        }

        public float GetHoverOffset() => 0f;

        public bool Interact(Humanoid user, bool hold, bool alt) {
            if (hold || user != Player.m_localPlayer) { return false; }
            if (IsMine == false) {
                user.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_err_chest_not_yours"));
                return false;
            }
            if (GuildHall.InMyLitHall(transform.position) == false) {
                user.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_err_chest_hall_cold"));
                return false;
            }
            if (Coffer) { return OpenCoffer(this, StorageService.Access.Coffer); }
            ClanDetailInfo clan = ClanClient.MyClan;
            if (clan == null || (clan.SharedTabs == 0 && clan.PersonalUnlocked == false)) {
                user.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_err_tab_locked"));
                return false;
            }
            StorageService.TabKind kind = clan.SharedTabs > 0 ? StorageService.TabKind.Shared : StorageService.TabKind.Personal;
            ClanStorageClient.OpenAt(this, kind, 0, Report);
            return true;
        }

        // At the hall's coffer or a trader (where): the treasury, for ranks that may put coins in or take them out.
        internal static bool OpenCoffer(Component where, StorageService.Access from) {
            if (ClanClient.HasPermission(ClanPermission.TreasuryDonate) == false && ClanClient.HasPermission(ClanPermission.TreasuryWithdraw) == false) {
                ClanNotices.ShowError(UiBind.Loc("$clans_err_no_permission"));
                return false;
            }
            ClanStorageClient.OpenCoffer(where, from, Report);
            return true;
        }

        private static void Report(NetResult result) {
            if (result.Ok == false) { ClanNotices.ShowError(result.Message()); }
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}
