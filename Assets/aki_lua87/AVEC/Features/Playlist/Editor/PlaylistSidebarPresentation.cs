using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Updates only the sidebar on existing UI. No menu, data bake or theme application.
    public static class PlaylistSidebarPresentation
    {
        public static bool IsSectionDecoration(Transform item) =>
            (item.name == "Library section" || item.name == "Playlist separator" || item.name == "Playlists section") &&
            item.GetComponent<LayoutElement>() != null && item.GetComponentInChildren<VRC.Udon.UdonBehaviour>(true) == null;

        static void Save(UnityEngine.Object value) { if (value != null) PlaylistConnections.Save(value); }
        static RectTransform Child(Transform parent, string name)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect != null) return rect;
            var go = new GameObject(name, typeof(RectTransform)); go.layer = parent.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(go, "Add sidebar presentation"); go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            Undo.RecordObject(rect, "Fit sidebar element"); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top); Save(rect);
        }
        static void Height(RectTransform rect, float value)
        {
            var layout = rect.GetComponent<LayoutElement>(); if (layout == null) layout = Undo.AddComponent<LayoutElement>(rect.gameObject);
            Undo.RecordObject(layout, "Set sidebar spacing"); layout.minHeight = layout.preferredHeight = value; layout.flexibleHeight = 0; Save(layout);
        }
        static void Before(Transform item, Transform anchor)
        {
            int index = anchor.GetSiblingIndex(); if (item.GetSiblingIndex() < index) index--;
            item.SetSiblingIndex(index);
        }
        static RectTransform Header(Transform parent, string name, string caption, Font font, Color color, float top = 3, float height = 23)
        {
            var rect = Child(parent, name); Height(rect, height);
            var labelRect = Child(rect, "Caption"); var label = labelRect.GetComponent<Text>();
            if (label == null) label = Undo.AddComponent<Text>(labelRect.gameObject);
            Undo.RecordObject(label, "Style sidebar section heading"); label.text = caption; label.font = font;
            label.fontSize = 10; label.fontStyle = FontStyle.Normal; label.resizeTextForBestFit = false;
            label.alignment = TextAnchor.MiddleLeft; label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false; label.color = color; Stretch(labelRect, 12, 8, 0, top); Save(label); return rect;
        }
        static float Segment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
            return (point - a - ab * t).magnitude;
        }
        static Sprite Icon(string kind)
        {
            if (kind == "queue") return PlaylistIcons.Get("tab-queue");
            string path = PlaylistFactory.Root + "/Icons/sidebar-" + kind + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (existing != null) return existing;
            float[][] lines;
            if (kind == "history") lines = new[] { new float[]{12,7,12,12}, new float[]{12,12,16,15} };
            else if (kind == "saved") lines = new[] { new float[]{6,4,18,4}, new float[]{18,4,18,21}, new float[]{18,21,12,17}, new float[]{12,17,6,21}, new float[]{6,21,6,4} };
            else if (kind == "dynamic") lines = new[] { new float[]{4,6,14,6}, new float[]{4,12,11,12}, new float[]{4,18,10,18}, new float[]{18,5,13,14}, new float[]{13,14,18,14}, new float[]{18,14,15,22}, new float[]{15,22,23,11}, new float[]{23,11,18,11}, new float[]{18,11,18,5} };
            else lines = new[] { new float[]{4,6,20,6}, new float[]{4,12,20,12}, new float[]{4,18,14,18} };
            var texture = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            var colors = new Color[96 * 96];
            for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++)
            {
                var point = new Vector2((x + .5f) / 4, 24 - (y + .5f) / 4); float d = float.PositiveInfinity;
                foreach (var line in lines) d = Mathf.Min(d, Segment(point, new Vector2(line[0], line[1]), new Vector2(line[2], line[3])));
                if (kind == "history") d = Mathf.Min(d, Mathf.Abs((point - new Vector2(12,12)).magnitude - 9));
                colors[y * 96 + x] = new Color(1, 1, 1, Mathf.Clamp01((.75f - d) * 4 + .5f));
            }
            texture.SetPixels(colors); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path); var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.npotScale = TextureImporterNPOTScale.None;
            importer.spritePixelsPerUnit = 100; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static void Shorten(Text label, string source)
        {
            label.text = source;
            float width = label.rectTransform.rect.width; if (width <= 0 || label.preferredWidth <= width) return;
            int low = 0, high = source.Length;
            while (low < high)
            {
                int mid = (low + high + 1) / 2; label.text = source.Substring(0, mid) + "…";
                if (label.preferredWidth <= width) low = mid; else high = mid - 1;
            }
            if (low > 0 && char.IsHighSurrogate(source[low - 1])) low--;
            label.text = source.Substring(0, low) + "…";
        }
        public static void ApplyIcons(PlaylistView view)
        {
            for (int i = 0; i < view.sidebarIcons.Length; i++)
            {
                var icon = view.sidebarIcons[i];
                if (icon == null) continue;
                int tab = i - 3;
                bool dynamic = tab >= 0 && tab < view.titleSourceUrls.Length && !VRC.SDKBase.VRCUrl.IsNullOrEmpty(view.titleSourceUrls[tab]);
                string kind = i == 0 ? "queue" : i == 1 ? "history" : i == 2 ? "saved" : dynamic ? "dynamic" : "list";
                Undo.RecordObject(icon, "Update playlist tab icon");
                icon.sprite = Icon(kind);
                Save(icon);
            }
            if (view.queueEmptyState != null)
            {
                var icon = view.queueEmptyState.transform.Find("Icon").GetComponent<Image>();
                Undo.RecordObject(icon, "Unify queue icons");
                icon.sprite = Icon("queue");
                Save(icon);
            }
        }
        public static void Apply(PlaylistView view)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit mode required");
            var tabs = view.transform.Find("Tabs") as RectTransform; if (tabs == null) return;
            var scroll = tabs.GetComponent<ScrollRect>(); if (scroll == null || scroll.content == null) return;
            var content = scroll.content; var layout = content.GetComponent<VerticalLayoutGroup>(); if (layout == null) return;
            var root = (RectTransform)view.transform; var background = view.transform.Find("Background").GetComponent<Image>().color;
            var muted = view.connectionLabel == null ? view.iconColor : view.connectionLabel.color;
            Undo.RegisterFullObjectHierarchyUndo(tabs.gameObject, "Match playlist sidebar design"); Undo.RecordObject(view, "Wire sidebar selection");
            if (view.listPickerPanel == null)
            {
                Undo.RecordObject(tabs, "Fit sidebar to header and footer"); tabs.anchorMin = tabs.anchorMax = new Vector2(0,1);
                tabs.pivot = new Vector2(0,1); tabs.anchoredPosition = new Vector2(0,-77); tabs.sizeDelta = new Vector2(224, root.rect.height-157); Save(tabs);
            }
            var panelImage = tabs.GetComponent<Image>(); if (panelImage != null) { Undo.RecordObject(panelImage, "Quiet sidebar background"); panelImage.color = background; Save(panelImage); }
            Undo.RecordObject(scroll, "Reserve slim sidebar scrollbar"); scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide; Save(scroll);
            if (scroll.viewport != null)
            {
                Stretch(scroll.viewport, 0, 0, 8, 0); var image = scroll.viewport.GetComponent<Image>();
                if (image != null) { Undo.RecordObject(image, "Transparent sidebar viewport"); image.color = Color.clear; Save(image); }
            }
            Undo.RecordObject(content, "Use sidebar width"); content.anchorMin = new Vector2(0,1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0,1); content.anchoredPosition = new Vector2(0,content.anchoredPosition.y); content.sizeDelta = new Vector2(0,content.sizeDelta.y); Save(content);
            int verticalPadding = view.listPickerPanel == null ? 14 : 8;
            Undo.RecordObject(layout, "Group sidebar lists"); layout.padding = new RectOffset(12,4,verticalPadding,verticalPadding); layout.spacing = 0;
            layout.childAlignment = TextAnchor.UpperLeft; Save(layout);
            RefreshEntries(view, true);
            if (scroll.verticalScrollbar != null)
            {
                var bar = scroll.verticalScrollbar; var r = (RectTransform)bar.transform;
                Undo.RecordObject(r, "Align slim sidebar scrollbar"); r.anchorMin = new Vector2(1,0); r.anchorMax = Vector2.one; r.pivot = new Vector2(1,.5f); r.anchoredPosition = new Vector2(-2,0); r.sizeDelta = new Vector2(6,-16); Save(r);
                var bg = bar.GetComponent<Image>(); if (bg != null) { Undo.RecordObject(bg,"Transparent scrollbar track"); bg.color = Color.clear; Save(bg); }
                var thumb = bar.targetGraphic; if (thumb != null) { Undo.RecordObject(thumb,"Quiet scrollbar handle"); thumb.color = new Color(muted.r,muted.g,muted.b,.15f); Save(thumb); }
            }
            Canvas.ForceUpdateCanvases();
        }

        public static void RefreshEntries(PlaylistView view, bool restyle = false)
        {
            var content = view.transform.Find("Tabs")?.GetComponent<ScrollRect>()?.content;
            if (content == null || (!restyle && view.sidebarRows.Length == 0)) return;
            var background = view.transform.Find("Background").GetComponent<Image>().color;
            var muted = view.connectionLabel == null ? view.iconColor : view.connectionLabel.color;
            var font = view.transform.Find("Library title").GetComponent<Text>().font;
            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(PlaylistFactory.Root + "/Icons/modern-rounded.png");
            var library = !restyle ? content.Find("Library section") : null;
            if (library == null) library = Header(content, "Library section", "", font, muted);
            library.SetSiblingIndex(0); library.gameObject.SetActive(false); Save(library); Save(library.gameObject);
            var divider = Child(content, "Playlist separator");
            if (restyle || divider.GetComponent<LayoutElement>() == null) Height(divider, 29);
            var line = Child(divider, "Line"); var lineImage = line.GetComponent<Image>();
            bool newLine = lineImage == null;
            if (newLine) lineImage = Undo.AddComponent<Image>(line.gameObject);
            if (restyle || newLine)
            {
                lineImage.color = Color.Lerp(background,muted,.12f); lineImage.raycastTarget = false;
                line.anchorMin = new Vector2(0,1); line.anchorMax = Vector2.one; line.pivot = new Vector2(.5f,1); line.anchoredPosition = new Vector2(0,-14); line.sizeDelta = new Vector2(0,1); Save(line); Save(lineImage);
            }
            var playlists = !restyle ? content.Find("Playlists section") : null;
            if (playlists == null) playlists = Header(content, "Playlists section", "PLAYLISTS", font, muted, 0, 20);
            var first = view.tabImages.FirstOrDefault(i => i != null);
            if (first != null) { Before(divider,first.transform); Before(playlists,first.transform); }
            divider.gameObject.SetActive(first != null); playlists.gameObject.SetActive(first != null); Save(divider); Save(playlists); Save(divider.gameObject); Save(playlists.gameObject);
            var rows = new Image[view.tabImages.Length + 3]; rows[0] = view.queueTabImage; rows[1] = view.historyTabImage; rows[2] = view.userTabImage;
            Array.Copy(view.tabImages,0,rows,3,view.tabImages.Length);
            view.sidebarRows = rows; view.sidebarLabels = new Text[rows.Length]; view.sidebarIcons = new Image[rows.Length]; view.sidebarMarkers = new GameObject[rows.Length]; view.sidebarMutedColor = muted;
            view.sidebarSelectedColor = Color.Lerp(background,new Color(view.accentColor.r,view.accentColor.g,view.accentColor.b,background.a),.1f);
            var sprites = new[]{Icon("queue"),Icon("history"),Icon("saved"),Icon("list")};
            int selected = view.queuePanel != null && view.queuePanel.activeSelf ? 0 : view.historyPanel != null && view.historyPanel.activeSelf ? 1 : view.userPanel != null && view.userPanel.activeSelf ? 2 : 3;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i]; if (row == null) continue;
                var label = row.GetComponentInChildren<Text>(true); view.sidebarLabels[i] = label;
                var icon = row.transform.Find("Tab kind icon")?.GetComponent<Image>(); view.sidebarIcons[i] = icon;
                var existingMarker = row.transform.Find("Selection marker");
                if (!restyle && existingMarker != null)
                {
                    view.sidebarMarkers[i] = existingMarker.gameObject;
                    continue;
                }
                bool active = i == selected; var color = active ? view.accentColor : muted;
                Undo.RecordObject(row, "Style sidebar selection"); row.color = active ? view.sidebarSelectedColor : Color.clear; Save(row);
                Height(row.rectTransform,36);
                if (label != null)
                {
                    Undo.RecordObject(label, "Match sidebar typography"); label.fontSize = 13; label.resizeTextForBestFit = false;
                    label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Truncate;
                    label.alignment = TextAnchor.MiddleLeft; label.fontStyle = active ? FontStyle.Bold : FontStyle.Normal; label.color = color;
                    var labelArea = label.transform.parent as RectTransform;
                    if (labelArea == row.transform) Stretch(label.rectTransform,40,0,12,0);
                    else { Stretch(labelArea,40,0,12,0); Stretch(label.rectTransform,0,0,0,0); }
                    Save(label);
                }
                if (icon != null)
                {
                    Undo.RecordObject(icon, "Use minimal sidebar icons"); icon.sprite = sprites[Mathf.Min(i,3)]; icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.color = color; icon.raycastTarget = false;
                    var r = icon.rectTransform; Undo.RecordObject(r, "Align sidebar icon"); r.anchorMin = r.anchorMax = new Vector2(0,.5f); r.pivot = new Vector2(0,.5f); r.anchoredPosition = new Vector2(12,0); r.sizeDelta = new Vector2(16,16); Save(r); Save(icon);
                }
                var marker = Child(row.transform, "Selection marker"); var markerImage = marker.GetComponent<Image>(); if (markerImage == null) markerImage = Undo.AddComponent<Image>(marker.gameObject);
                markerImage.sprite = rounded; markerImage.type = Image.Type.Sliced; markerImage.color = view.accentColor; markerImage.raycastTarget = false;
                marker.anchorMin = marker.anchorMax = new Vector2(0,.5f); marker.pivot = new Vector2(0,.5f); marker.anchoredPosition = Vector2.zero; marker.sizeDelta = new Vector2(3,20); marker.gameObject.SetActive(active);
                view.sidebarMarkers[i] = marker.gameObject; Save(marker); Save(markerImage); Save(marker.gameObject);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            for (int i = 0; i < view.sidebarLabels.Length; i++)
            {
                var label = view.sidebarLabels[i]; if (label == null) continue;
                string source = i >= 3 && i-3 < view.tabNames.Length ? view.tabNames[i-3] : label.text;
                var marquee = label.GetComponentInParent<PlaylistTitleMarquee>();
                if (marquee != null) { UdonSharpEditorUtility.CopyUdonToProxy(marquee); marquee.fullTitle = source; marquee.singleLine = true; Save(marquee); }
                Shorten(label,source); Save(label);
            }
            ApplyIcons(view);
            Save(view);
        }
    }
}
