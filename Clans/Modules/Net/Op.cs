namespace Clans.Net {
    // Message types on the two Clans channels. The numbers are the wire format: append, never renumber.
    // 100-199 travel client -> server, 200-299 server -> client. Retired in 1.2.0, never reuse: 124, 125, 127-129, 155, 163, 225.
    internal enum Op : ushort {
        None = 0,

        // ---- client -> server ----
        Hello = 100,
        Ping = 101,

        CreateClan = 110,
        ConfirmCreateFee = 111,
        Apply = 112,
        WithdrawApplication = 113,
        ResolveApplication = 114,
        Leave = 115,
        Kick = 116,
        SetRank = 117,
        TransferLeader = 118,
        Disband = 119,
        EditInfo = 120,
        EditEmblem = 121,
        EditRanks = 122,
        RequestDetail = 123,
        CancelCreate = 126,

        ProposeWar = 130,
        RespondWar = 131,
        CancelWarProposal = 132,
        OfferPeace = 133,
        RespondPeace = 134,
        ReportPvpDeath = 135,

        CreateParty = 140,
        InviteParty = 141,
        RespondInvite = 142,
        LeaveParty = 143,
        KickParty = 144,
        SetPartyLeader = 145,
        InviteSquadToRaid = 146,
        LeaveRaid = 147,
        MoveToSquad = 148,
        SetRaidLeader = 149,

        ChatSend = 190,
        ChatPostInvite = 191,
        ChatJoinInvite = 192,
        ChatAttach = 193,
        PlayerStatus = 150,
        MapSharing = 151,
        BountyReport = 152,

        OpenStorage = 160,
        StorageSnapshot = 161,
        CloseStorage = 162,

        // Another mod asking what the clan's shared tabs hold (Clans.API.RequestStorageJson).
        ReadStorage = 164,
        RegisterHearth = 165,
        OfferHearth = 166,
        ScanHearth = 167,

        StartActivity = 170,
        CancelActivity = 171,
        BeginActivity = 172,
        ReportKill = 173,
        ReportWorldBossState = 174,
        ReportRaceChests = 176,
        TakeRaceChest = 177,

        AckDelivery = 180,

        // The clan hall: what can be bought, and buying it (Server.HallService).
        HallOffer = 185,
        BuyHall = 186,

        // A portal the clan's or public (Server.PortalService).
        SetGuildPortal = 187,

        // ---- server -> client ----
        Welcome = 200,
        Response = 201,
        Pong = 202,

        DirectoryFull = 210,
        RosterFull = 212,
        MyAccount = 214,
        ClanDetail = 215,

        PartyState = 220,
        Invite = 221,
        InviteClosed = 222,
        PartyPositions = 223,
        ClanPositions = 224,
        ClanBounties = 226,

        StorageLease = 230,
        StorageResync = 231,
        StorageClosed = 232,

        ActivityState = 240,
        HuntTargetsGlobal = 241,
        // Go over to a World Boss raid's arena island (Server.ArenaService).
        ArenaTravel = 242,

        RewardGrant = 245,
        Notify = 250,
        ChatMessage = 255,
        ChatAttachments = 256,
    }
}
