using Clans.UI;
using UnityEngine;

namespace Clans.Compat {
    // Auga replaces the inventory's row of round buttons, where the Clan button and the activity tracker's button
    // go without it (InventoryHooks, TrackerMenu), with its own row of diamond buttons under the character's name.
    // Other mods put their buttons in that row through Auga's API (Compat/AugaAPI.cs): Auga keeps each one, draws
    // it in its own style and calls the action given here on a click. Adding an ID again only updates it, so this
    // runs for every new inventory screen, each of which has a new tracker menu.
    internal static class AugaLinks {
        internal const string ClanButton = "Clans_Button";
        internal const string TrackerButton = "Clans_TrackerButton";

        // False when this Auga has no such row (one older than its API 1.7.0): the call stayed on the stub.
        internal static bool Register(InventoryGui gui) {
            if (Auga.API.IsLoaded() == false) { return false; }
            if (Auga.API.PlayerPanel_AddLink(ClanButton, ClansAssets.BundleSprite("clans_button"), "$clans_button_tooltip", ClansWindow.Toggle) == false) {
                return false;
            }
            TrackerMenu.CreateForAuga(gui);
            return true;
        }

        internal static bool Add(string id, Sprite icon, string tooltip, System.Action onClick) => Auga.API.PlayerPanel_AddLink(id, icon, tooltip, onClick);

        internal static void SetVisible(string id, bool visible) => Auga.API.PlayerPanel_SetLinkVisible(id, visible);

        internal static GameObject Get(string id) => Auga.API.PlayerPanel_GetLink(id);
    }
}
