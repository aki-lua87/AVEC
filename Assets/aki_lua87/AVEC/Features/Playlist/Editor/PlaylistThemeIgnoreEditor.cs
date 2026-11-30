using UnityEditor;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    [CustomEditor(typeof(PlaylistThemeIgnore))]
    public class PlaylistThemeIgnoreEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("このオブジェクトと子オブジェクトの色・ボタン色は、プレイリストのテーマ適用で変更されません。", MessageType.Info);
        }
    }
}
