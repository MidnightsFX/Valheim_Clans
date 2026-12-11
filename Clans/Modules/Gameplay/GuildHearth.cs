using Clans.Client;
using Clans.Net;
using Clans.Settings;
using Clans.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Gameplay {
    // A Guild Hearth (GuildHall.RegisterHearth). It burns by itself while it is its clan's hearth and the hall is
    // lit, and is cold otherwise. Placing one stamps the builder's clan on it and asks the server to make it the
    // clan's hearth; a refused one is taken down and its materials given back.
    //
    // Use offers what the player carries toward the hall's next level; using an item offers that one; alt-use opens
    // the clan's activities, which start from here.
    internal sealed class GuildHearth : MonoBehaviour, Hoverable, Interactable, IPlaced {
        private const float CheckSeconds = 1f;
        // A member looking at the hearth asks for a fresh count this often at most.
        private const float AskSeconds = 10f;

        // The vanilla hearth's fire, taken over from its Fireplace (which is removed).
        [SerializeField] private GameObject fire;
        [SerializeField] private GameObject fireHigh;
        [SerializeField] private GameObject fireLow;
        [SerializeField] private GameObject playerBase;
        [SerializeField] private GameObject logsFull;
        [SerializeField] private GameObject logsHalf;
        [SerializeField] private GameObject logsEmpty;

        private static float lastAsk = -1000f;

        private ZNetView view;
        private Piece piece;
        private bool shownLit = true;
        private float nextCheck;

        internal void TakeFire(Fireplace fireplace) {
            fire = fireplace.m_enabledObject;
            fireHigh = fireplace.m_enabledObjectHigh;
            fireLow = fireplace.m_enabledObjectLow;
            playerBase = fireplace.m_playerBaseObject;
            logsFull = fireplace.m_fullObject;
            logsHalf = fireplace.m_halfObject;
            logsEmpty = fireplace.m_emptyObject;
        }

        private void Awake() {
            view = GetComponent<ZNetView>();
            piece = GetComponent<Piece>();
            Show(false);
        }

        private void Update() {
            if (Time.time < nextCheck) { return; }
            nextCheck = Time.time + CheckSeconds;
            bool lit = IsLit;
            if (lit != shownLit) { Show(lit); }
        }

        private void Show(bool lit) {
            shownLit = lit;
            Set(fire, lit);
            Set(fireHigh, lit);
            Set(fireLow, false);
            Set(playerBase, lit);
            Set(logsFull, lit);
            Set(logsHalf, false);
            Set(logsEmpty, lit == false);
        }

        private static void Set(GameObject go, bool active) {
            if (go != null && go.activeSelf != active) { go.SetActive(active); }
        }

        private long ClanId => GuildHall.ClanOf(this);

        // Its clan's hearth, as the directory says, rather than one left standing beside it.
        private bool IsTheHearth {
            get {
                ZDO zdo = view != null && view.IsValid() ? view.GetZDO() : null;
                ClanSummary clan = zdo != null ? ClanClient.Clan(zdo.GetLong(ClansPrefabs.ClanKey, 0L)) : null;
                return clan != null && clan.HearthId == zdo.m_uid;
            }
        }

        private bool IsLit => IsTheHearth && ClanClient.Clan(ClanId)?.HallLit == true;

        private bool IsMine => ClanId != 0 && ClanId == ClanClient.Me.ClanId && IsTheHearth;

        // On the builder's machine, right after placing, while it owns the new world object.
        public void OnPlaced() {
            ZDO zdo = GuildHall.StampBuildersClan(view);
            if (zdo == null) { return; }
            ZDOID id = zdo.m_uid;
            ClientActions.RegisterHearth(id, result => {
                if (result.Ok) {
                    ClanNotices.ShowInfo(UiBind.Loc("$clans_hearth_built"));
                    return;
                }
                ClanNotices.ShowError(result.Message());
                if (result.TimedOut == false) { TakeDown(); }
            });
        }

        // A refused hearth goes, and its materials come back as if the builder had taken it down.
        private void TakeDown() {
            if (this == null || view == null || view.IsValid() == false) { return; }
            view.ClaimOwnership();
            if (piece != null) { piece.DropResources(); }
            ZNetScene.instance.Destroy(gameObject);
        }

        public string GetHoverName() => Localization.instance.Localize("$clans_hearth");

        public string GetHoverText() {
            List<string> lines = new List<string> { GetHoverName() };
            ClanSummary clan = ClanClient.Clan(ClanId);
            if (clan == null || IsTheHearth == false) {
                lines.Add(UiBind.Loc("$clans_hearth_stray"));
                return string.Join("\n", lines);
            }
            lines.Add(UiBind.Loc(clan.HallLit ? "$clans_hearth_lit" : "$clans_hearth_cold", clan.Name, clan.Level));
            if (IsMine == false) { return string.Join("\n", lines); }

            ClanDetailInfo mine = ClanClient.MyClan;
            if (mine == null) { return string.Join("\n", lines); }
            AskForCount();
            ClanLevelDef current = ClansSettings.Levels.Get(mine.Level);
            if (mine.HallLit == false) {
                lines.Add(Grey(UiBind.Loc("$clans_hearth_to_burn", Building(mine.HallPieces, current, mine.MissingStations))));
            }
            ClanLevelDef next = mine.Level < ClansSettings.Levels.MaxLevel ? ClansSettings.Levels.Get(mine.Level + 1) : null;
            if (next != null) {
                lines.Add(UiBind.Loc("$clans_hearth_to_rise", mine.Level + 1));
                string offerings = Offerings(mine, next);
                if (offerings.Length > 0) { lines.Add(Grey(offerings)); }
                if (next.TreasuryCost > 0) { lines.Add(Grey(UiBind.Loc("$clans_hearth_coins", mine.Treasury, next.TreasuryCost))); }
                if (ClansConfig.RequireClanXp.Value && next.XpRequired > 0) { lines.Add(Grey(UiBind.Loc("$clans_hearth_xp", mine.Xp, next.XpRequired))); }
                lines.Add(Grey(Building(mine.NextPieces, next, mine.NextMissingStations)));
                lines.Add(Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $clans_hearth_offer"));
            } else {
                lines.Add(UiBind.Loc("$clans_hearth_top"));
            }
            if (ClansConfig.EnableActivities.Value) {
                string alt = ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive() ? "$KEY_AltKeys" : "$KEY_AltPlace";
                lines.Add(Localization.instance.Localize($"[<color=yellow><b>{alt} + $KEY_Use</b></color>] $clans_hearth_activities"));
            }
            return string.Join("\n", lines);
        }

        public float GetHoverOffset() => 0f;

        private static string Grey(string text) => $"<color=#B4B4B4>{text}</color>";

        private static void AskForCount() {
            if (Time.unscaledTime - lastAsk < AskSeconds) { return; }
            lastAsk = Time.unscaledTime;
            ClientActions.ScanHearth();
        }

        private static string Building(int pieces, ClanLevelDef level, List<string> missing) {
            string text = UiBind.Loc("$clans_hearth_pieces", pieces, level.MinPieces, Mathf.RoundToInt(level.Radius));
            if (missing.Count > 0) { text += ", " + UiBind.Loc("$clans_hearth_stations", string.Join(", ", missing.Select(GuildHall.PieceName))); }
            return text;
        }

        private static string Offerings(ClanDetailInfo clan, ClanLevelDef next) {
            return string.Join(", ", next.Resources.Select(r => $"{ClientActions.ItemName(r.Key)} {Mathf.Min(clan.Contributed(r.Key), r.Value)}/{r.Value}"));
        }

        public bool Interact(Humanoid user, bool hold, bool alt) {
            if (hold || user != Player.m_localPlayer) { return false; }
            if (IsMine == false) {
                user.Message(MessageHud.MessageType.Center, UiBind.Loc("$clans_hearth_not_yours"));
                return false;
            }
            if (alt) {
                if (ClansConfig.EnableActivities.Value == false) { return false; }
                ClansWindow.Open("activities");
                return true;
            }
            Offer(null);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) {
            if (user != Player.m_localPlayer || IsMine == false || item?.m_dropPrefab == null) { return false; }
            Offer(item.m_dropPrefab.name);
            return true;
        }

        // Everything carried that the next level still needs, or only the one item.
        private static void Offer(string only) {
            ClanDetailInfo clan = ClanClient.MyClan;
            if (clan == null) { return; }
            if (clan.Level >= ClansSettings.Levels.MaxLevel) {
                ClanNotices.ShowInfo(UiBind.Loc("$clans_hearth_top"));
                return;
            }
            ClanLevelDef next = ClansSettings.Levels.Get(clan.Level + 1);
            Dictionary<string, int> offer = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> resource in next.Resources) {
                if (only != null && resource.Key != only) { continue; }
                int amount = Mathf.Min(ClientActions.Carried(resource.Key), resource.Value - clan.Contributed(resource.Key));
                if (amount > 0) { offer[resource.Key] = amount; }
            }
            if (offer.Count == 0) {
                ClanNotices.ShowInfo(UiBind.Loc(only != null ? "$clans_err_hearth_item_unneeded" : "$clans_err_hearth_nothing_carried"));
                return;
            }
            ClientActions.OfferHearth(offer, result => {
                if (result.Ok) {
                    ClanNotices.ShowInfo(UiBind.Loc("$clans_hearth_offered"));
                } else if (result.TimedOut == false) {
                    ClanNotices.ShowError(result.Message());
                }
            });
        }
    }
}
