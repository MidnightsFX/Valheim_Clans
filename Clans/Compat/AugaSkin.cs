using Clans.Settings;
using Clans.UI;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Clans.Compat {
    // Auga's look for the Clans prefabs, used by ClansStyle in place of the vanilla one while Auga is installed (and
    // the Client setting "Auga Look" is on). Everything is restyled in place: no object is replaced, renamed or
    // moved, so the code that binds the prefabs by name and the layout groups that place them work as they do
    // without Auga. Auga's own art comes through its API (Compat/AugaAPI.cs):
    // - wood panels get an Auga panel (its dark gradient, and corner marks on the large ones) laid behind them;
    // - buttons take the art of Auga's medium button, sampled once from one made through the API, with Auga's
    //   upper-case caption that brightens on hover; tall buttons and those without a caption (the No Clan tiles,
    //   the layout button) become flat dark cards instead, which Auga's button art cannot stretch to;
    // - tabs become Auga's caption-only tabs, the current one white;
    // - lists, rows, text fields and the separator under the tabs become Auga's flat dark boxes and lines;
    // - checkboxes and scrollbars are restyled by Auga itself;
    // - texts take Auga's Source Sans Pro (titles keep the game's Norse font), section headers its upper-case
    //   headers, and colours move to Auga's browns and gold.
    // Whatever this cannot restyle (an Auga without these calls) is left for ClansStyle's vanilla pass, which runs
    // afterwards on every image still carrying one of the placeholder sprites.
    internal static class AugaSkin {
        // Auga's palette (the values of Auga.API's colour strings), parsed once.
        internal static readonly Color Brown1 = Hex("#EAE1D9");
        internal static readonly Color Brown2 = Hex("#D1C9C2");
        internal static readonly Color Brown3 = Hex("#A39689");
        internal static readonly Color Brown4 = Hex("#706457");
        internal static readonly Color Brown5 = Hex("#2E2620");
        internal static readonly Color Brown7 = Hex("#181410");
        internal static readonly Color BrightGold = Hex("#EAA800");
        private static readonly Color SelectionBlue = new Color(0.129f, 0.388f, 0.533f, 0.75f);

        private const string PanelName = "Clans_AugaPanel";
        // A wood panel at least this large gets Auga's corner marks; on a small one they would crowd the content.
        private static readonly Vector2 CornerPanelSize = new Vector2(300f, 200f);
        // Auga's button art stretches only sideways; a button taller than this becomes a card.
        private const float MaxButtonHeight = 60f;
        // Room for the slanted ends of Auga's button art on each side of a caption, on top of the prefab's inset.
        private const float CaptionMargin = 10f;
        // Auga's section headers (its restyler's HeaderFontSize), and how far a long one may shrink.
        private const float HeaderFontSize = 18f;
        private const float MinHeaderFontSize = 12f;

        private sealed class ButtonLook {
            internal Sprite Up;
            internal Image.Type Type;
            internal float PixelsPerUnit;
            internal SpriteState States;
            internal ColorBlock Colors;
        }

        private static bool sampled;
        private static ButtonLook buttonLook;
        private static TMP_FontAsset boldFont;
        private static TMP_FontAsset regularFont;

        internal static bool Active => ClansConfig.AugaLook != null && ClansConfig.AugaLook.Value
            && ModPresence.Is(ModPresence.Capability.Auga) && Auga.API.IsLoaded();

        internal static void Apply(GameObject root) {
            Sample();
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true)) { Try(text, StyleText); }
            foreach (Image image in root.GetComponentsInChildren<Image>(true)) { Try(image, StyleImage); }
            foreach (Button button in root.GetComponentsInChildren<Button>(true)) { Try(button, StyleButton); }
            foreach (Toggle toggle in root.GetComponentsInChildren<Toggle>(true)) { Try(toggle, StyleToggle); }
            foreach (TMP_InputField field in root.GetComponentsInChildren<TMP_InputField>(true)) { Try(field, StyleField); }
            foreach (Scrollbar scrollbar in root.GetComponentsInChildren<Scrollbar>(true)) { Try(scrollbar, StyleScrollbar); }
        }

        private static void Try<T>(T target, Action<T> style) where T : Component {
            try {
                style(target);
            } catch (Exception e) {
                Logger.LogDebug($"Clans could not give '{target.name}' Auga's look: {e.Message}");
            }
        }

        // Auga hands out its fonts, but its button art only on buttons it makes: one is made off screen, under an
        // inactive holder so none of its scripts run, and its look is kept.
        private static void Sample() {
            if (sampled) { return; }
            sampled = true;
            boldFont = Auga.API.GetBoldFontAsset();
            regularFont = Auga.API.GetRegularFontAsset();
            GameObject holder = new GameObject("Clans_AugaSample");
            holder.SetActive(false);
            try {
                Button sample = Auga.API.MediumButton_Create(holder.transform, "Sample", "");
                if (sample != null && sample.targetGraphic is Image image && image.sprite != null) {
                    buttonLook = new ButtonLook {
                        Up = image.sprite,
                        Type = image.type,
                        PixelsPerUnit = image.pixelsPerUnitMultiplier,
                        States = sample.spriteState,
                        Colors = sample.colors,
                    };
                }
            } catch (Exception e) {
                Logger.LogDebug($"Clans could not read Auga's button look: {e.Message}");
            } finally {
                UnityEngine.Object.Destroy(holder);
            }
            if (buttonLook == null) { Logger.LogInfo("This Auga gives no button art; Clans' buttons get Auga's flat look."); }
            if (boldFont == null) { Logger.LogInfo("This Auga gives no fonts; Clans' texts keep the game's fonts in Auga's colours."); }
        }

        // The same roles as ClansStyle.RoleOf: Title and ClanName keep the game's Norse font, *Header texts become
        // Auga's section headers, bold texts take Auga's bold face (which carries the weight), the rest its regular.
        private static void StyleText(TMP_Text text) {
            bool typed = text.GetComponentInParent<TMP_InputField>(true) != null;
            string name = text.name;
            if (typed == false && (name == "Title" || name == "ClanName")) {
                VanillaFonts.Apply(text, VanillaFonts.Role.NorseBoldOutline);
                text.color = WithAlpha(Brown1, text.color.a);
                return;
            }
            bool header = typed == false && name.EndsWith("Header");
            bool bold = header || (text.fontStyle & FontStyles.Bold) != 0 || (boldFont != null && text.font == boldFont);
            SetFont(text, bold);
            if (header) {
                text.fontStyle |= FontStyles.UpperCase;
                text.color = WithAlpha(Brown1, text.color.a);
                // Auga's font stands taller than the Norse one the prefab's header slots were sized for, and
                // TextMeshPro drops a line taller than its box: a header shrinks to fit instead, from Auga's size.
                float size = Mathf.Min(text.enableAutoSizing ? text.fontSizeMax : text.fontSize, HeaderFontSize);
                text.enableAutoSizing = true;
                text.fontSizeMax = size;
                text.fontSizeMin = Mathf.Min(size, MinHeaderFontSize);
            } else {
                text.color = MapColor(text.color);
            }
        }

        private static void SetFont(TMP_Text text, bool bold) {
            TMP_FontAsset font = bold ? boldFont : regularFont;
            if (font == null) {
                // An Auga without the font getters: the game's fonts, as without Auga.
                bool typed = text.GetComponentInParent<TMP_InputField>(true) != null;
                VanillaFonts.Apply(text, typed ? VanillaFonts.Role.AveriaSerifLibre
                    : bold ? VanillaFonts.Role.AveriaSerifLibreOutline : VanillaFonts.Role.AveriaSansLibreOutline);
                return;
            }
            text.font = font;
            if (font.material != null) { text.fontSharedMaterial = font.material; }
            text.fontStyle &= ~FontStyles.Bold;
        }

        // Auga's own mapping for panels it restyles (AugaPanelRestyler.MapColor): whites and greys become its browns,
        // the warm accents (the game's orange titles and yellow names) its gold; other colours stay.
        internal static Color MapColor(Color color) {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (s < 0.2f) {
                if (v > 0.8f) { return WithAlpha(Brown1, color.a); }
                if (v > 0.55f) { return WithAlpha(Brown2, color.a); }
                if (v > 0.3f) { return WithAlpha(Brown3, color.a); }
                return color;
            }
            if (h >= 0.07f && h <= 0.18f && v > 0.5f) { return WithAlpha(BrightGold, color.a); }
            return color;
        }

        // Selectables' own images are left to their passes below.
        private static void StyleImage(Image image) {
            string sprite = image.sprite != null ? image.sprite.name : null;
            if (sprite == null || image.GetComponent<Selectable>() != null) { return; }
            if (sprite.StartsWith("woodpanel", StringComparison.Ordinal)) {
                AddPanel(image);
            } else if (sprite == "item_background") {
                // List frames and rows: Auga's dark boxes, as light or dark as the prefab made them.
                Flat(image, WithAlpha(Brown7, image.color.a));
            } else if (sprite == "text_field") {
                // A tile in the emblem editor's grids, behind its symbol or colour.
                Flat(image, WithAlpha(Brown7, 0.8f));
            } else if (sprite == "panel_separator") {
                Flat(image, Brown4);
            }
        }

        // The wood stays as an invisible click blocker; the Auga panel is drawn in its place, behind its children.
        private static void AddPanel(Image wood) {
            RectTransform rect = (RectTransform)wood.transform;
            bool corners = rect.rect.width >= CornerPanelSize.x && rect.rect.height >= CornerPanelSize.y;
            GameObject panel = Auga.API.Panel_Create(wood.transform, rect.rect.size, PanelName, corners);
            if (panel == null) { return; }
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            panel.transform.SetAsFirstSibling();
            LayoutElement layout = panel.GetComponent<LayoutElement>() ?? panel.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            // The Clans prefab draws its own shadow (a Darken beside the wood) where it wants one.
            Transform darken = panel.transform.Find("Darken");
            if (darken != null) {
                darken.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(darken.gameObject);
            }
            wood.sprite = null;
            wood.color = Color.clear;
        }

        private static void Flat(Image image, Color color) {
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.material = null;
            image.color = color;
        }

        private static void StyleButton(Button button) {
            Sprite sprite = (button.targetGraphic as Image)?.sprite;
            if (sprite == null) { return; }
            if (sprite.name == "button_tab") {
                StyleTab(button);
            } else if (sprite.name == "button") {
                TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
                float height = ((RectTransform)button.transform).rect.height;
                if (buttonLook != null && texts.Length == 1 && height <= MaxButtonHeight) {
                    StyleCaptioned(button, texts[0]);
                } else {
                    StyleCard(button);
                }
            }
        }

        private static void StyleCaptioned(Button button, TMP_Text caption) {
            Image image = (Image)button.targetGraphic;
            image.sprite = buttonLook.Up;
            image.type = buttonLook.Type;
            image.pixelsPerUnitMultiplier = buttonLook.PixelsPerUnit;
            image.material = null;
            image.color = Color.white;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = buttonLook.States;
            button.colors = buttonLook.Colors;

            SetFont(caption, true);
            caption.fontStyle |= FontStyles.UpperCase;
            Vector4 margin = caption.margin;
            caption.margin = new Vector4(margin.x + CaptionMargin, margin.y, margin.z + CaptionMargin, margin.w);
            FitCaption(caption);
            // Auga's medium button caption (its ColorButtonTextValues).
            AugaLabelColors.Add(button, caption, Brown3, Brown1, Brown4, Brown4);
        }

        // A tile or an icon button: a flat dark box that lightens under the pointer.
        private static void StyleCard(Button button) {
            Image image = (Image)button.targetGraphic;
            Flat(image, Color.white);
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock {
                normalColor = WithAlpha(Brown7, 0.65f),
                highlightedColor = WithAlpha(Brown4, 0.45f),
                pressedColor = WithAlpha(Brown7, 0.9f),
                selectedColor = WithAlpha(Brown4, 0.45f),
                disabledColor = WithAlpha(Brown7, 0.3f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f,
            };
        }

        // Auga's caption-only tabs (the compendium's): upper case, dim until pointed at, the current one white. The
        // current tab is the disabled one (UiBind.SetTabSelected). The tab keeps its image, clear, to catch clicks.
        private static void StyleTab(Button tab) {
            Image image = (Image)tab.targetGraphic;
            Flat(image, Color.clear);
            tab.transition = Selectable.Transition.None;
            TMP_Text caption = tab.GetComponentInChildren<TMP_Text>(true);
            if (caption == null) { return; }
            SetFont(caption, true);
            caption.fontStyle |= FontStyles.UpperCase;
            FitCaption(caption);
            AugaLabelColors.Add(tab, caption, Brown3, Brown1, Brown1, Color.white);
        }

        // Caption-only tabs need a panel behind them. A row of tabs that floats over the world (the storage tabs
        // above the container panel) gets Auga's small dark boxes instead, the current tab's a little lighter.
        internal static void BoxTabs(GameObject root) {
            foreach (Button tab in root.GetComponentsInChildren<Button>(true)) {
                if (tab.GetComponent<AugaLabelColors>() == null || tab.targetGraphic is Image image == false) { continue; }
                Flat(image, Color.white);
                tab.transition = Selectable.Transition.ColorTint;
                tab.colors = new ColorBlock {
                    normalColor = WithAlpha(Brown7, 0.9f),
                    highlightedColor = WithAlpha(Brown5, 0.95f),
                    pressedColor = Brown7,
                    selectedColor = WithAlpha(Brown5, 0.95f),
                    disabledColor = WithAlpha(Brown4, 0.6f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f,
                };
            }
        }

        // Upper case runs wider than the prefab's captions were laid out for: a long one shrinks rather than wraps.
        private static void FitCaption(TMP_Text caption) {
            float size = caption.enableAutoSizing ? caption.fontSizeMax : caption.fontSize;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.enableAutoSizing = true;
            caption.fontSizeMax = size;
            caption.fontSizeMin = Mathf.Max(9f, size * 0.6f);
        }

        private static void StyleToggle(Toggle toggle) {
            if (toggle.graphic == null || toggle.graphic.transform.parent == null) { return; }
            // Auga sizes the box like its own checkbox's; a box that fills its toggle keeps doing so.
            RectTransform box = toggle.graphic.transform.parent as RectTransform;
            Vector2 boxSize = box.sizeDelta;
            bool stretched = box.anchorMin != box.anchorMax;
            Auga.API.Toggle_Restyle(toggle);
            if (stretched) { box.sizeDelta = boxSize; }
            toggle.colors = new ColorBlock {
                normalColor = Grey(0.85f),
                highlightedColor = Color.white,
                pressedColor = Grey(0.7f),
                selectedColor = Color.white,
                disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f,
            };
        }

        private static void StyleField(TMP_InputField field) {
            if (field.targetGraphic is Image image && image.sprite != null && image.sprite.name == "text_field") {
                Flat(image, Color.white);
                field.transition = Selectable.Transition.ColorTint;
                field.colors = new ColorBlock {
                    normalColor = WithAlpha(Brown7, 0.85f),
                    highlightedColor = Brown7,
                    pressedColor = Brown7,
                    selectedColor = Brown7,
                    disabledColor = WithAlpha(Brown7, 0.4f),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f,
                };
            }
            field.selectionColor = SelectionBlue;
            field.caretColor = Brown1;
            field.customCaretColor = true;
        }

        private static void StyleScrollbar(Scrollbar scrollbar) {
            bool vertical = scrollbar.direction == Scrollbar.Direction.BottomToTop || scrollbar.direction == Scrollbar.Direction.TopToBottom;
            Auga.API.Scrollbar_Restyle(scrollbar, vertical);
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Color Grey(float value) => new Color(value, value, value, 1f);

        private static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.white;
    }

    // Auga colours a button's caption by the button's state (its ColorButtonText); Clans' buttons keep Unity's
    // Button, so this does it beside them. The fields are public so the clones of list templates keep them.
    internal sealed class AugaLabelColors : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler {
        public TMP_Text Label;
        public Color Normal = Color.white;
        public Color Highlighted = Color.white;
        public Color Pressed = Color.white;
        public Color Disabled = Color.grey;

        private Selectable selectable;
        private bool over;
        private bool down;
        private int shown = -1;

        internal static void Add(Selectable selectable, TMP_Text label, Color normal, Color highlighted, Color pressed, Color disabled) {
            AugaLabelColors colors = selectable.GetComponent<AugaLabelColors>() ?? selectable.gameObject.AddComponent<AugaLabelColors>();
            colors.Label = label;
            colors.Normal = normal;
            colors.Highlighted = highlighted;
            colors.Pressed = pressed;
            colors.Disabled = disabled;
            colors.shown = -1;
            label.color = normal;
        }

        private void Awake() { selectable = GetComponent<Selectable>(); }

        private void OnDisable() {
            over = down = false;
            shown = -1;
        }

        private void LateUpdate() {
            if (Label == null) { return; }
            int state = selectable != null && selectable.IsInteractable() == false ? 3 : down ? 2 : over ? 1 : 0;
            if (state == shown) { return; }
            shown = state;
            Label.color = state == 3 ? Disabled : state == 2 ? Pressed : state == 1 ? Highlighted : Normal;
        }

        public void OnPointerEnter(PointerEventData eventData) { over = true; }

        public void OnPointerExit(PointerEventData eventData) {
            over = false;
            down = false;
        }

        public void OnPointerDown(PointerEventData eventData) { down = true; }

        public void OnPointerUp(PointerEventData eventData) { down = false; }
    }
}
