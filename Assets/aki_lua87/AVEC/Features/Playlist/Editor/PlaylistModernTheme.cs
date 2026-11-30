using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    public static class PlaylistModernTheme
    {
        public static void Apply(PlaylistSetup setup)
        {
            var view = setup.view;
            var theme = setup.theme;
            ApplyViewColors(view, theme);

            foreach (var row in view.historyRows)
                if (row != null) RepairHistoryHover(row.GetComponent<Button>(), theme);

            var play = PlaylistAppearance.FindDetailPlay(view);
            var rowColors = RowColors(view, theme);
            foreach (var graphic in view.GetComponentsInChildren<Graphic>(true))
            {
                if ((view.controlTip != null && graphic.transform.IsChildOf(view.controlTip)) ||
                    (play != null && graphic.transform.IsChildOf(play))) continue;
                if (rowColors.TryGetValue(graphic, out var rowColor))
                    PlaylistThemeGraphics.SetColor(graphic, rowColor);
                else if (graphic is Text text)
                    PlaylistThemeGraphics.SetColor(text, TextColor(view, theme, text));
                else if (graphic is Image image)
                    ApplyImage(view, theme, image);
            }

            foreach (var button in view.GetComponentsInChildren<Button>(true))
            {
                if (play != null && button.transform.IsChildOf(play)) continue;
                ApplyButton(theme, button);
            }

            PlaylistAppearance.ApplyDetailPlayTheme(setup);
            PlaylistControlTips.ApplyColors(setup);
        }

        internal static void ApplyRemoteToggle(PlaylistSetup setup, GameObject toggle)
        {
            foreach (var image in toggle.GetComponentsInChildren<Image>(true))
                ApplyImage(setup.view, setup.theme, image);
            var button = toggle.GetComponent<Button>();
            if (button != null) ApplyButton(setup.theme, button);
        }

        internal static bool RepairHistoryHover(Button button, PlaylistTheme theme)
        {
            if (button == null || button.transition != Selectable.Transition.ColorTint ||
                PlaylistThemeGraphics.IsIgnored(button)) return false;
            var hover = button.transform.Find("Row hover")?.GetComponent<Image>();
            if (hover == null || PlaylistThemeGraphics.IsIgnored(hover) ||
                (button.targetGraphic != null && button.targetGraphic.gameObject != button.gameObject)) return false;

            // A history row whose button targets the root leaves this white overlay untinted.
            PlaylistUndo.RecordObject(button, "Restore history row hover");
            button.targetGraphic = hover;
            ApplyButton(theme, button);
            PlaylistConnections.Save(button);
            return true;
        }

        static void ApplyButton(PlaylistTheme theme, Button button)
        {
            var colors = button.colors;
            bool overlay = UsesHoverOverlay(button.targetGraphic);
            colors.normalColor = colors.selectedColor = overlay ? Color.clear : Color.white;
            colors.highlightedColor = Overlay(theme.buttonHighlightTint, overlay ? .06f : 1f);
            colors.pressedColor = Overlay(theme.buttonPressedTint, overlay ? .1f : 1f);
            PlaylistThemeGraphics.SetButtonColors(button, colors);
        }

        static Color WithOpacity(Color color, float opacity)
        {
            color.a = opacity;
            return color;
        }

        static Color Overlay(Color color, float opacity) => WithOpacity(color, color.a * opacity);

        static Dictionary<Graphic, Color> RowColors(PlaylistView view, PlaylistTheme theme)
        {
            var colors = new Dictionary<Graphic, Color>();
            foreach (var row in PlaylistRowPool.Rows(view)) colors[row] = Color.clear;
            // The sidebar marker tracks selection independently of the palette.
            for (int i = 0; i < view.sidebarRows.Length; i++)
            {
                var marker = i < view.sidebarMarkers.Length ? view.sidebarMarkers[i] : null;
                bool selected = marker != null && marker.activeSelf;
                var labelColor = selected ? theme.accent : theme.mutedText;
                if (view.sidebarRows[i] != null) colors[view.sidebarRows[i]] = selected ? theme.selected : Color.clear;
                if (i < view.sidebarLabels.Length && view.sidebarLabels[i] != null) colors[view.sidebarLabels[i]] = labelColor;
                if (i < view.sidebarIcons.Length && view.sidebarIcons[i] != null) colors[view.sidebarIcons[i]] = labelColor;
            }
            return colors;
        }

        static bool UsesHoverOverlay(Graphic graphic)
        {
            if (graphic == null) return false;
            if (graphic.name == "Row hover") return true;
            return graphic.name == "Remove queued item" && graphic.transform.parent != null &&
                graphic.transform.parent.name.StartsWith("Queue row ", System.StringComparison.Ordinal);
        }

        static void ApplyViewColors(PlaylistView view, PlaylistTheme theme)
        {
            var selected = Overlay(theme.selected, .14f);
            var active = Color.Lerp(theme.background, WithOpacity(theme.accent, theme.background.a), .1f);
            var standby = Overlay(theme.text, .06f);
            if (view.normalColor == Color.clear && view.selectedColor == selected &&
                view.iconColor == theme.text && view.accentColor == theme.accent &&
                view.sidebarMutedColor == theme.mutedText && view.sidebarSelectedColor == theme.selected &&
                view.transportActiveColor == active && view.transportStandbyColor == standby) return;

            PlaylistUndo.RecordObject(view, "Apply playlist runtime colors");
            view.normalColor = Color.clear;
            view.selectedColor = selected;
            view.iconColor = theme.text;
            view.accentColor = theme.accent;
            view.sidebarMutedColor = theme.mutedText;
            view.sidebarSelectedColor = theme.selected;
            view.transportActiveColor = active;
            view.transportStandbyColor = standby;
            PlaylistConnections.Save(view);
        }

        static Color TextColor(PlaylistView view, PlaylistTheme theme, Text text)
        {
            if (text == view.status || text == view.volumeLabel || text == view.connectionLabel ||
                text == view.descriptionLabel || text == view.videoListDescription || text == view.detailSourceLabel || text == view.playbackModeLabel ||
                text == view.nowPlayingTitle || text == view.nowPlayingStatus ||
                (view.detailBackButton != null && text.transform.IsChildOf(view.detailBackButton)) ||
                (view.queueEmptyState != null && text.transform.IsChildOf(view.queueEmptyState.transform)))
                return theme.mutedText;
            if (text.transform.parent != null && text.transform.parent.name == "Add video") return theme.accent;
            return theme.text;
        }

        static void ApplyImage(PlaylistView view, PlaylistTheme theme, Image image)
        {
            Color color;
            if (view.volumeSlider != null && image.gameObject == view.volumeSlider.gameObject) color = Color.clear;
            else if (image == view.nowPlayingProgress) color = theme.accent;
            else if (image.gameObject == view.nowPlayingProgressTrack) color = Overlay(theme.text, .04f);
            else if (image == view.transportBackground) color = view.transportStandbyColor;
            else if (image == view.transportIcon) color = theme.mutedText;
            else if (view.listPickerPanel == null && view.videoListBackdrop != null && image.transform == view.videoListBackdrop)
                color = theme.surface;
            else if (view.videoListHeader != null && image.transform.parent == view.videoListHeader && image.name == "Tab background")
                color = theme.surface;
            else if (view.videoListHeader != null && image.transform.parent == view.videoListHeader && image.name == "Tab separator")
                color = Color.Lerp(theme.surface, WithOpacity(theme.text, theme.surface.a), .12f);
            else if (view.listPickerPanel == null && view.videoListBackdrop != null && view.videoScroll != null &&
                     image.gameObject == view.videoScroll.gameObject)
                color = Color.clear;
            else if (image.gameObject == view.historyUrlPanel ||
                     (view.videoScroll != null && image.gameObject == view.videoScroll.gameObject))
                color = theme.surface;
            else if (PlaylistThemeGraphics.IsViewport(image)) return;
            else if (view.queueEmptyState != null && image.transform.IsChildOf(view.queueEmptyState.transform))
                color = theme.mutedText;
            else
            {
                switch (image.name)
                {
                    case "Background":
                    case "Tabs":
                    case "URL input":
                        color = theme.background; break;
                    case "Divider":
                    case "Track":
                    case "Queue panel":
                    case "History panel":
                    case "User list panel":
                    case "Add video form":
                    case "Add user video form":
                        color = theme.surface; break;
                    case "Line" when image.transform.parent != null && image.transform.parent.name == "Playlist separator":
                        color = Color.Lerp(theme.background, theme.mutedText, .12f); break;
                    case "Accent":
                    case "Selection marker":
                    case "Playback progress":
                    case "Volume fill":
                        color = theme.accent; break;
                    case "Playback mode":
                    case "Play":
                    case "Skip queued playback":
                    case "Queue video":
                        color = Overlay(theme.text, .06f); break;
                    case "Remote toggle":
                        color = Overlay(theme.text, .05f); break;
                    case "Close URL":
                    case "Remove user video":
                        color = Overlay(theme.text, .04f); break;
                    case "Add video":
                        color = Overlay(theme.accent, .12f); break;
                    case "List picker":
                        color = theme.selected; break;
                    case "Row hover":
                    case "Remove queued item" when UsesHoverOverlay(image):
                        color = Color.white; break;
                    case "Handle":
                        if (view.volumeSlider != null && view.volumeSlider.targetGraphic == image) color = theme.text;
                        else color = Overlay(theme.text, image.transform.parent?.name == "Scrollbar" &&
                            image.transform.parent.parent?.name == "Tabs" ? .15f : .2f);
                        break;
                    default:
                        if (IsListRow(image.name)) color = Color.clear;
                        else if (PlaylistThemeGraphics.IsForeground(view, image)) color = theme.text;
                        else if (image.name.StartsWith("Loading spoke ") && int.TryParse(image.name.Substring(14), out int index))
                            color = Overlay(theme.accent, Mathf.Clamp01(1f - index * .1f));
                        else if (image.GetComponent<Selectable>() != null) color = theme.button;
                        else return;
                        break;
                }
            }
            PlaylistThemeGraphics.SetColor(image, color);
        }

        static bool IsListRow(string name) =>
            name.StartsWith("Queue row ", System.StringComparison.Ordinal) ||
            name.StartsWith("History row ", System.StringComparison.Ordinal) ||
            name.StartsWith("User row ", System.StringComparison.Ordinal);
    }
}
