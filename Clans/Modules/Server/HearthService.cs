using Clans.Core;
using Clans.Gameplay;
using Clans.Net;
using Clans.Server.Model;
using Clans.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Server {
    // The building is counted from the server's own copy of the world's objects, so it works whether or not anyone
    // has the area loaded. Offered items are taken from the player's inventory by their client before it asks; the
    // client gives back whatever is refused.
    //
    // Unspent offerings go back when the hearth goes: on the ground when it is taken down while the server watches,
    // by mail to the leader when it vanished unseen or the clan disbanded.
    internal static class HearthService {
        // How near the hearth a player must be, by the position the server knows, which can be two seconds old.
        private const float UseRange = 15f;
        // How far from the player placing it a new hearth may be.
        private const float PlaceRange = 30f;
        private const long ScanSeconds = 60;
        private const long AskedScanSeconds = 5;
        private const int ScansPerTick = 4;
        // A new hearth's object can reach the server after the request to register it.
        private const long PendingSeconds = 15;
        // A refused hearth its builder did not take down is removed after this long.
        private const long RefusedSeconds = 20;
        private const int MaxBatch = 100000;
        // A member's offerings of one item within this long of each other make one log line.
        private const long OfferLogMergeSeconds = 600;

        // What the latest count found. Not saved: every hall is counted again after a restart.
        internal sealed class HallState {
            internal bool Lit;
            internal int Pieces;
            internal readonly List<string> MissingStations = new List<string>();
            // The next level's building, so the hearth can say what the hall still lacks to rise.
            internal int NextPieces;
            internal readonly List<string> NextMissingStations = new List<string>();
            internal long ScannedUtc;
        }

        private sealed class Pending {
            internal ServerRequest Request;
            internal ZDOID Zdo;
            internal long ClanId;
            internal long Since;
        }

        private static readonly Dictionary<long, HallState> halls = new Dictionary<long, HallState>();
        private static readonly List<Pending> pending = new List<Pending>();
        // Hearths not counted since the restart.
        private static readonly HashSet<long> uncounted = new HashSet<long>();
        // A refused hearth -> when, and the clan of the member who asked: only a hearth stamped with that clan is removed.
        private static readonly Dictionary<ZDOID, (long Since, long ClanId)> refused = new Dictionary<ZDOID, (long, long)>();
        private static readonly List<ZDO> nearby = new List<ZDO>();
        private static HashSet<int> piecePrefabs;
        private static int hearthPrefab;
        private static ZDOMan watched;

        internal static void Register() {
            ClanNet.RegisterServer(Op.RegisterHearth, OnRegister);
            ClanNet.RegisterServer(Op.OfferHearth, OnOffer);
            ClanNet.RegisterServer(Op.ScanHearth, OnScan);
        }

        internal static void Reset() {
            halls.Clear();
            pending.Clear();
            uncounted.Clear();
            refused.Clear();
            piecePrefabs = null;
            if (watched != null) { watched.m_onZDODestroyed -= OnDestroyed; }
            watched = null;
        }

        internal static HallState StateOf(long clanId) {
            if (halls.TryGetValue(clanId, out HallState state) == false) {
                state = new HallState();
                halls[clanId] = state;
            }
            return state;
        }

        internal static bool IsLit(ClanRecord clan) => clan?.Hearth != null && StateOf(clan.Id).Lit;

        internal static bool InLitHall(ClanRecord clan, Vector3 point) {
            if (IsLit(clan) == false) { return false; }
            float radius = ClanRules.Perks(clan).Radius;
            Vector3 at = clan.Hearth.Position;
            return Utils.DistanceXZ(at, point) <= radius && Mathf.Abs(at.y - point.y) <= radius;
        }

        internal static bool NearHearth(ClanRecord clan, Vector3 point) {
            return clan?.Hearth != null && Vector3.Distance(clan.Hearth.Position, point) <= UseRange;
        }

        internal static void Housekeeping(long now) {
            if (ZDOMan.instance == null || ClanStore.State == null) { return; }
            ResolvePending(now);
            RemoveRefused(now);
            int scanned = 0;
            foreach (ClanRecord clan in ClanStore.State.Clans.Values.ToList()) {
                if (clan.Hearth == null) { continue; }
                if (now - StateOf(clan.Id).ScannedUtc < ScanSeconds) { continue; }
                Scan(clan);
                if (++scanned >= ScansPerTick) { break; }
            }
        }

        // After a restart: the saved hearths are found again by their stamp. Each clan's is the stamped hearth nearest
        // where it was; a clan whose hearth is gone has none any more. Other stamped hearths stay as they are, cold.
        internal static void OnStateLoaded() {
            if (ZDOMan.instance == null) { return; }
            if (watched != ZDOMan.instance) {
                if (watched != null) { watched.m_onZDODestroyed -= OnDestroyed; }
                watched = ZDOMan.instance;
                watched.m_onZDODestroyed += OnDestroyed;
            }
            int prefab = HearthPrefab();
            Dictionary<long, List<ZDO>> stamped = new Dictionary<long, List<ZDO>>();
            foreach (ZDO zdo in ZDOMan.instance.m_objectsByID.Values) {
                if (zdo.GetPrefab() != prefab) { continue; }
                long clanId = zdo.GetLong(ClansPrefabs.ClanKey, 0L);
                if (clanId == 0) { continue; }
                if (stamped.TryGetValue(clanId, out List<ZDO> list) == false) {
                    list = new List<ZDO>();
                    stamped[clanId] = list;
                }
                list.Add(zdo);
            }
            foreach (ClanRecord clan in ClanStore.State.Clans.Values) {
                StorageService.EnsureTabs(clan);
                if (clan.Hearth == null) { continue; }
                Vector3 saved = clan.Hearth.Position;
                ZDO found = stamped.TryGetValue(clan.Id, out List<ZDO> list)
                    ? list.OrderBy(z => Vector3.Distance(z.GetPosition(), saved)).FirstOrDefault()
                    : null;
                if (found == null) {
                    Lost(clan);
                    continue;
                }
                Point(clan.Hearth, found);
                // Counted again now, so a hall lit before the restart is not cold meanwhile; that count announces nothing.
                uncounted.Add(clan.Id);
                Scan(clan);
            }
            ClanStore.MarkDirty();
        }

        internal static void OnClanDisbanded(ClanRecord clan, string leaderAccount) {
            halls.Remove(clan.Id);
            MailOfferings(clan, leaderAccount);
        }

        private static void OnRegister(ServerRequest request) {
            ZDOID zdo = request.Body.ReadZDOID();
            ClanRecord clan = ClanRules.ClanOf(request.Sender.Account);
            if (clan == null) { request.Fail("$clans_err_not_in_clan"); return; }
            if (ClanRules.Can(clan, request.Sender.Account, ClanPermission.UpgradeClan) == false) { Refuse(request, zdo, clan.Id, "$clans_err_no_permission"); return; }
            if (HasHearth(clan)) { Refuse(request, zdo, clan.Id, "$clans_err_hearth_exists"); return; }
            pending.Add(new Pending { Request = request, Zdo = zdo, ClanId = clan.Id, Since = ClanStore.Now });
            ResolvePending(ClanStore.Now);
        }

        private static void ResolvePending(long now) {
            for (int i = pending.Count - 1; i >= 0; i--) {
                Pending entry = pending[i];
                ZDO zdo = ZDOMan.instance.GetZDO(entry.Zdo);
                if (zdo == null && now - entry.Since < PendingSeconds) { continue; }
                pending.RemoveAt(i);
                string error = Check(entry, zdo, out ClanRecord clan);
                if (error != null) {
                    Refuse(entry.Request, entry.Zdo, entry.ClanId, error);
                    continue;
                }
                string builder = entry.Request.Sender.CharacterName;
                clan.Hearth = new ClanHearthRecord { BuiltBy = builder, BuiltUtc = now };
                Point(clan.Hearth, zdo);
                StateOf(clan.Id).ScannedUtc = 0;
                ClanRules.Log(clan, "$clans_log_hearth_built", builder);
                ClanService.NotifyClan(clan, entry.Request.Sender.Account, "$clans_notice_hearth_built", builder);
                Logger.LogInfo($"{builder} built the Guild Hearth of clan '{clan.Name}' at {zdo.GetPosition()}.");
                Scan(clan);
                Changed(clan);
                entry.Request.Ok();
            }
        }

        private static string Check(Pending entry, ZDO zdo, out ClanRecord clan) {
            clan = ClanRules.Clan(entry.ClanId);
            if (clan == null || ClanRules.ClanOf(entry.Request.Sender.Account) != clan) { return "$clans_err_not_in_clan"; }
            if (zdo == null || zdo.GetPrefab() != HearthPrefab()) { return "$clans_err_hearth_not_found"; }
            if (zdo.GetLong(ClansPrefabs.ClanKey, 0L) != clan.Id) { return "$clans_err_hearth_not_found"; }
            if (HasHearth(clan)) { return "$clans_err_hearth_exists"; }
            Vector3 at = zdo.GetPosition();
            if (Vector3.Distance(at, entry.Request.Sender.Position) > PlaceRange) { return "$clans_err_hearth_not_found"; }
            float spacing = ClansConfig.HearthSpacing.Value;
            foreach (ClanRecord other in ClanStore.State.Clans.Values) {
                if (other == clan || other.Hearth == null) { continue; }
                if (Utils.DistanceXZ(other.Hearth.Position, at) < spacing) { return "$clans_err_hearth_too_close"; }
            }
            return null;
        }

        // The builder's client takes a refused hearth down and gets its materials back; one it does not (it left,
        // or its answer never came) is removed here.
        private static void Refuse(ServerRequest request, ZDOID zdo, long clanId, string error) {
            if (zdo != ZDOID.None) { refused[zdo] = (ClanStore.Now, clanId); }
            request.Fail(error);
        }

        private static void RemoveRefused(long now) {
            if (refused.Count == 0) { return; }
            foreach (KeyValuePair<ZDOID, (long Since, long ClanId)> entry in refused.ToList()) {
                if (now - entry.Value.Since < RefusedSeconds) { continue; }
                refused.Remove(entry.Key);
                ZDO zdo = ZDOMan.instance.GetZDO(entry.Key);
                if (zdo == null || zdo.GetPrefab() != HearthPrefab() || IsRegistered(zdo)) { continue; }
                if (zdo.GetLong(ClansPrefabs.ClanKey, 0L) != entry.Value.ClanId) { continue; }
                zdo.SetOwner(ZDOMan.GetSessionID());
                ZDOMan.instance.DestroyZDO(zdo);
            }
        }

        private static bool IsRegistered(ZDO zdo) {
            long clanId = zdo.GetLong(ClansPrefabs.ClanKey, 0L);
            ClanRecord clan = ClanRules.Clan(clanId);
            return clan?.Hearth != null && clan.Hearth.Zdo == zdo.m_uid;
        }

        private static bool HasHearth(ClanRecord clan) => clan.Hearth != null && ZDOMan.instance.GetZDO(clan.Hearth.Zdo) != null;

        private static void Point(ClanHearthRecord record, ZDO zdo) {
            record.ZdoUser = zdo.m_uid.UserID;
            record.ZdoId = zdo.m_uid.ID;
            Vector3 at = zdo.GetPosition();
            record.X = at.x;
            record.Y = at.y;
            record.Z = at.z;
        }

        private static void Lost(ClanRecord clan) {
            Forget(clan);
            ClanRules.Log(clan, "$clans_log_hearth_lost");
            MailOfferings(clan, ClanRules.Leader(clan)?.Account);
            Changed(clan);
        }

        private static void Forget(ClanRecord clan) {
            bool wasLit = halls.TryGetValue(clan.Id, out HallState state) && state.Lit;
            clan.Hearth = null;
            halls.Remove(clan.Id);
            if (wasLit) { ApiEvents.HallLitChanged(clan, false); }
            StorageService.OnHallDark(clan);
        }

        // Valheim raises this on the server for every destroyed object, whoever destroyed it, while the object's data
        // can still be read.
        private static void OnDestroyed(ZDO zdo) {
            if (zdo == null || zdo.GetPrefab() != HearthPrefab() || ClanStore.State == null) { return; }
            ClanRecord clan = ClanRules.Clan(zdo.GetLong(ClansPrefabs.ClanKey, 0L));
            if (clan?.Hearth == null || clan.Hearth.Zdo != zdo.m_uid) { return; }
            bool spilled = Spill(clan, zdo.GetPosition());
            Lost(clan);
            if (spilled) {
                ClanRules.Log(clan, "$clans_log_hearth_spilled");
                ClanService.NotifyClan(clan, null, "$clans_notice_hearth_spilled");
            }
        }

        // Each offered item as dropped stacks around the spot, made as bare objects so whoever is near spawns them.
        private static bool Spill(ClanRecord clan, Vector3 at) {
            if (clan.LevelContributions.Count == 0 || ObjectDB.instance == null) { return false; }
            foreach (KeyValuePair<string, int> offered in clan.LevelContributions) {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(offered.Key);
                ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
                if (drop == null) {
                    Logger.LogWarning($"Clan '{clan.Name}' offered {offered.Value} {offered.Key}, which no longer exists; it is not given back.");
                    continue;
                }
                int maxStack = Math.Max(1, drop.m_itemData.m_shared.m_maxStackSize);
                for (int left = offered.Value; left > 0;) {
                    ItemDrop.ItemData item = drop.m_itemData.Clone();
                    item.m_stack = Math.Min(left, maxStack);
                    left -= item.m_stack;
                    Vector2 scatter = UnityEngine.Random.insideUnitCircle * 1.2f;
                    Vector3 spot = at + new Vector3(scatter.x, 0.8f, scatter.y);
                    ZDO zdo = Totems.CreateObject(prefab.name, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                    ItemDrop.SaveToZDO(item, zdo);
                }
            }
            Logger.LogInfo($"The Guild Hearth of clan '{clan.Name}' was destroyed; its offerings were dropped at {at}.");
            clan.LevelContributions.Clear();
            return true;
        }

        private static void MailOfferings(ClanRecord clan, string account) {
            if (clan.LevelContributions.Count == 0 || string.IsNullOrEmpty(account)) { return; }
            Delivery delivery = new Delivery { Reason = "$clans_mail_hearth_offerings" };
            foreach (KeyValuePair<string, int> offered in clan.LevelContributions) {
                delivery.Items.Add(new DeliveryItem { Prefab = offered.Key, Stack = offered.Value, Quality = 1 });
            }
            MailboxService.Add(account, delivery);
            clan.LevelContributions.Clear();
        }

        private static int HearthPrefab() {
            if (hearthPrefab == 0) { hearthPrefab = ClansPrefabs.GuildHearth.GetStableHashCode(); }
            return hearthPrefab;
        }

        // Prefabs that count as building: pieces that are not also items (feasts), crops or creatures.
        private static HashSet<int> PiecePrefabs() {
            if (piecePrefabs != null || ZNetScene.instance == null) { return piecePrefabs ?? new HashSet<int>(); }
            piecePrefabs = new HashSet<int>();
            foreach (GameObject prefab in ZNetScene.instance.m_prefabs) {
                if (prefab == null || prefab.GetComponent<Piece>() == null) { continue; }
                if (prefab.GetComponent<ItemDrop>() != null || prefab.GetComponent<Plant>() != null || prefab.GetComponent<Character>() != null) { continue; }
                piecePrefabs.Add(prefab.name.GetStableHashCode());
            }
            return piecePrefabs;
        }

        internal static void Scan(ClanRecord clan) {
            if (clan.Hearth == null || ZDOMan.instance == null || ZNetScene.instance == null) { return; }
            ZDO hearth = ZDOMan.instance.GetZDO(clan.Hearth.Zdo);
            if (hearth == null) {
                Lost(clan);
                return;
            }
            Point(clan.Hearth, hearth);
            bool quiet = uncounted.Remove(clan.Id);
            HallState state = StateOf(clan.Id);
            bool wasLit = state.Lit;
            int wasPieces = state.Pieces;
            int wasNext = state.NextPieces;
            int wasMissing = state.MissingStations.Count + state.NextMissingStations.Count;

            ClanLevelDef current = ClanRules.Perks(clan);
            ClanLevelDef next = ClanRules.NextLevel(clan);
            Vector3 at = hearth.GetPosition();
            Count(at, current, out state.Pieces, state.MissingStations);
            if (next != null) {
                Count(at, next, out state.NextPieces, state.NextMissingStations);
            } else {
                state.NextPieces = 0;
                state.NextMissingStations.Clear();
            }
            state.Lit = state.Pieces >= current.MinPieces && state.MissingStations.Count == 0;
            state.ScannedUtc = ClanStore.Now;

            if (state.Lit != wasLit) {
                if (quiet == false) {
                    ClanRules.Log(clan, state.Lit ? "$clans_log_hall_lit" : "$clans_log_hall_dark");
                    if (state.Lit == false) { StorageService.OnHallDark(clan); }
                    ApiEvents.HallLitChanged(clan, state.Lit);
                }
                Broadcaster.MarkDirectory();
            }
            if (state.Lit != wasLit || state.Pieces != wasPieces || state.NextPieces != wasNext
                || state.MissingStations.Count + state.NextMissingStations.Count != wasMissing) {
                Broadcaster.MarkDetail(clan.Id);
            }
            TryRise(clan);
        }

        // The player-built pieces within the level's radius of the hearth, and the stations it asks for that are not.
        private static void Count(Vector3 at, ClanLevelDef level, out int pieces, List<string> missing) {
            float radius = level.Radius;
            HashSet<int> counted = PiecePrefabs();
            Dictionary<int, string> wanted = (level.Stations ?? new List<string>()).Distinct().ToDictionary(s => s.GetStableHashCode(), s => s);
            HashSet<int> found = new HashSet<int>();
            nearby.Clear();
            int zones = Mathf.CeilToInt(radius / ZoneSystem.c_ZoneSize);
            ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(at), new SimulationDistance(zones, 0, classic: true), nearby);
            pieces = 0;
            foreach (ZDO zdo in nearby) {
                int prefab = zdo.GetPrefab();
                if (counted.Contains(prefab) == false || zdo.GetLong(ZDOVars.s_creator, 0L) == 0L) { continue; }
                Vector3 p = zdo.GetPosition();
                if (Utils.DistanceXZ(p, at) > radius || Mathf.Abs(p.y - at.y) > radius) { continue; }
                pieces++;
                if (wanted.ContainsKey(prefab)) { found.Add(prefab); }
            }
            nearby.Clear();
            missing.Clear();
            foreach (KeyValuePair<int, string> station in wanted) {
                if (found.Contains(station.Key) == false) { missing.Add(station.Value); }
            }
        }

        private static int Offered(ClanRecord clan, string item) => clan.LevelContributions.TryGetValue(item, out int amount) ? amount : 0;

        // What still keeps the hall from rising, as an error token for the hearth's hover; null when it can rise.
        internal static string Blocker(ClanRecord clan) {
            ClanLevelDef next = ClanRules.NextLevel(clan);
            if (next == null) { return "$clans_hearth_top"; }
            HallState state = StateOf(clan.Id);
            if (clan.Hearth == null || state.Lit == false) { return "$clans_hearth_needs_lit"; }
            if (next.Resources.Any(r => Offered(clan, r.Key) < r.Value)) { return "$clans_hearth_needs_offerings"; }
            if (ClansConfig.RequireClanXp.Value && clan.Xp < next.XpRequired) { return "$clans_hearth_needs_xp"; }
            if (clan.Treasury < next.TreasuryCost) { return "$clans_hearth_needs_coins"; }
            if (state.NextPieces < next.MinPieces || state.NextMissingStations.Count > 0) { return "$clans_hearth_needs_building"; }
            return null;
        }

        private static void TryRise(ClanRecord clan) {
            if (Blocker(clan) != null) { return; }
            ClanLevelDef next = ClanRules.NextLevel(clan);
            if (next.TreasuryCost > 0) { ClanRules.AddTreasury(clan, -next.TreasuryCost); }
            int level = ClanRules.Level(clan) + 1;
            clan.Level = level;
            clan.LevelContributions.Clear();
            StorageService.EnsureTabs(clan);
            ApiEvents.LevelChanged(clan, level - 1);
            ClanRules.Log(clan, "$clans_log_hall_rose", level.ToString());
            ClanService.NotifyClan(clan, null, "$clans_notice_hall_rose", level.ToString());
            Logger.LogInfo($"The Guild Hall of clan '{clan.Name}' rose to level {level}.");
            Changed(clan);
            Scan(clan);
        }

        // Body: a count, then item prefab and amount for each. Answers with how many of each it took, in the same
        // order: never more than the next level still needs, so the client gives the rest back.
        private static void OnOffer(ServerRequest request) {
            int count = request.Body.ReadInt();
            if (count <= 0 || count > 64) { request.Fail("$clans_err_bad_request"); return; }
            List<(string Item, int Amount)> offered = new List<(string, int)>();
            for (int i = 0; i < count; i++) { offered.Add((request.Body.ReadString(), request.Body.ReadInt())); }

            ClanRecord clan = ClanRules.ClanOf(request.Sender.Account);
            if (clan == null) { request.Fail("$clans_err_not_in_clan"); return; }
            if (NearHearth(clan, request.Sender.Position) == false) { request.Fail("$clans_err_hearth_far"); return; }
            ClanLevelDef next = ClanRules.NextLevel(clan);
            if (next == null) { request.Fail("$clans_err_max_level"); return; }

            int[] accepted = new int[offered.Count];
            for (int i = 0; i < offered.Count; i++) {
                (string item, int amount) = offered[i];
                if (amount <= 0 || amount > MaxBatch || string.IsNullOrEmpty(item)) { continue; }
                if (next.Resources.TryGetValue(item, out int needed) == false) { continue; }
                int have = Offered(clan, item);
                int take = Math.Min(amount, needed - have);
                if (take <= 0) { continue; }
                accepted[i] = take;
                clan.LevelContributions[item] = have + take;
                LogOffering(clan, request.Sender.CharacterName, ClanRules.ItemToken(item), take);
            }
            if (accepted.All(a => a == 0)) { request.Fail("$clans_err_hearth_nothing_needed"); return; }
            Broadcaster.MarkDetail(clan.Id);
            ClanStore.MarkDirtySoon();
            request.Ok(pkg => {
                pkg.Write(accepted.Length);
                foreach (int a in accepted) { pkg.Write(a); }
            });
            if (ClanStore.Now - StateOf(clan.Id).ScannedUtc >= AskedScanSeconds) { Scan(clan); } else { TryRise(clan); }
        }

        private static void LogOffering(ClanRecord clan, string name, string itemToken, int amount) {
            const string token = "$clans_log_contributed";
            LogEntry last = clan.Log.Count > 0 ? clan.Log[clan.Log.Count - 1] : null;
            if (last != null && last.Token == token && last.Args.Count == 3 && last.Args[0] == name && last.Args[2] == itemToken
                && ClanStore.Now - last.Utc < OfferLogMergeSeconds && int.TryParse(last.Args[1], out int before)) {
                last.Args[1] = (before + amount).ToString();
                last.Utc = ClanStore.Now;
                return;
            }
            ClanRules.Log(clan, token, name, amount.ToString(), itemToken);
        }

        // A member at the hearth wants to know how the hall stands now; answered by the detail push.
        private static void OnScan(ServerRequest request) {
            ClanRecord clan = ClanRules.ClanOf(request.Sender.Account);
            if (clan == null || clan.Hearth == null) { request.Fail("$clans_err_not_in_clan"); return; }
            if (ClanStore.Now - StateOf(clan.Id).ScannedUtc >= AskedScanSeconds) { Scan(clan); }
            request.Ok();
        }

        // Forgets the clan's hearth (clans-admin hearth remove); the piece stays standing, cold.
        internal static void Remove(ClanRecord clan, string byName) {
            if (clan.Hearth == null) { return; }
            Forget(clan);
            ClanRules.Log(clan, "$clans_log_hearth_removed", byName ?? "");
            Changed(clan);
        }

        private static void Changed(ClanRecord clan) {
            Broadcaster.MarkDirectory();
            Broadcaster.MarkDetail(clan.Id);
            ClanStore.MarkDirty();
        }
    }
}
