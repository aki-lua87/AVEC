using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Development-only authoring operations, invoked through UnityMCP when a layout or asset update
    // is requested. Not part of any distributed package (Release Builder packs only Assets/aki_lua87/AVEC).
    public static class PlaylistDevTools
    {
        public static void ApplyCompact(PlaylistSetup setup)
        {
            PlaylistUndo.RegisterFullObjectHierarchyUndo(setup.gameObject, "Compact playlist UI");
            var root = setup.transform;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(900, 560);
            root.localScale = Vector3.one * .00135f;
            var collider = root.GetComponent<BoxCollider>(); if (collider != null) collider.size = new Vector3(900,560,1);
            Position(root, "Accent", 24,12,36,4);
            Position(root, "Library title",24,18,640,42);
            Position(root, "Divider",24,64,852,1);
            Position(root, "Tab title",232,68,644,36);
            Position(root, "Tabs",24,90,196,344);
            Position(root, "Videos",232,90,644,344);
            Position(root, "Status",24,510,852,30);
            Hide(root,"Subtitle"); Hide(root,"Hint"); Hide(root,"Collections label");
            var title = root.Find("Library title")?.GetComponent<Text>(); if (title != null) { title.text = "PLAYLIST"; title.fontSize = 26; }
            if (setup.view.heading != null) setup.view.heading.fontSize = 22;
            if (setup.view.status != null) { setup.view.status.fontSize = 18; setup.view.status.resizeTextForBestFit = true; setup.view.status.resizeTextMinSize = 14; setup.view.status.resizeTextMaxSize = 18; }
            Row(setup.tabTemplate, 50, 22); Row(setup.videoTemplate, 58, 24);
            PlaylistAppearance.FitTabLabel(setup.tabTemplate);
            foreach (var layout in root.GetComponentsInChildren<VerticalLayoutGroup>(true)) { layout.spacing = 6;PlaylistConnections.Save(layout); }
            foreach(var scroll in root.GetComponentsInChildren<ScrollRect>(true)) { scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;scroll.verticalScrollbarSpacing=4;PlaylistConnections.Save(scroll); }
            PlaylistAppearance.EnsureControls(setup);
            Position(root,"Playback mode",824,18,52,42);
            PlaylistReleaseVersion.AlignWithBrand(setup.view);
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(aki_lua87.AVEC.Editor.PackageLayout.Core + "/Fonts/ZenMaruGothic-Regular.ttf");
                if (font != null) text.font = font;
                PlaylistConnections.Save(text);
            }
            PlaylistConnections.Save(root.GetComponent<RectTransform>());if(collider!=null)PlaylistConnections.Save(collider);
            PlaylistAppearance.ApplyTheme(setup); PlaylistAppearance.ReclaimStatusSpace(setup.view); PlaylistAppearance.UpdateHeaderPresentation(setup.view); PlaylistConnections.Save(setup.view); PlaylistConnections.Save(setup);
        }
        static void Row(GameObject go,float height,int size)
        {
            if (go == null) return;
            go.GetComponent<LayoutElement>().minHeight = go.GetComponent<LayoutElement>().preferredHeight = height;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(196,height);
            go.GetComponentInChildren<Text>(true).fontSize = size;
            var label=go.GetComponentInChildren<Text>(true);label.resizeTextForBestFit=true;label.resizeTextMinSize=16;label.resizeTextMaxSize=size;
            PlaylistConnections.Save(go.GetComponent<LayoutElement>());PlaylistConnections.Save(go.GetComponent<RectTransform>());PlaylistConnections.Save(label);
        }
        static void Hide(Transform root,string name) { var t=root.Find(name); if(t!=null){t.gameObject.SetActive(false);PlaylistConnections.Save(t.gameObject);} }
        static void Position(Transform root,string name,float x,float y,float w,float h) { var t=root.Find(name); if(t!=null) PlaylistAppearance.Place(t.GetComponent<RectTransform>(),x,y,w,h); }
        // Refresh only the five shared tab images, preserving GUIDs, importer settings,
        // scene/Prefab references, and every authored layout or appearance override.
        public static void RegenerateTabIcons()
        {
            foreach (var name in new[] { "tab-static", "tab-dynamic", "tab-history", "tab-queue", "tab-user" })
                PlaylistIcons.Create(name, true);
        }
        // Only migrate the detail controls requested here; preserve authored panel bounds and styling.
        public static void CompactDetailsLayout(PlaylistView view)
        {
            if (view.detailTitle == null || view.detailUrlInput == null || view.historyUrlPanel == null) return;
            var title = view.detailTitle.rectTransform;
            Undo.RecordObject(title, "Compact video detail title");
            title.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 48);
            PlaylistConnections.Save(title);
            var input = view.detailUrlInput.GetComponent<RectTransform>();
            Undo.RecordObject(input, "Compact video detail URL");
            input.anchoredPosition = new Vector2(input.anchoredPosition.x, title.anchoredPosition.y - 56);
            input.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 34);
            PlaylistConnections.Save(input);
            Undo.RecordObject(view.detailUrlInput, "Single line detail URL");
            view.detailUrlInput.lineType = InputField.LineType.SingleLine;
            PlaylistConnections.Save(view.detailUrlInput);
            foreach (string name in new[] { "Play video", "Queue video", "Close URL" })
            {
                var node = view.historyUrlPanel.transform.Find(name) as RectTransform;
                if (node == null) continue;
                Undo.RecordObject(node, "Compact video detail actions");
                node.anchoredPosition = new Vector2(node.anchoredPosition.x, input.anchoredPosition.y - (name == "Close URL" ? 100 : 50));
                PlaylistConnections.Save(node);
            }
            PlaylistQueueUI.PlaceDetailFooter(view);
        }
        // Narrow migration: retain the screen, its layout and every data/connection override.
        public static void RefreshShape(PlaylistTabletTouch tablet)
        {
            if (tablet == null) return;
            if (tablet.surface != null)
                foreach (var collider in tablet.surface.GetComponents<Collider>())
                {
                    Undo.RecordObject(collider.gameObject, "Nonblocking tablet screen");
                    collider.gameObject.layer = 13;
                    PlaylistConnections.Save(collider.gameObject);
                }
            foreach (string name in new[] { "Left grip", "Right grip", "Top grip", "Bottom grip" })
            {
                var grip = tablet.transform.Find(name);
                if (grip == null) continue;
                var renderer = grip.GetComponent<Renderer>();
                if (renderer != null) { Undo.RecordObject(renderer, "Rectangular tablet frame"); renderer.enabled = false; PlaylistConnections.Save(renderer); }
                var collider = grip.GetComponent<Collider>();
                if (collider != null) { Undo.RecordObject(collider, "Nonblocking tablet frame"); collider.enabled = false; PlaylistConnections.Save(collider); }
            }
        }
    }
}
