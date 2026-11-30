using UnityEngine;
using VRC.SDKBase;

namespace aki_lua87.CommonVideoPlaylist
{
    // Excludes this object and its children from playlist theme colors.
    // Use for user-added decorations whose colors should stay as authored.
    [DisallowMultipleComponent, AddComponentMenu("AVEC/Playlist/Theme Ignore")]
    public class PlaylistThemeIgnore : MonoBehaviour, IEditorOnly
    {
    }
}
