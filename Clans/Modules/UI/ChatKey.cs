using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Valheim.SettingsGui;

namespace Clans.UI {
    // The game opens chat with a fixed key, Enter. This lets players re-assign it on the game's Keyboard & Mouse page,
    // like its other keys: the game saves, loads and resets every key that is marked as rebindable.
    internal static class ChatKey {
        internal const string Name = "Chat";

        // Before ZInput.Load reads the saved keys.
        [HarmonyPatch(typeof(ZInput), "ResetKBMButtons")]
        private static class RebindablePatch {
            private static void Postfix(ZInput __instance) {
                if (__instance.m_buttons.TryGetValue(Name, out ZInput.ButtonDef chat)) { chat.Rebindable = true; }
            }
        }

        // A copy of the console's row at the end of the first column, where it leaves the rows of the columns paired.
        [HarmonyPatch(typeof(KeyboardMouseSettings), nameof(KeyboardMouseSettings.Initialize))]
        private static class RowPatch {
            private static void Prefix(KeyboardMouseSettings __instance) {
                KeySetting console = __instance.m_keys.Find(k => k.m_keyName == "Console");
                int index = __instance.m_keyRows;
                if (console == null || index > __instance.m_keys.Count || __instance.m_keys.Exists(k => k.m_keyName == Name)) { return; }
                RectTransform row = Object.Instantiate(console.m_keyTransform, console.m_keyTransform.parent, false);
                row.name = Name;
                row.SetSiblingIndex(__instance.m_keys[index - 1].m_keyTransform.GetSiblingIndex() + 1);
                // The page is localized after this, so its labels still hold their tokens.
                foreach (TMP_Text text in row.GetComponentsInChildren<TMP_Text>(true)) {
                    if (text.text.StartsWith("$")) { text.text = "$settings_chat"; }
                }
                // Auga's rows show the key they name themselves.
                Component auga = row.GetComponent("AugaBindingDisplay");
                if (auga != null) { Traverse.Create(auga).Field("AutomaticKeyName").SetValue(Name); }

                __instance.m_keys.Insert(index, new KeySetting { m_keyName = Name, m_keyTransform = row, m_blockedButtons = new KeyCode[0] });
                // A gamepad moves from the last rows to the Back and OK buttons. Auga's page has one column for both.
                Button last = row.GetComponentInChildren<Button>(true);
                if (__instance.m_bottomRightKeyButton == __instance.m_bottomLeftKeyButton) { __instance.m_bottomRightKeyButton = last; }
                __instance.m_bottomLeftKeyButton = last;
                // The rows fill one column and then the next, as many to a column as fit.
                __instance.m_keyRows++;
                if (row.parent.TryGetComponent(out GridLayoutGroup grid)) {
                    if (grid.constraint == GridLayoutGroup.Constraint.FixedRowCount) { grid.constraintCount++; }
                    ((RectTransform)grid.transform).sizeDelta += new Vector2(0f, grid.cellSize.y + grid.spacing.y);
                }
            }
        }
    }
}
