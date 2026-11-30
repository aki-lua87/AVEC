using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Shared image roles for color themes. Themes never replace sprites or layout.
    public static class PlaylistThemeGraphics
    {
        public const float ReadableContrast = 4.5f;

        public static float Contrast(Color foreground, Color background)
        {
            Color a = foreground.linear;
            Color b = background.linear;
            float lightA = .2126f * a.r + .7152f * a.g + .0722f * a.b;
            float lightB = .2126f * b.r + .7152f * b.g + .0722f * b.b;
            return (Mathf.Max(lightA, lightB) + .05f) / (Mathf.Min(lightA, lightB) + .05f);
        }

        public static Color ReadableText(Color preferred, Color alternate, Color background)
        {
            if (Contrast(preferred, background) >= ReadableContrast) return preferred;
            if (Contrast(alternate, background) >= ReadableContrast) return alternate;
            return Contrast(Color.black, background) >= Contrast(Color.white, background) ? Color.black : Color.white;
        }

        // Every theme color write goes through SetColor/SetButtonColors, so the marker is honored everywhere.
        public static bool IsIgnored(Component component) =>
            component != null && component.GetComponentInParent<PlaylistThemeIgnore>(true) != null;

        public static void SetColor(Graphic graphic, Color color)
        {
            if (graphic == null || graphic.color == color || IsIgnored(graphic)) return;
            PlaylistUndo.RecordObject(graphic, "Update playlist control color");
            graphic.color = color;
            PlaylistConnections.Save(graphic);
        }

        public static void SetButtonColors(Button button, ColorBlock colors)
        {
            if (button == null || button.colors == colors || IsIgnored(button)) return;
            PlaylistUndo.RecordObject(button, "Apply playlist button colors");
            button.colors = colors;
            PlaylistConnections.Save(button);
        }

        public static bool IsViewport(Image image) => image.name.IndexOf("viewport", System.StringComparison.OrdinalIgnoreCase) >= 0;
        public static bool IsForeground(PlaylistView view, Image image)
        {
            if (view != null && view.remoteToggleButton != null && image.gameObject != view.remoteToggleButton &&
                image.transform.IsChildOf(view.remoteToggleButton.transform)) return true;
            string name = image.name;
            if (name == "Handle" || name == "Volume fill" || name == "Track") return false;
            return name == "Icon" || name == "Tab kind icon" || name == "Playback progress" ||
                name == "Accent" || name == "Divider" || image.type == Image.Type.Filled ||
                (view != null && (image == view.playbackModeIcon || image == view.volumeIcon || image == view.transportIcon));
        }
    }
}
