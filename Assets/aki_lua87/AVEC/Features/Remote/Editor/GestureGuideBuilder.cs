using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace aki_lua87.CommonGestureRemote.Editor
{
    public static class GestureGuideBuilder
    {
        public const string PrefabPath = aki_lua87.AVEC.Editor.PackageLayout.Prefabs + "/AVEC-GestureGuide.prefab";
        public static string BuildText(GestureData data, GestureRemote remote = null)
        {
            string error = RemoteBaker.ValidateData(data);
            var text = new StringBuilder();
            if (error != null) text.Append(error);
            else foreach (var binding in data.bindings) {
                if (remote != null && !remote._ActionAvailable((int)binding.action)) continue;
                string arrows = RemoteBaker.Normalize(binding.gesture).Replace("R", "→").Replace("L", "←").Replace("U", "↑").Replace("D", "↓");
                if (text.Length > 0) text.Append("\n");
                text.Append(arrows).Append("   ").Append(binding.label);
            }
            return text.ToString();
        }
        public static void Refresh(GestureGuideSetup setup)
        {
            if (setup == null || setup.contents == null || setup.data == null) return;
            EnsureScrollbar(setup);
            var remote = setup.remote;
            if (remote == null) { var candidates = UnityEngine.Object.FindObjectsOfType<RemoteSetup>(true); foreach (var candidate in candidates) if (candidate.data == setup.data && candidate.gameObject.scene == setup.gameObject.scene) { if (remote != null) { remote = null; break; } remote = candidate.remote; } }
            string value = BuildText(setup.data, remote);
            if (setup.contents.text != value) {
                Undo.RecordObject(setup.contents, "Update gesture guide"); setup.contents.text = value;
                RemoteConnections.Save(setup.contents);
            }
            // Expand only the guide's own text/scroll content to retain every configured binding.
            var content = setup.contents.rectTransform;
            float height = Mathf.Max(320, setup.contents.preferredHeight + 32);
            if (Mathf.Abs(content.rect.height - height) > .1f) {
                Undo.RecordObject(content, "Fit gesture guide contents");
                content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                RemoteConnections.Save(content);
            }
        }
        static void EnsureScrollbar(GestureGuideSetup setup)
        {
            var scroll = setup.contents.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.verticalScrollbar != null) return;
            var bar = new GameObject("Guide scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            Undo.RegisterCreatedObjectUndo(bar, "Gesture guide scrollbar");
            bar.transform.SetParent(scroll.transform, false);
            var rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1, 0); rect.anchorMax = Vector2.one; rect.pivot = Vector2.one;
            rect.offsetMin = new Vector2(-24, 0); rect.offsetMax = Vector2.zero;
            bar.GetComponent<Image>().color = new Color(.09f, .14f, .2f);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)); handle.transform.SetParent(bar.transform, false);
            var handleRect = handle.GetComponent<RectTransform>(); handleRect.anchorMin = Vector2.zero; handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = handleRect.offsetMax = Vector2.zero;
            handle.GetComponent<Image>().color = new Color(.3f, 1f, .65f);
            var scrollbar = bar.GetComponent<Scrollbar>(); scrollbar.handleRect = handleRect; scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop; scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            Undo.RecordObject(scroll, "Gesture guide scrollbar"); scroll.verticalScrollbar = scrollbar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            Undo.RecordObject(setup.contents.rectTransform, "Reserve guide scrollbar space"); setup.contents.rectTransform.offsetMax = new Vector2(-32, setup.contents.rectTransform.offsetMax.y);
            RemoteConnections.Save(scroll); RemoteConnections.Save(setup.contents.rectTransform);
        }
        public static void RefreshLoaded(GestureData data = null)
        {
            foreach (var setup in Object.FindObjectsOfType<GestureGuideSetup>(true))
                if (data == null || setup.data == data) Refresh(setup);
        }
    }
    [CustomEditor(typeof(GestureGuideSetup))]
    public class GestureGuideSetupEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("リモコンと同じGesture Dataを設定してください。登録した項目を表示し、ビルド時にも更新します。パネル位置はローカルです。", MessageType.Info);
            EditorGUI.BeginChangeCheck(); DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck() || GUILayout.Button("設定一覧を更新")) GestureGuideBuilder.Refresh((GestureGuideSetup)target);
        }
    }
}
