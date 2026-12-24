# Clans

Clans for Valheim, inspired by the guilds of Guild Wars. A Guild Hall your clan builds in the world, member ranks, clan activities, shared storage and party support.

Around that, Clans adds what several large groups need to share one server, whether they play together or
against each other: parties and raids, clan wars, chat channels, clan-only map
sharing, guild portals, and tombstones that only your clan can open.

![The Clans window](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanLandingPage.png?raw=true)

## Reporting issues or feedback
Got a bug to report or just want to chat about the mod? Drop by the discord or github.

[![discord logo](https://i.imgur.com/uE6umQE.png)](https://discord.gg/Dmr9PQTy9m)
[![github logo](https://i.imgur.com/lvbP5OF.png)](https://github.com/MidnightsFX/Valheim_Clans)

## Installation

Install with a mod manager, or put `Clans.dll` in `BepInEx/plugins` alongside Jotunn, YamlDotNet and Item
Favorite Framework. Clans must be installed on the server and on every client.

## The Clans window

Open it with the **Clan** button in the row of round buttons at the top right of the inventory. The vanilla PvP
toggle moves into the window's header. With Auga, the Clan button is in the row of buttons under your character's
name instead, and the PvP toggle stays in Auga's PvP tab. If another mod replaces the inventory screen, set a hotkey
for the window in the client settings instead.

- **Without a clan**, the window lists the server's clans so you can apply to one, or found your own for a fee.
- **In a clan**, it has the Overview, Members, War, Activities, Storage, Hall and Party tabs (Hall only
  with Eternal Hall on the server).

## Parties and raids

- **Parties of up to five.** Party members show on each other's map and cannot hurt each other, even with
  PvP on.
- **Raids** join up to four parties under one raid leader, who can move members between squads.
- **Invite from the Party tab.** Pick from the players nearby, your clanmates or everyone online, or search by
  name.
- **Invitations** pop up as a notice on the HUD and wait at the top of the inventory screen until you accept
  or decline them.
- **Invites in chat.** Post your party or clan invite to chat (`/pinvite`, `/cinvite`) and anyone who sees it
  can join from there.
- **Party frame.** Your squad and the rest of your raid, with their health, on the left of the HUD.

![Party tab](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanParty.png?raw=true)

| Invitation on the HUD | Invitations in the inventory | Party frame |
|---|---|---|
| ![Party invitation notice](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/PartyInvite.png?raw=true) | ![Invitations panel](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanParty2.png?raw=true) | ![Party frame](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanParty3.png?raw=true) |

## Features

### Ranks and members

A clan starts with five ranks. The leader can rename, reorder, add and remove ranks, and choose what each one
may do: invite, kick, promote, manage wars, use storage, take from the treasury, manage guild portals and more. Membership is per
account, so all of a player's characters belong to the same clan.

![Members tab](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanOnline.png?raw=true)

### Emblems

Pick a background shape in a colour, then a symbol on top: a rune in a second colour, or a creature trophy.
The emblem shows above your clanmates' heads and on your clan's banners.

![Emblem editor](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/EmblemEditor.png?raw=true)

### Treasury and storage

The treasury lives in the **Guild Coffer**, a chest in your Guild Hall: open it and the treasury shows as coins
to put in or, if your rank may, take out. Away from home, the **Clan coffer** button on Haldor's, Hildir's and the
Bog Witch's store does the same.

Clan storage opens at the **Guild Chests** in your lit hall, and every Guild Chest opens the same tabs. The hall's
level gives the shared tabs, and from level 3 a personal tab for every member. What you store stays at the hall;
the Storage tab of the Clans window only lets items be taken out, and the panel says what clan storage takes.
With clan storage turned off on the server, the treasury still works.

| A Guild Chest | The Guild Coffer |
|---|---|
| ![A Guild Chest open](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/GuildChest.png?raw=true) | ![The Guild Coffer open](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/GuildCoffer.png?raw=true) |

![Storage tab](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanStorage.png?raw=true)

### Hall island

With Eternal Hall installed, a clan can also own a hall island: an island of its own beyond the edge of the world,
in the biome it chooses. A rank allowed to buy the hall goes to Hildir and uses her alt-use (Shift + E) to open the Hall
tab, where the islands are for sale for treasury coins. A clan has one hall, and gives it back when it disbands.

Every member can then teleport to the island from the Hall tab, and back again with Return or the island's
monument, which brings them to where they left from (or to their spawn point). The server decides what players
may carry each way: only weapons, armor, tools, food and potions; anything a portal takes; or everything.

![Hall tab](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/HallTab.png?raw=true)

### Wars

One clan declares war, optionally with a kill target, and the other accepts. While at war, the two clans'
members can fight each other whatever their PvP setting. A war ends in peace, when its time runs out, or when
one side reaches the kill target.

| Declaring war | At war |
|---|---|
| ![Declaring war](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/War.png?raw=true) | ![At war](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/War2.png?raw=true) |

### Tombstone lock

Only a tombstone's owner and their clanmates can open it, so nobody can loot a player killed in PvP. Owners can
also make theirs private.

![A locked tombstone](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/War3.png?raw=true)

### Guild portals

Ranks allowed to manage guild portals can make a portal their clan's. Look at a portal to see whose it is, and use its
alt-use (Shift + E) to switch it.

| Portal | Who can go through | Who can change it |
|---|---|---|
| Public | Anyone | Anyone |
| Guild | Members of the clan | Ranks allowed to manage guild portals |

Changing a portal means its tag, whose it is and taking it down with a hammer; weapons and creatures can still break
it. Both ends count: nobody goes through to a portal they may not use. A guild portal links only to portals of the
same clan or the same builder, so a stranger's portal with the same tag cannot take its place. The server setting Guild
Portals turns this off. For private portals, add Adjustable Portals and turn them on in its settings.

### Clan activities

A clan starts an activity at its lit Guild Hearth (alt-use on the hearth), on Easy, Normal or Hard, with an
offering, and runs one of each at a time. There are no weekly lockouts: a clan runs them as often as it can pay.
Each pays out clan experience, treasury coins and rewards for everyone who took part.

- **Trophy Hunt:** hunt the creatures your clan is given, bosses included. Every member's kills count.
- **Race:** carry chests from a start totem to a destination far away, a chest beside a finish runestone. Carts
  and ships may carry them, portals may not.
- **World Boss Battles:** a raid gate, a stone portal, appears in the boss's biome. The clan gathers there, and a rank allowed to
  start activities makes the offering (the boss's trophy and coins) to begin. With Eternal Hall, everyone at the
  gate is sent to an arena island for that biome (without it, the fight is at the gate); members can go through the gate again while the fight runs, and
  the island's monument brings them back. Nothing can be built on an arena. The boss comes first, and a new wave
  arrives every few minutes for as long as it stands, so the raid is a race against the swarm. Its death ends the
  fight.

Party and raid members roll Need, Greed or Pass for an activity's magic item rewards (with Item Favorite
Framework and Epic Loot). The activity tracker under the minimap shows how your clan's activities are going.

![Activities tab](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ClanActivity.png?raw=true)

![Activity tracker](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/ActivityTracker.png?raw=true)

### Chat channels

Global (`/g`), Clan (`/c`), Party (`/p`) and Raid (`/r`) channels, each with its own tab, and item links
(Shift + right-click an item). The clan's status message greets members in chat when they log in. Enter opens
chat, also while your inventory is open; pick another key for it in the game's Keyboard & Mouse settings. Links and
tabs can be clicked while you are typing or your inventory is open; at other times new messages show without getting
in the mouse's way. The client setting Chat Hover changes this.

With Valheim Enforcer 0.41.0 or later on the server, Global chat can also be posted to a Discord channel. Set it up in
Enforcer's settings; Clan, Party and Raid chat never leave the game.

![Clans chat](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/Chat.png?raw=true)

### Movable HUD

Drag the party frame, the activity tracker and the chat panel wherever you like, with the Layout button in the
window header. They may hang past the edge of a small screen; the client setting Keep HUD On Screen keeps them
wholly on it.

![Moving the HUD](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/LayoutAdjust.png?raw=true)

### Also

- **Clan map.** Send map pings to your clan only, show your position to your clan only, and share your Epic
  Loot bounties with clanmates, each with a switch on the large map.
- **Clan log.** Every important action shows in the Overview tab's recent activity.

## The Guild Hall

A clan's home is its **Guild Hall**: the ground around its **Guild Hearth**, a hearth a rank allowed to tend it
builds wherever the clan settles (one per clan, not too close to another clan's). The hearth burns by itself, and
the hall stands, while enough building and the crafting stations its level asks for stand around it. Build too
little, or take a station away, and the fire goes out: the hall's chests, coffer and kitchen close until it burns
again. A clan's level is its hall's.

![A Guild Hall](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/GuildHall.png?raw=true)

Members raise the hall by putting what its next level asks for into the fire (use the hearth, or use an item on
it). It rises once everything is in, the treasury holds the level's coins and the next level's building stands
around the hearth. The hearth tells members what is still missing. Server admins can also ask for the clan
experience activities and wars give.

![What the Guild Hearth tells members](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/GuildHearth.png?raw=true)

Offerings not yet spent on a level are never lost. If the hearth is taken down, they spill out where it stood; if it
vanished while the server was off, or the clan disbands, they go to the leader's mailbox.

What each level asks for and gives, by default:

| Level | Building around the hearth | Offering | Members | Shared tabs |
|---|---|---|---|---|
| 1 | 500 pieces within 30 m, workbench, forge | | 10 | 1 |
| 2 | 700 within 32 m, + cauldron | 200 Wood, 150 Stone, 50 Resin, 20 Deer hide, 250 coins | 12 | 2 |
| 3 | 900 within 35 m, + stonecutter | 150 Fine wood, 100 Core wood, 30 Bronze, 10 Troll hide, 500 coins | 15 | 2 + personal |
| 4 | 1,200 within 38 m, + artisan table | 100 Ancient bark, 50 Iron, 20 Guck, 20 Withered bone, 1,000 coins | 18 | 3 |
| 5 | 1,500 within 40 m, + spinning wheel | 50 Silver, 30 Wolf pelt, 50 Obsidian, 20 Crystal, 1,500 coins | 20 | 3 |
| 6 | 1,900 within 43 m, + black forge | 50 Black metal, 50 Linen thread, 30 Tar, 15 Lox pelt, 2,500 coins | 25 | 4 |
| 7 | 2,400 within 46 m, + galdr table | 100 Yggdrasil wood, 30 Refined eitr, 40 Carapace, 10 Black core, 3,500 coins | 30 | 4 |
| 8 | 3,000 within 49 m | 100 Blackwood, 30 Flametal, 30 Asksvin hide, 40 Ceramic plate, 5,000 coins | 35 | 5 |
| 9 | 3,800 within 52 m | 60 Flametal, 50 Charred bone, 10 Morgen sinew, 60 Refined eitr, 7,500 coins | 40 | 5 |
| 10 | 5,000 within 55 m | 100 Flametal, 20 Black core, 5 Morgen heart, 80 Ceramic plate, 10,000 coins | 50 | 5 |

### Feasts in the hall

Any feast set out inside your lit hall serves 10 plus 2 for every clan member, so the clan's food goes further.
Clan members who eat from it there also get the **Guild Feast** effect: more health, stamina and eitr (+5 each at
level 1, more as the hall rises), for one minute per point of your comfort at level 1, up to two and a half at
level 10. Eat somewhere cosy. Anyone else eats it as a plain feast.

**Guild Banquets** are the grind for the best of it. A **Guild Kitchen**, a cauldron only your lit hall can use,
cooks one banquet per biome from three of that biome's vanilla feasts and plenty of its other food. Set out with
the serving tray, a banquet feeds a Guild Feast twice as strong, for half as long again.

## Clan banners

Clan members can build clan banners in seven colours: white, black, blue, red, green, yellow and orange. Each
is built like the vanilla banner of its colour, from the same recipe, and shows the builder's clan emblem to
everyone. Only clan members can build them.

![Clan banners](https://github.com/MidnightsFX/Valheim_Clans/blob/master/docs/Banners.png?raw=true)

## Configuration files

The YAML files live in `BepInEx/config/Clans/`. The server's copies are sent to every player, changes are picked
up as soon as a file is saved, and server admins can also edit them in game from the Mod Config menu. Each file
explains its own settings at the top.

| File | What it sets |
|---|---|
| `ranks.yaml` | The ranks and permissions a newly founded clan starts with. |
| `levels.yaml` | Each Guild Hall level: the building, offering and coins it needs, and its members, storage tabs and Guild Feast. |
| `emblems.yaml` | The emblem backgrounds, symbols and colours players can pick from. |
| `storage.yaml` | Which items may be stored. |
| `activities.yaml` | The activities: offerings, difficulty, targets, bosses, raid waves and rewards. |
| `banquets.yaml` | The Guild Banquets: what each is cooked from, and how strong and long its Guild Feast is. |

## Compatibility

- **Eternal Hall:** hall islands a clan buys from Hildir and teleports to, and the arena islands World Boss
  raids are fought on.
- **Epic Loot:** magic item rewards, item tooltips in chat, and shared bounties.
- **Star Level System, Epic Loot and Valheim Fortress** are all needed for World Boss raids; Valheim Fortress
  0.41 or newer brings the boss first and the timed waves.
- **Item Favorite Framework:** Need / Greed / Pass rolls for activity loot.
- **My Little UI:** its item links show in the Clans chat.
- **Chatter:** Clans chat lines go into Chatter's window.
- **Adjustable Portals:** with its private portals turned on, a box in the portal naming window replaces the switch and
  makes a portal public, your guild's or private to its builder. Its list, map and starfield offer only the portals you
  may use (Adjustable Portals 0.10.0 or newer).
- **Auga:** the Clan and activity tracker buttons sit in the row under your character's name, and the Clans
  window, its dialogs and the Clans HUD take Auga's look (Auga 1.4.1 or newer; the client setting Auga Look turns
  the look off). With an older Auga, open the Clans window with its hotkey.
- **Path of Valheiman and Aesir Lineage:** the Clan button shares the inventory's row evenly with their buttons (Aesir
  Lineage 0.9.1 or newer when all three are installed).
- **Not compatible** with Smoothbrain's Groups and Guilds mods, which do the same job.

## For mod authors

Other mods can ask Clans who is in which clan, party and raid, each clan's level, each member's rank and
rights, and who may use a guild portal. On the server they can also add and take a clan's treasury coins and storage
items, and hear about joins, leaves, rank changes and level ups as they happen. A one-file soft-dependency shim and
the full reference are in the Clans repository, under `ClansAPI/` and `docs/API.md`.

<!--
AI_Assisted_Creation: This assembly was partially or fully created with the assistance of generative AI (Claude Code, using Anthropic's Claude models).
AI_Model_Vendor: Anthropic
-->
