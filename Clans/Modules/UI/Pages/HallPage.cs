using Clans.Client;
using Clans.Net;
using Clans.Settings;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Clans.UI.Pages {
    // The clan hall: which island the clan has and the teleports there and back, or the island types Hildir sells
    // while it has none. Buying happens here too, but only standing at Hildir (alt-use on her opens this page).
    internal sealed class HallPage : ClanPage {
        internal override string Id => "hall";
        internal override string Prefab => "Clans_Page_Hall";
        internal override bool AvailableNow() => ClanClient.InClan && ClanHallClient.Available;

        private TemplateList list;

        protected override void Bind() {
            list = new TemplateList(UiBind.Find(T, "List"));
            UiBind.OnClick(T, "Buttons/Teleport", () => Travel(ClanHallClient.GoToHall()));
            UiBind.OnClick(T, "Buttons/Return", () => Travel(ClanHallClient.LeaveHall()));
            ClanHallClient.OfferChanged += OnOfferChanged;
        }

        internal override void Destroy() {
            ClanHallClient.OfferChanged -= OnOfferChanged;
        }

        internal override void OnShow() {
            Refresh();
            ClientActions.RequestHallOffer(ClansWindow.ReportFailure);
        }

        // Being at Hildir or on the hall changes as the player moves.
        internal override void Tick() => Refresh();

        private void OnOfferChanged() {
            if (Root != null && Root.activeSelf) { Refresh(); }
        }

        internal override void Refresh() {
            ClanDetailInfo clan = ClanClient.MyClan;
            if (clan == null) { return; }
            bool hasHall = clan.HasHall;
            Player player = Player.m_localPlayer;
            bool onHall = ClanHallClient.OnHall(player);

            UiBind.SetText(T, "Summary", hasHall
                ? UiBind.Loc("$clans_hall_summary", ClanHallClient.TypeName(clan.HallType))
                : UiBind.Loc("$clans_hall_summary_none"));
            UiBind.SetText(T, "Rules", UiBind.Loc("$clans_hall_rules", RuleText(ClansConfig.HallTeleportTo.Value), RuleText(ClansConfig.HallTeleportFrom.Value)));

            bool atHildir = hasHall == false && ClanHallClient.AtHildir();
            string note = hasHall ? (onHall ? "$clans_hall_note_on_hall" : "$clans_hall_note_owned")
                : ClanHallClient.CanBuy == false ? "$clans_hall_note_ask"
                : atHildir ? "$clans_hall_note_at_hildir"
                : "$clans_hall_note_visit_hildir";
            UiBind.SetText(T, "Note", UiBind.Loc(note));

            UiBind.SetActive(T, "Buttons", hasHall);
            UiBind.SetInteractable(UiBind.Get<Button>(T, "Buttons/Teleport"), onHall == false);
            UiBind.SetInteractable(UiBind.Get<Button>(T, "Buttons/Return"), onHall);

            // What can be bought, while the clan has no hall.
            ClanHallClient.HallOffer offer = ClanHallClient.Offer;
            List<string> types = hasHall || offer == null || offer.Open == false ? new List<string>() : offer.Types;
            UiBind.SetActive(T, "TypesHeader", hasHall == false);
            UiBind.SetActive(T, "List", hasHall == false);
            string empty = offer == null ? "$clans_hall_loading" : offer.Open == false ? "$clans_hall_closed" : "$clans_hall_no_types";
            UiBind.SetActive(T, "Empty", hasHall == false && types.Count == 0);
            UiBind.SetText(T, "Empty", UiBind.Loc(empty));
            bool canBuy = ClanHallClient.CanBuy;
            list.Sync(types.Count, (item, i) => {
                string type = types[i];
                Transform t = item.transform;
                UiBind.SetText(t, "Texts/Title", ClanHallClient.TypeName(type));
                UiBind.SetText(t, "Texts/Info", UiBind.Loc("$clans_hall_price", offer.Cost, clan.Treasury));
                UiBind.SetActive(t, "Buy", canBuy);
                UiBind.SetInteractable(UiBind.Get<Button>(t, "Buy"), atHildir && clan.Treasury >= offer.Cost);
                UiBind.OnClick(t, "Buy", () => Buy(type, offer.Cost));
            });
        }

        private static string RuleText(HallItemRule rule) {
            switch (rule) {
                case HallItemRule.EquipmentAndFood: return UiBind.Loc("$clans_hall_rule_equipment");
                case HallItemRule.AllItems: return UiBind.Loc("$clans_hall_rule_all");
                default: return UiBind.Loc("$clans_hall_rule_teleportable");
            }
        }

        private static void Buy(string type, int cost) {
            ConfirmDialog.Ask(ClansWindow.Root, "$clans_hall_buy_title", UiBind.Loc("$clans_hall_buy_body", ClanHallClient.TypeName(type), cost), () =>
                ClientActions.BuyHall(type, result => {
                    if (result.Ok) { ClansWindow.Status(UiBind.Loc("$clans_hall_bought", ClanHallClient.TypeName(type))); } else { ClansWindow.ReportFailure(result); }
                }));
        }

        // The window closes so the player sees the teleport start; a refusal stays in its status line.
        private static void Travel(string refusal) {
            if (refusal != null) {
                ClansWindow.Status(refusal, true);
                return;
            }
            ClansWindow.Close();
            if (InventoryGui.instance != null) { InventoryGui.instance.Hide(); }
        }
    }
}
