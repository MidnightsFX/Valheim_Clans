using Clans.Core;
using Clans.Gameplay;
using Clans.Net;
using Clans.Settings;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Clans.Client {
    // Everything the player can ask the server to do, for the UI and the console commands. Each call reports
    // its outcome through the callback (or, without one, shows a failure to the player).
    internal static class ClientActions {
        internal static string CoinName {
            get {
                GameObject prefab = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab("Coins") : null;
                ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
                return drop != null ? drop.m_itemData.m_shared.m_name : "$item_coins";
            }
        }

        internal static int CoinsCarried() {
            Player player = Player.m_localPlayer;
            if (player == null) { return 0; }
            return player.GetInventory().CountItems(CoinName, -1, false);
        }

        private static bool TakeCoins(int amount) {
            Player player = Player.m_localPlayer;
            if (amount <= 0) { return true; }
            if (player == null || CoinsCarried() < amount) { return false; }
            player.GetInventory().RemoveItem(CoinName, amount, -1, false);
            return true;
        }

        private static void RefundCoins(int amount) {
            RewardClient.GiveItem("Coins", amount);
        }

        // Founds a clan, paying the fee from the player's inventory. The server holds the name while the fee
        // is taken; if the founding still fails after that, the fee is handed back.
        internal static void CreateClan(string name, string description, EmblemData emblem, bool recruiting, Action<NetResult> done) {
            ClanRequests.Send(Op.CreateClan, pkg => {
                pkg.Write(name ?? "");
                pkg.Write(description ?? "");
                (emblem ?? new EmblemData()).Write(pkg);
                pkg.Write(recruiting);
            }, result => {
                if (result.Ok == false) { done?.Invoke(result); return; }
                long reservation = result.Extra.ReadLong();
                int fee = result.Extra.ReadInt();
                if (reservation == 0) { done?.Invoke(result); return; }
                if (TakeCoins(fee) == false) {
                    ClanRequests.Send(Op.CancelCreate, pkg => pkg.Write(reservation), _ => { });
                    done?.Invoke(new NetResult(false, "$clans_err_cannot_afford", new[] { fee.ToString() }, null));
                    return;
                }
                ClanRequests.Send(Op.ConfirmCreateFee, pkg => pkg.Write(reservation), confirm => {
                    // Without an answer the clan may have been founded: the fee is not handed back twice.
                    if (confirm.TimedOut) { Logger.LogWarning($"No answer to the clan founding; the {fee} coin fee was not given back."); }
                    else if (confirm.Ok == false) { RefundCoins(fee); }
                    done?.Invoke(confirm);
                });
            });
        }

        internal static void Apply(long clanId, string message, Action<NetResult> done = null) {
            ClanRequests.Send(Op.Apply, pkg => { pkg.Write(clanId); pkg.Write(message ?? ""); }, done);
        }

        internal static void WithdrawApplication(long clanId, Action<NetResult> done = null) {
            ClanRequests.Send(Op.WithdrawApplication, pkg => pkg.Write(clanId), done);
        }

        internal static void ResolveApplication(string account, bool accept, Action<NetResult> done = null) {
            ClanRequests.Send(Op.ResolveApplication, pkg => { pkg.Write(account ?? ""); pkg.Write(accept); }, done);
        }

        internal static void Leave(Action<NetResult> done = null) {
            ClanRequests.Send(Op.Leave, null, done);
        }

        internal static void Kick(string account, Action<NetResult> done = null) {
            ClanRequests.Send(Op.Kick, pkg => pkg.Write(account ?? ""), done);
        }

        internal static void SetRank(string account, int rankId, Action<NetResult> done = null) {
            ClanRequests.Send(Op.SetRank, pkg => { pkg.Write(account ?? ""); pkg.Write(rankId); }, done);
        }

        internal static void TransferLeader(string account, Action<NetResult> done = null) {
            ClanRequests.Send(Op.TransferLeader, pkg => pkg.Write(account ?? ""), done);
        }

        internal static void Disband(string confirmName, Action<NetResult> done = null) {
            ClanRequests.Send(Op.Disband, pkg => pkg.Write(confirmName ?? ""), done);
        }

        internal static void EditInfo(string status, string description, bool recruiting, Action<NetResult> done = null) {
            ClanRequests.Send(Op.EditInfo, pkg => { pkg.Write(status ?? ""); pkg.Write(description ?? ""); pkg.Write(recruiting); }, done);
        }

        internal static void EditEmblem(EmblemData emblem, Action<NetResult> done = null) {
            ClanRequests.Send(Op.EditEmblem, pkg => (emblem ?? new EmblemData()).Write(pkg), done);
        }

        // Top to bottom. Give new ranks Id 0.
        internal static void EditRanks(List<RankDef> ranks, Action<NetResult> done = null) {
            ClanRequests.Send(Op.EditRanks, pkg => {
                pkg.Write(ranks.Count);
                foreach (RankDef rank in ranks) { rank.Write(pkg); }
            }, done);
        }

        // The server answers with this player's standing and clan detail first, so both are current by the time
        // done runs.
        internal static void RequestDetail(Action<NetResult> done = null) {
            ClanRequests.Send(Op.RequestDetail, null, result => done?.Invoke(result));
        }

        internal static ItemDrop ItemPrefab(string prefab) {
            GameObject go = ObjectDB.instance != null && string.IsNullOrEmpty(prefab) == false ? ObjectDB.instance.GetItemPrefab(prefab) : null;
            return go != null ? go.GetComponent<ItemDrop>() : null;
        }

        // An item's translated name, or its prefab name when the game has no such item.
        internal static string ItemName(string prefab) {
            ItemDrop drop = ItemPrefab(prefab);
            return drop != null && Localization.instance != null ? Localization.instance.Localize(drop.m_itemData.m_shared.m_name) : prefab;
        }

        // How many of an item the player carries (the inventory counts items by their name token).
        internal static int Carried(string prefab) {
            Player player = Player.m_localPlayer;
            ItemDrop drop = ItemPrefab(prefab);
            if (player == null || drop == null) { return 0; }
            return player.GetInventory().CountItems(drop.m_itemData.m_shared.m_name, -1, false);
        }

        internal static bool CarriesAll(Dictionary<string, int> items) {
            foreach (KeyValuePair<string, int> item in items) {
                if (Carried(item.Key) < item.Value) { return false; }
            }
            return true;
        }

        // Every listed item, or none.
        internal static bool TakeItems(Dictionary<string, int> items) {
            Player player = Player.m_localPlayer;
            if (player == null || CarriesAll(items) == false) { return false; }
            foreach (KeyValuePair<string, int> item in items) {
                player.GetInventory().RemoveItem(ItemPrefab(item.Key).m_itemData.m_shared.m_name, item.Value, -1, false);
            }
            return true;
        }

        internal static void RefundItems(Dictionary<string, int> items) {
            foreach (KeyValuePair<string, int> item in items) { RewardClient.GiveItem(item.Key, item.Value); }
        }

        // Puts items into the clan's hearth toward the hall's next level. The server takes no more of each than the
        // level still needs; the rest comes straight back.
        internal static void OfferHearth(Dictionary<string, int> items, Action<NetResult> done = null) {
            List<KeyValuePair<string, int>> batch = new List<KeyValuePair<string, int>>();
            foreach (KeyValuePair<string, int> item in items) {
                if (item.Value > 0) { batch.Add(item); }
            }
            if (batch.Count == 0) {
                Report(done, new NetResult(false, "$clans_err_hearth_nothing_carried", null, null));
                return;
            }
            Dictionary<string, int> taken = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> item in batch) { taken[item.Key] = item.Value; }
            if (TakeItems(taken) == false) {
                Report(done, new NetResult(false, "$clans_err_missing_items", null, null));
                return;
            }
            ClanRequests.Send(Op.OfferHearth, pkg => {
                pkg.Write(batch.Count);
                foreach (KeyValuePair<string, int> item in batch) {
                    pkg.Write(item.Key);
                    pkg.Write(item.Value);
                }
            }, result => {
                // Without an answer they may have arrived: they are not handed back twice.
                if (result.TimedOut) {
                    Logger.LogWarning("No answer to an offering at the Guild Hearth; it was not given back.");
                } else if (result.Ok == false) {
                    RefundItems(taken);
                } else {
                    int count = result.Extra.ReadInt();
                    for (int i = 0; i < count && i < batch.Count; i++) {
                        int accepted = result.Extra.ReadInt();
                        if (accepted < batch[i].Value) { RewardClient.GiveItem(batch[i].Key, batch[i].Value - accepted); }
                    }
                }
                Report(done, result);
            });
        }

        internal static void RegisterHearth(ZDOID hearth, Action<NetResult> done) {
            ClanRequests.Send(Op.RegisterHearth, pkg => pkg.Write(hearth), done);
        }

        // Asks the server to count the hall again; the clan's detail brings the result.
        internal static void ScanHearth() {
            ClanRequests.Send(Op.ScanHearth, null, null);
        }

        // What the server sells, into ClanHallClient.Offer.
        internal static void RequestHallOffer(Action<NetResult> done = null) {
            ClanRequests.Send(Op.HallOffer, null, result => {
                if (result.Ok) { ClanHallClient.ReadOffer(result.Extra); }
                done?.Invoke(result);
            });
        }

        // Buys the clan a hall island of a type, from the treasury. Only at Hildir; the server checks that too.
        internal static void BuyHall(string islandType, Action<NetResult> done = null) {
            ClanRequests.Send(Op.BuyHall, pkg => pkg.Write(islandType ?? ""), done);
        }

        private static void Report(Action<NetResult> done, NetResult result) {
            if (done != null) { done(result); } else if (result.Ok == false) { ClanNotices.ShowError(result.Message()); }
        }

        internal static void Ping() {
            ClanRequests.Report(Op.Ping, pkg => pkg.Write(DateTime.UtcNow.Ticks));
        }
    }
}
