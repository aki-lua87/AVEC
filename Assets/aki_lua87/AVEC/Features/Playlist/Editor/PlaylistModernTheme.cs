using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Color-only application: keep authored transparency, layout, graphics and wiring.
    public static class PlaylistModernTheme
    {
        static Color Remap(Color color, Color[] from, Color[] to)
        {
            if (color.a == 0) return color;
            int nearest = 0;
            float distance = float.MaxValue;
            for (int i = 0; i < from.Length; i++)
            {
                float dr = color.r - from[i].r, dg = color.g - from[i].g, db = color.b - from[i].b;
                float d = dr * dr + dg * dg + db * db;
                if (d < distance) { distance = d; nearest = i; }
            }
            var result = to[nearest]; result.a = color.a; return result;
        }
        public static void Apply(PlaylistSetup setup)
        {
            var v = setup.view; var theme = setup.theme;
            var bg = setup.transform.Find("Background").GetComponent<Image>();
            var surface = v.videoScroll == null ? bg.color : v.videoScroll.GetComponent<Image>().color;
            var from = new[] { bg.color, surface, v.iconColor, v.sidebarMutedColor, v.accentColor, v.sidebarSelectedColor, v.transportActiveColor };
            var selected = Color.Lerp(theme.background, theme.accent, .1f);
            var to = new[] { theme.background, theme.surface, theme.text, theme.mutedText, theme.accent, selected, selected };
            foreach (var graphic in setup.GetComponentsInChildren<Graphic>(true))
            {
                Undo.RecordObject(graphic, "Apply playlist color theme");
                // Hover overlays are multiplied by their existing Button transitions.
                if (graphic.name != "Row hover") graphic.color = Remap(graphic.color, from, to);
                if (graphic == bg) graphic.color = theme.background;
                if (v.detailPlayButton != null && graphic is Text && graphic.transform.IsChildOf(v.detailPlayButton)) graphic.color = theme.background;
                PlaylistConnections.Save(graphic);
            }
            foreach (var button in setup.GetComponentsInChildren<Button>(true))
            {
                Undo.RecordObject(button, "Apply playlist hover colors");
                var colors = button.colors;
                var highlight = theme.buttonHighlightTint; highlight.a = colors.highlightedColor.a;
                var pressed = theme.buttonPressedTint; pressed.a = colors.pressedColor.a;
                colors.highlightedColor = highlight; colors.pressedColor = pressed;
                button.colors = colors; PlaylistConnections.Save(button);
            }
            Undo.RecordObject(v, "Apply playlist runtime colors");
            v.normalColor = Remap(v.normalColor, from, to);
            v.selectedColor = Remap(v.selectedColor, from, to);
            v.iconColor = theme.text; v.accentColor = theme.accent;
            v.sidebarMutedColor = theme.mutedText;
            v.sidebarSelectedColor = Remap(v.sidebarSelectedColor, from, to);
            v.transportActiveColor = Remap(v.transportActiveColor, from, to);
            v.transportStandbyColor = Remap(v.transportStandbyColor, from, to);
            PlaylistConnections.Save(v);
        }
    }
}
