using UnityEngine;

namespace aki_lua87.CommonVideoPlaylist
{
    [CreateAssetMenu(menuName = "AVEC/Playlist/Color Theme")]
    public class PlaylistTheme : ScriptableObject
    {
        // New theme assets start with the DarkMono palette.
        public Color background = new Color32(0x18, 0x18, 0x18, 0xFF);
        public Color surface = new Color32(0x20, 0x20, 0x20, 0xFF);
        [InspectorName("ボタン色"), Tooltip("リスト行と操作ボタンの共通色。")]
        public Color button = new Color32(0x2B, 0x2B, 0x2B, 0xFF);
        public Color selected = new Color32(0x3B, 0x3B, 0x3B, 0xFF);
        public Color accent = new Color32(0xE6, 0xE6, 0xE6, 0xFF);
        public Color text = new Color32(0xF2, 0xF2, 0xF2, 0xFF);
        public Color mutedText = new Color32(0xA6, 0xA6, 0xA6, 0xFF);
        // Multipliers for UI Button transitions.
        public Color buttonHighlightTint = new Color(.92f, .92f, .92f);
        public Color buttonPressedTint = new Color(.75f, .75f, .75f);
    }

}
