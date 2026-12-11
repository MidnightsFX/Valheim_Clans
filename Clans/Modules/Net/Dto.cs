using Clans.Core;
using Clans.Server.Model;
using System.Collections.Generic;

namespace Clans.Net {
    // What clients are told. Each type writes itself from the server's records and reads itself back on the
    // client; keep Write and Read next to each other and in the same order.

    // One clan as everyone sees it (Join list, War page, nameplates).
    internal sealed class ClanSummary {
        internal long Id;
        internal string Name = "";
        internal EmblemData Emblem = new EmblemData();
        internal int Level;
        internal int MemberCount;
        internal bool Recruiting;
        internal string LeaderName = "";
        internal string Description = "";
        // For other mods (Clans.API): who leads every clan, not only the player's own.
        internal string LeaderAccount = "";
        // Which Guild Hearth is the clan's, and whether its hall is lit; where it stands only the clan's members are told.
        internal ZDOID HearthId = ZDOID.None;
        internal bool HallLit;

        internal static void Write(ZPackage pkg, ClanRecord clan, int level, MemberRecord leader) {
            pkg.Write(clan.Id);
            pkg.Write(clan.Name ?? "");
            (clan.Emblem ?? new EmblemData()).Write(pkg);
            pkg.Write(level);
            pkg.Write(clan.Members.Count);
            pkg.Write(clan.Recruiting);
            pkg.Write(leader?.LastCharacterName ?? "");
            pkg.Write(clan.Description ?? "");
            pkg.Write(leader?.Account ?? "");
            pkg.Write(clan.Hearth?.Zdo ?? ZDOID.None);
            pkg.Write(Server.HearthService.IsLit(clan));
        }

        internal static ClanSummary Read(ZPackage pkg) {
            return new ClanSummary {
                Id = pkg.ReadLong(),
                Name = pkg.ReadString(),
                Emblem = EmblemData.Read(pkg),
                Level = pkg.ReadInt(),
                MemberCount = pkg.ReadInt(),
                Recruiting = pkg.ReadBool(),
                LeaderName = pkg.ReadString(),
                Description = pkg.ReadString(),
                LeaderAccount = pkg.ReadString(),
                HearthId = pkg.ReadZDOID(),
                HallLit = pkg.ReadBool(),
            };
        }
    }

    internal sealed class WarSummary {
        internal long Id;
        internal long ClanA;
        internal long ClanB;
        internal WarState State;
        internal long ProposedUtc;
        internal long StartedUtc;
        internal long EndsUtc;
        internal int KillTarget;
        internal int KillsA;
        internal int KillsB;
        internal long PeaceOfferedBy;

        internal bool Involves(long clanId) => ClanA == clanId || ClanB == clanId;
        internal long Other(long clanId) => ClanA == clanId ? ClanB : ClanA;
        internal int KillsOf(long clanId) => ClanA == clanId ? KillsA : KillsB;

        internal static void Write(ZPackage pkg, WarRecord war) {
            pkg.Write(war.Id);
            pkg.Write(war.ClanA);
            pkg.Write(war.ClanB);
            pkg.Write((byte)war.State);
            pkg.Write(war.ProposedUtc);
            pkg.Write(war.StartedUtc);
            pkg.Write(war.EndsUtc);
            pkg.Write(war.KillTarget);
            pkg.Write(war.KillsA);
            pkg.Write(war.KillsB);
            pkg.Write(war.PeaceOfferedBy);
        }

        internal static WarSummary Read(ZPackage pkg) {
            return new WarSummary {
                Id = pkg.ReadLong(),
                ClanA = pkg.ReadLong(),
                ClanB = pkg.ReadLong(),
                State = (WarState)pkg.ReadByte(),
                ProposedUtc = pkg.ReadLong(),
                StartedUtc = pkg.ReadLong(),
                EndsUtc = pkg.ReadLong(),
                KillTarget = pkg.ReadInt(),
                KillsA = pkg.ReadInt(),
                KillsB = pkg.ReadInt(),
                PeaceOfferedBy = pkg.ReadLong(),
            };
        }
    }

    // One online player as everyone sees them.
    internal sealed class RosterEntry {
        internal string Account = "";
        internal string Name = "";
        internal long ClanId;
        internal long PartyId;
        internal long RaidId;
        internal int Squad;
        internal bool PartyLeader;
        // Their rank in their clan, so other mods (Clans.API) can tell anyone's rank, not only clanmates'.
        // RankIndex 0 is the leader, -1 when not in a clan; RankName is as stored (a token for untouched defaults).
        internal int RankId;
        internal int RankIndex = -1;
        internal string RankName = "";
        // Leads their raid, so other mods can tell any raid's leader (Clans.API).
        internal bool RaidLeader;

        internal void Write(ZPackage pkg) {
            pkg.Write(Account ?? "");
            pkg.Write(Name ?? "");
            pkg.Write(ClanId);
            pkg.Write(PartyId);
            pkg.Write(RaidId);
            pkg.Write(Squad);
            pkg.Write(PartyLeader);
            pkg.Write(RankId);
            pkg.Write(RankIndex);
            pkg.Write(RankName ?? "");
            pkg.Write(RaidLeader);
        }

        internal static RosterEntry Read(ZPackage pkg) {
            return new RosterEntry {
                Account = pkg.ReadString(),
                Name = pkg.ReadString(),
                ClanId = pkg.ReadLong(),
                PartyId = pkg.ReadLong(),
                RaidId = pkg.ReadLong(),
                Squad = pkg.ReadInt(),
                PartyLeader = pkg.ReadBool(),
                RankId = pkg.ReadInt(),
                RankIndex = pkg.ReadInt(),
                RankName = pkg.ReadString(),
                RaidLeader = pkg.ReadBool(),
            };
        }
    }

    // The receiving player's own standing.
    internal sealed class MyAccountInfo {
        internal string Account = "";
        internal long ClanId;
        internal int RankId;
        internal ClanPermission Permissions;
        internal List<long> Applications = new List<long>();

        internal static void Write(ZPackage pkg, string account, AccountRecord record, int rankId, ClanPermission permissions) {
            pkg.Write(account ?? "");
            pkg.Write(record?.ClanId ?? 0L);
            pkg.Write(rankId);
            pkg.Write((int)permissions);
            List<long> applications = record?.PendingApplications ?? new List<long>();
            pkg.Write(applications.Count);
            foreach (long id in applications) { pkg.Write(id); }
        }

        internal static MyAccountInfo Read(ZPackage pkg) {
            MyAccountInfo info = new MyAccountInfo {
                Account = pkg.ReadString(),
                ClanId = pkg.ReadLong(),
                RankId = pkg.ReadInt(),
                Permissions = (ClanPermission)(uint)pkg.ReadInt(),
            };
            int count = pkg.ReadInt();
            for (int i = 0; i < count; i++) { info.Applications.Add(pkg.ReadLong()); }
            return info;
        }
    }

    internal sealed class MemberInfo {
        internal string Account = "";
        internal string Name = "";
        internal int RankId;
        internal long JoinedUtc;
        internal long LastSeenUtc;
        internal bool Online;
    }

    internal sealed class ApplicationInfo {
        internal string Account = "";
        internal string Name = "";
        internal string Message = "";
        internal long CreatedUtc;
    }

    internal sealed class LogInfo {
        internal long Utc;
        internal string Token = "";
        internal string[] Args = new string[0];
    }

    // Everything a member sees about their own clan.
    internal sealed class ClanDetailInfo {
        internal long Id;
        internal string Name = "";
        internal string Description = "";
        internal string Status = "";
        internal EmblemData Emblem = new EmblemData();
        internal bool Recruiting;
        internal long Xp;
        internal int Level;
        internal long Treasury;
        internal List<RankDef> Ranks = new List<RankDef>();
        internal List<MemberInfo> Members = new List<MemberInfo>();
        internal List<ApplicationInfo> Applications = new List<ApplicationInfo>();
        internal List<LogInfo> Log = new List<LogInfo>();
        internal int SharedTabs;
        internal bool PersonalUnlocked;
        // Items put into the hearth toward the next level: prefab name -> amount.
        internal Dictionary<string, int> Contributions = new Dictionary<string, int>();
        // The clan hall's island type, when the clan has one. Where it is comes from Eternal Hall (Client.ClanHallClient).
        internal bool HasHall;
        internal string HallType = "";
        // The Guild Hearth and the server's latest count of the building around it, for this level and the next.
        internal bool HasHearth;
        internal UnityEngine.Vector3 HearthPosition;
        internal bool HallLit;
        internal int HallPieces;
        internal List<string> MissingStations = new List<string>();
        internal int NextPieces;
        internal List<string> NextMissingStations = new List<string>();

        internal static void Write(ZPackage pkg, ClanRecord clan, int level, System.Func<string, bool> isOnline, int logEntries) {
            pkg.Write(clan.Id);
            pkg.Write(clan.Name ?? "");
            pkg.Write(clan.Description ?? "");
            pkg.Write(clan.Status ?? "");
            (clan.Emblem ?? new EmblemData()).Write(pkg);
            pkg.Write(clan.Recruiting);
            pkg.Write(clan.Xp);
            pkg.Write(level);
            pkg.Write(clan.Treasury);

            pkg.Write(clan.Ranks.Count);
            foreach (RankDef rank in clan.Ranks) { rank.Write(pkg); }

            pkg.Write(clan.Members.Count);
            foreach (MemberRecord member in clan.Members.Values) {
                pkg.Write(member.Account ?? "");
                pkg.Write(member.LastCharacterName ?? "");
                pkg.Write(member.RankId);
                pkg.Write(member.JoinedUtc);
                pkg.Write(member.LastSeenUtc);
                pkg.Write(isOnline(member.Account));
            }

            pkg.Write(clan.Applications.Count);
            foreach (ApplicationRecord application in clan.Applications) {
                pkg.Write(application.Account ?? "");
                pkg.Write(application.CharacterName ?? "");
                pkg.Write(application.Message ?? "");
                pkg.Write(application.CreatedUtc);
            }

            int start = clan.Log.Count > logEntries ? clan.Log.Count - logEntries : 0;
            pkg.Write(clan.Log.Count - start);
            for (int i = start; i < clan.Log.Count; i++) {
                LogEntry entry = clan.Log[i];
                pkg.Write(entry.Utc);
                pkg.Write(entry.Token ?? "");
                List<string> args = entry.Args ?? new List<string>();
                pkg.Write(args.Count);
                foreach (string arg in args) { pkg.Write(arg ?? ""); }
            }

            pkg.Write(clan.Storage.SharedTabs.Count);
            pkg.Write(clan.Storage.PersonalUnlocked);
            pkg.Write(clan.LevelContributions.Count);
            foreach (KeyValuePair<string, int> item in clan.LevelContributions) {
                pkg.Write(item.Key ?? "");
                pkg.Write(item.Value);
            }
            pkg.Write(clan.Hall != null);
            if (clan.Hall != null) { pkg.Write(clan.Hall.Type ?? ""); }

            pkg.Write(clan.Hearth != null);
            if (clan.Hearth != null) {
                Server.HearthService.HallState hall = Server.HearthService.StateOf(clan.Id);
                pkg.Write(clan.Hearth.Position);
                pkg.Write(hall.Lit);
                pkg.Write(hall.Pieces);
                WriteNames(pkg, hall.MissingStations);
                pkg.Write(hall.NextPieces);
                WriteNames(pkg, hall.NextMissingStations);
            }
        }

        private static void WriteNames(ZPackage pkg, List<string> names) {
            pkg.Write(names.Count);
            foreach (string name in names) { pkg.Write(name ?? ""); }
        }

        private static void ReadNames(ZPackage pkg, List<string> into) {
            int count = pkg.ReadInt();
            for (int i = 0; i < count; i++) { into.Add(pkg.ReadString()); }
        }

        internal static ClanDetailInfo Read(ZPackage pkg) {
            ClanDetailInfo info = new ClanDetailInfo {
                Id = pkg.ReadLong(),
                Name = pkg.ReadString(),
                Description = pkg.ReadString(),
                Status = pkg.ReadString(),
                Emblem = EmblemData.Read(pkg),
                Recruiting = pkg.ReadBool(),
                Xp = pkg.ReadLong(),
                Level = pkg.ReadInt(),
                Treasury = pkg.ReadLong(),
            };

            int ranks = pkg.ReadInt();
            for (int i = 0; i < ranks; i++) { info.Ranks.Add(RankDef.Read(pkg)); }

            int members = pkg.ReadInt();
            for (int i = 0; i < members; i++) {
                info.Members.Add(new MemberInfo {
                    Account = pkg.ReadString(),
                    Name = pkg.ReadString(),
                    RankId = pkg.ReadInt(),
                    JoinedUtc = pkg.ReadLong(),
                    LastSeenUtc = pkg.ReadLong(),
                    Online = pkg.ReadBool(),
                });
            }

            int applications = pkg.ReadInt();
            for (int i = 0; i < applications; i++) {
                info.Applications.Add(new ApplicationInfo {
                    Account = pkg.ReadString(),
                    Name = pkg.ReadString(),
                    Message = pkg.ReadString(),
                    CreatedUtc = pkg.ReadLong(),
                });
            }

            int log = pkg.ReadInt();
            for (int i = 0; i < log; i++) {
                LogInfo entry = new LogInfo { Utc = pkg.ReadLong(), Token = pkg.ReadString() };
                int count = pkg.ReadInt();
                entry.Args = new string[count];
                for (int a = 0; a < count; a++) { entry.Args[a] = pkg.ReadString(); }
                info.Log.Add(entry);
            }

            info.SharedTabs = pkg.ReadInt();
            info.PersonalUnlocked = pkg.ReadBool();
            int contributions = pkg.ReadInt();
            for (int i = 0; i < contributions; i++) {
                string item = pkg.ReadString();
                info.Contributions[item] = pkg.ReadInt();
            }
            info.HasHall = pkg.ReadBool();
            if (info.HasHall) { info.HallType = pkg.ReadString(); }

            info.HasHearth = pkg.ReadBool();
            if (info.HasHearth) {
                info.HearthPosition = pkg.ReadVector3();
                info.HallLit = pkg.ReadBool();
                info.HallPieces = pkg.ReadInt();
                ReadNames(pkg, info.MissingStations);
                info.NextPieces = pkg.ReadInt();
                ReadNames(pkg, info.NextMissingStations);
            }
            return info;
        }

        internal RankDef Rank(int rankId) => Ranks.Find(r => r.Id == rankId);
        internal int RankIndex(int rankId) => Ranks.FindIndex(r => r.Id == rankId);
        internal MemberInfo Member(string account) => Members.Find(m => m.Account == account);

        internal int Contributed(string item) => Contributions.TryGetValue(item, out int amount) ? amount : 0;
    }

    // What a clan's shared tabs hold, for other mods (Clans.API). A tab someone has open is as they last sent it.
    internal sealed class StorageContents {
        internal sealed class Item {
            internal int Tab;
            // "" when the server does not know the item.
            internal string Prefab = "";
            internal int Stack;
            internal int Quality;
            internal int X;
            internal int Y;
            // Carries custom data (an Epic Loot enchantment, say), so it is more than a plain stack of its prefab.
            internal bool Custom;
        }

        internal long ClanId;
        // One per shared tab: the character name of whoever has it open, "" for nobody.
        internal List<string> OpenBy = new List<string>();
        internal List<Item> Items = new List<Item>();

        internal void Write(ZPackage pkg) {
            pkg.Write(ClanId);
            pkg.Write(OpenBy.Count);
            foreach (string name in OpenBy) { pkg.Write(name ?? ""); }
            pkg.Write(Items.Count);
            foreach (Item item in Items) {
                pkg.Write(item.Tab);
                pkg.Write(item.Prefab ?? "");
                pkg.Write(item.Stack);
                pkg.Write(item.Quality);
                pkg.Write(item.X);
                pkg.Write(item.Y);
                pkg.Write(item.Custom);
            }
        }

        internal static StorageContents Read(ZPackage pkg) {
            StorageContents contents = new StorageContents { ClanId = pkg.ReadLong() };
            int tabs = pkg.ReadInt();
            for (int i = 0; i < tabs; i++) { contents.OpenBy.Add(pkg.ReadString()); }
            int items = pkg.ReadInt();
            for (int i = 0; i < items; i++) {
                contents.Items.Add(new Item {
                    Tab = pkg.ReadInt(),
                    Prefab = pkg.ReadString(),
                    Stack = pkg.ReadInt(),
                    Quality = pkg.ReadInt(),
                    X = pkg.ReadInt(),
                    Y = pkg.ReadInt(),
                    Custom = pkg.ReadBool(),
                });
            }
            return contents;
        }
    }
}
