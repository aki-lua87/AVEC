using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Explicit migration, invoked through UnityMCP. No menu, rebuild or theme application.
    public static class PlaylistModernPresentation
    {
        static Sprite rounded, circle;
        static Color text, muted, accent, background, surface;
        static Font font;
        static void Save(UnityEngine.Object o) { if (o != null) PlaylistConnections.Save(o); }
        static void Place(RectTransform r, float x, float y, float w, float h)
        {
            if (r == null) return;
            Undo.RecordObject(r, "Update playlist design");
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); Save(r);
        }
        static RectTransform Rect(Transform parent, string name)
        {
            var found = parent.Find(name) as RectTransform;
            if (found != null) return found;
            var go = new GameObject(name, typeof(RectTransform)); go.layer = parent.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(go, "Add playlist design element"); go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        static Image Image(Transform parent, string name, Color color)
        {
            var r = Rect(parent, name); var image = r.GetComponent<Image>() ?? Undo.AddComponent<Image>(r.gameObject);
            Undo.RecordObject(image, "Style playlist image"); image.color = color; image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; image.raycastTarget = false; Save(image); return image;
        }
        static Text Label(Transform parent, string name, string value, int size, Color color)
        {
            var r = Rect(parent, name); var t = r.GetComponent<Text>() ?? Undo.AddComponent<Text>(r.gameObject);
            Undo.RecordObject(t, "Style playlist text"); t.text = value; t.font = t.font != null ? t.font : font;
            t.fontSize = size; t.resizeTextForBestFit = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate; t.alignment = TextAnchor.MiddleLeft;
            t.supportRichText = false; t.raycastTarget = false; t.color = color; Save(t); return t;
        }
        static void Skin(Image image, Color color, Sprite sprite = null)
        {
            if (image == null) return;
            Undo.RecordObject(image, "Style playlist panel"); image.sprite = sprite ?? rounded;
            image.type = sprite == circle ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            image.color = color; Save(image);
        }
        static void SingleLine(Text label, int size)
        {
            if (label == null) return;
            Undo.RecordObject(label, "Single line playlist title"); label.fontSize = size;
            label.resizeTextForBestFit = false; label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate; Save(label);
        }
        static void Caption(Transform button, string value, int size, Color color)
        {
            if (button == null) return;
            var label = button.GetComponentInChildren<Text>(true); if (label == null) return;
            Undo.RecordObject(label, "Update playlist action caption"); label.text = value; label.color = color;
            label.alignment = TextAnchor.MiddleCenter; SingleLine(label, size); Save(label);
        }
        static void Row(Image image, Text label, float height, bool tab, bool removable)
        {
            if (image == null) return;
            Skin(image, Color.clear);
            var r = image.rectTransform; var e = r.GetComponent<LayoutElement>();
            if (e != null) { Undo.RecordObject(e, "Set playlist row height"); e.minHeight = e.preferredHeight = height; Save(e); }
            Undo.RecordObject(r, "Set playlist row height"); r.sizeDelta = new Vector2(r.sizeDelta.x, height); Save(r);
            SingleLine(label, tab ? 13 : 14);
            if (label != null)
            {
                var viewport = label.transform.parent as RectTransform;
                if (viewport != null && viewport != image.transform && viewport.name.IndexOf("viewport", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Undo.RecordObject(viewport, "Fit single line title viewport");
                    viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
                    viewport.offsetMin = new Vector2(tab ? 34 : 14, 4); viewport.offsetMax = new Vector2(removable ? -48 : -12, -4); Save(viewport);
                }
                else if (label.transform.parent == image.transform)
                {
                    var lr = label.rectTransform; Undo.RecordObject(lr, "Reserve playlist icon space");
                    lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(tab ? 34 : 14, 4); lr.offsetMax = new Vector2(removable ? -48 : -12, -4); Save(lr);
                }
            }
            foreach (var icon in image.GetComponentsInChildren<Image>(true))
                if (icon.name == "Tab kind icon") Place(icon.rectTransform, 10, 10, 16, 16);
            var button = image.GetComponent<Button>();
            if (button != null)
            {
                var hover = Image(image.transform, "Row hover", Color.white); hover.transform.SetAsFirstSibling();
                var h = hover.rectTransform; h.anchorMin = Vector2.zero; h.anchorMax = Vector2.one; h.offsetMin = h.offsetMax = Vector2.zero; Save(h);
                Undo.RecordObject(button, "Configure transparent row hover"); button.targetGraphic = hover;
                var colors = button.colors; colors.normalColor = Color.clear; colors.selectedColor = Color.clear;
                colors.highlightedColor = new Color(1, 1, 1, .06f); colors.pressedColor = new Color(1, 1, 1, .1f);
                colors.fadeDuration = .1f; button.colors = colors; Save(button);
            }
        }
        static Sprite Sprite(string name, float radius, float border)
        {
            string path = PlaylistFactory.Root + "/Icons/" + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (existing != null) return existing;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + .5f - 32) - (32 - radius), 0);
                float dy = Mathf.Max(Mathf.Abs(y + .5f - 32) - (32 - radius), 0);
                pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f));
            }
            texture.SetPixels(pixels); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite;
            importer.spriteBorder = new Vector4(border, border, border, border); importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        public static string Apply(PlaylistView view)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit mode required");
            UdonSharpEditorUtility.CopyUdonToProxy(view);
            var root = (RectTransform)view.transform; float w = root.rect.width, h = root.rect.height;
            bool compact = view.listPickerPanel != null; float left = compact ? 20 : 236;
            float top = compact ? 160 : 114; float panelWidth = w - left - 24;
            float bottom = h - 82; float viewTop = top - (compact ? 28 : 38);
            Undo.RegisterFullObjectHierarchyUndo(view.gameObject, "Apply playlist mock design");
            rounded = Sprite("modern-rounded", 12, 16); circle = Sprite("modern-circle", 32, 0);
            var bg = root.Find("Background")?.GetComponent<Image>();
            background = bg == null ? new Color(.05f, .06f, .07f) : bg.color;
            surface = VideoListSurface(view, background);
            text = view.iconColor; accent = view.accentColor;
            muted = view.connectionLabel == null ? text * new Color(1, 1, 1, .65f) : view.connectionLabel.color;
            font = root.Find("Library title").GetComponent<Text>().font;
            Skin(bg, background);
            Place(root.Find("Accent") as RectTransform, 24, 20, 28, 4);
            var title = root.Find("Library title").GetComponent<Text>(); SingleLine(title, compact ? 20 : 22);
            Undo.RecordObject(title, "Playlist brand"); title.text = "AVEC-PLAYLIST"; title.fontStyle = FontStyle.Bold; Save(title);
            Place(title.rectTransform, 24, compact ? 22 : 30, compact ? 290 : 200, 32);
            if (view.connectionLabel != null)
            {
                SingleLine(view.connectionLabel, 11);
                Place(view.connectionLabel.rectTransform, compact ? 24 : 238, compact ? 53 : 43, compact ? 290 : w - 386, 20);
                view.connectionLabel.gameObject.SetActive(false); Save(view.connectionLabel.gameObject);
            }
            Place(root.Find("Divider") as RectTransform, 0, compact ? 82 : 76, w, 1);
            var mode = root.Find("Playback mode") as RectTransform;
            Place(mode, w - (compact ? 64 : 136), 31, compact ? 44 : 112, compact ? 40 : 30); Skin(mode.GetComponent<Image>(), new Color(text.r, text.g, text.b, .06f));
            if (view.playbackModeIcon != null) Place(view.playbackModeIcon.rectTransform, compact ? 12 : 10, 7, 18, 18);
            if (!compact)
            {
                if (view.playbackModeLabel == null) view.playbackModeLabel = Label(mode, "Mode label", "通常再生", 11, muted);
                Place(view.playbackModeLabel.rectTransform, 34, 0, 72, 30);
            }
            var version = mode.Find("Release version")?.GetComponent<Text>();
            if (version != null) SingleLine(version, 9);
            var footer = Image(root, "Transport background", background); Place(footer.rectTransform, 0, h - 80, w, 80); footer.transform.SetSiblingIndex(bg == null ? 0 : bg.transform.GetSiblingIndex() + 1);
            var play = root.Find("Play") as RectTransform; Place(play, 24, h - 60, 40, 40); Skin(play.GetComponent<Image>(), text, circle);
            if (view.transportIcon != null) Place(view.transportIcon.rectTransform, 12, 12, 16, 16);
            view.transportBackground = play.GetComponent<Image>();
            view.transportActiveColor = Color.Lerp(background, new Color(accent.r, accent.g, accent.b, background.a), .1f);
            view.transportStandbyColor = new Color(text.r, text.g, text.b, .06f); view.transportBackground.color = view.transportStandbyColor;
            if (view.transportIcon != null) { view.transportIcon.color = muted; Save(view.transportIcon); }
            view.nowPlayingStatus = Label(root, "Now playing status", "", 9, muted);
            var nowTitleParent = view.nowPlayingTitle != null && view.nowPlayingTitle.transform.parent.name == "Now playing title viewport"
                ? view.nowPlayingTitle.transform.parent : root;
            view.nowPlayingTitle = Label(nowTitleParent, "Now playing title", "再生中の動画はありません", 12, muted);
            float nowWidth = compact ? w - 120 : w - 485;
            Place(view.nowPlayingStatus.rectTransform, compact ? 80 : 78, h - (compact ? 72 : 62), nowWidth, 14);
            var nowTitleBounds = view.nowPlayingTitle.transform.parent.name == "Now playing title viewport"
                ? (RectTransform)view.nowPlayingTitle.transform.parent : view.nowPlayingTitle.rectTransform;
            Place(nowTitleBounds, compact ? 80 : 78, h - (compact ? 57 : 47), nowWidth, 20);
            var caption = root.Find("Volume caption").GetComponent<Text>(); Undo.RecordObject(caption, "Icon-only volume control"); caption.text = ""; Save(caption);
            Place(caption.rectTransform, compact ? 80 : w - 330, h - (compact ? 26 : 53), 24, 24);
            if (view.volumeIcon != null) { Place(view.volumeIcon.rectTransform, 0, 2, 20, 20); Save(view.volumeIcon); }
            var rail = root.Find("Volume rail") as RectTransform; Place(rail, compact ? 110 : w - 296, h - (compact ? 28 : 55), compact ? w - 220 : 190, 28);
            Skin(rail.GetComponent<Image>(), Color.clear);
            var handle = rail.Find("Handle area/Handle") as RectTransform;
            if (handle != null) { handle.sizeDelta = new Vector2(12, 12 - ((RectTransform)handle.parent).rect.height); Skin(handle.GetComponent<Image>(), text, circle); Save(handle); }
            if (view.volumeLabel != null) { SingleLine(view.volumeLabel, 11); Place(view.volumeLabel.rectTransform, w - 92, h - (compact ? 25 : 52), 36, 22); }
            if (view.remoteToggleButton != null)
            {
                var remote = (RectTransform)view.remoteToggleButton.transform; Place(remote, w - 54, h - 57, 34, 34); Skin(remote.GetComponent<Image>(), new Color(text.r, text.g, text.b, .05f));
            }
            if (compact)
            {
                Place(root.Find("List picker") as RectTransform, 20, 88, w - 40, 40);
                SingleLine(view.listPickerLabel, 14);
            }
            else Place(root.Find("Tabs") as RectTransform, 12, 90, 212, bottom - 90);
            foreach (var layout in root.GetComponentsInChildren<VerticalLayoutGroup>(true)) { Undo.RecordObject(layout, "Playlist row spacing"); layout.spacing = 4; Save(layout); }
            if (view.videoScroll != null) Place((RectTransform)view.videoScroll.transform, left, top, panelWidth, bottom - top);
            if (view.queuePanel != null) Place((RectTransform)view.queuePanel.transform, left, viewTop, panelWidth, bottom - viewTop);
            if (view.historyPanel != null) Place((RectTransform)view.historyPanel.transform, left, top, panelWidth, bottom - top);
            if (view.userPanel != null) Place((RectTransform)view.userPanel.transform, left, top, panelWidth, bottom - top);
            if (view.descriptionLabel != null)
            {
                var clip = view.descriptionLabel.transform.parent as RectTransform;
                Place(clip, left, viewTop, panelWidth, compact ? 28 : 38); SingleLine(view.descriptionLabel, 12);
            }
            foreach (var bar in root.GetComponentsInChildren<Scrollbar>(true))
            {
                var r = (RectTransform)bar.transform; Undo.RecordObject(r, "Slim playlist scrollbar"); r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 6); Save(r);
                Skin(bar.GetComponent<Image>(), Color.clear);
                if (bar.targetGraphic is Image image) Skin(image, new Color(text.r, text.g, text.b, .2f));
            }
            foreach (var scroll in root.GetComponentsInChildren<ScrollRect>(true))
            {
                if (scroll.content == null) continue;
                Undo.RecordObject(scroll.content, "Reserve slim scrollbar");
                scroll.content.offsetMin = new Vector2(0, scroll.content.offsetMin.y); scroll.content.offsetMax = new Vector2(-8, scroll.content.offsetMax.y); Save(scroll.content);
            }
            for (int i = 0; i < view.tabImages.Length; i++) Row(view.tabImages[i], view.tabImages[i]?.GetComponentInChildren<Text>(true), 36, true, false);
            Row(view.queueTabImage, view.queueButtonLabel, 36, true, false); Row(view.historyTabImage, view.historyButtonLabel, 36, true, false); Row(view.userTabImage, view.userTabImage?.GetComponentInChildren<Text>(true), 36, true, false);
            for (int i = 0; i < view.videoImages.Length; i++) Row(view.videoImages[i], i < view.videoLabels.Length ? view.videoLabels[i] : null, 42, false, false);
            for (int i = 0; i < view.videoPoolRows.Length; i++) Row(view.videoPoolRows[i], i < view.videoPoolLabels.Length ? view.videoPoolLabels[i] : null, 42, false, false);
            for (int i = 0; i < view.queueRows.Length; i++) if (view.queueRows[i] != null) Row(view.queueRows[i].GetComponent<Image>(), i < view.queueLabels.Length ? view.queueLabels[i] : null, 42, false, true);
            for (int i = 0; i < view.historyRows.Length; i++) if (view.historyRows[i] != null) Row(view.historyRows[i].GetComponent<Image>(), i < view.historyLabels.Length ? view.historyLabels[i] : null, 42, false, false);
            for (int i = 0; i < view.userRows.Length; i++) if (view.userRows[i] != null) Row(view.userRows[i].GetComponent<Image>(), i < view.userLabels.Length ? view.userLabels[i] : null, 42, false, false);
            foreach (var marquee in root.GetComponentsInChildren<PlaylistTitleMarquee>(true)) { UdonSharpEditorUtility.CopyUdonToProxy(marquee); marquee.singleLine = true; Save(marquee); }
            view.normalColor = Color.clear; view.selectedColor = new Color(accent.r, accent.g, accent.b, .14f);
            Queue(view); Details(view, panelWidth, bottom - viewTop, left, viewTop);
            view.modernPresentation = true;
            PlaylistSidebarPresentation.Apply(view);
            ApplyControlRefinements(view);
            EnsureNowPlayingMarquee(view);
            EnsureNowPlayingProgress(view);
            if (compact) PlaylistCompactLayout.RefineHeaderAndFooter(view);
            else RefineWideHeader(view);
            view.nowPlayingStatus.gameObject.SetActive(false); Save(view.nowPlayingStatus.gameObject); view.nowPlayingTitle.gameObject.SetActive(true);
            foreach (var c in root.GetComponentsInChildren<Component>(true)) if (c != null && !(c is UdonSharp.UdonSharpBehaviour)) Save(c);
            Save(view); Canvas.ForceUpdateCanvases();
            return UnityEditor.AnimationUtility.CalculateTransformPath(root, null);
        }

        public static void RefineWideHeader(PlaylistView view)
        {
            if (view == null || !view.modernPresentation || view.listPickerPanel != null || view.videoScroll == null) return;
            var root = (RectTransform)view.transform;
            var title = root.Find("Library title") as RectTransform;
            var divider = root.Find("Divider") as RectTransform;
            var tabs = root.Find("Tabs") as RectTransform;
            var videos = (RectTransform)view.videoScroll.transform;
            var videoImage = view.videoScroll.GetComponent<Image>();
            if (title == null || divider == null || tabs == null || videoImage == null) return;

            SetTop(root, root.Find("Accent") as RectTransform, 14f, false);
            SetTop(root, title, 24f, false);
            SetTop(root, divider, 24f + title.rect.height + 7f, false);
            SetWidth(divider, tabs.rect.width);
            float dividerTop = Top(root, divider);
            float bodyTop = dividerTop + divider.rect.height;
            SetTop(root, tabs, bodyTop, true);
            MoveFromOldTop(root, view.historyUrlPanel, 76f, bodyTop);
            if (view.descriptionLabel != null && view.descriptionLabel.transform.parent is RectTransform description &&
                description.name == "Playlist description clip" && Mathf.Abs(Top(root, description) - 76f) < .1f)
                SetTop(root, description, bodyTop, false);

            var existing = root.Find("Video list backdrop") as RectTransform;
            var backdrop = existing != null ? existing : Rect(root, "Video list backdrop");
            if (existing == null)
            {
                backdrop.gameObject.layer = videos.gameObject.layer;
                backdrop.anchorMin = videos.anchorMin; backdrop.anchorMax = videos.anchorMax;
                backdrop.pivot = videos.pivot;
                backdrop.offsetMin = videos.offsetMin; backdrop.offsetMax = videos.offsetMax;
                backdrop.SetSiblingIndex(videos.GetSiblingIndex());
                var panel = Undo.AddComponent<Image>(backdrop.gameObject);
                panel.sprite = videoImage.sprite;
                panel.type = videoImage.type;
                panel.color = videoImage.color;
                panel.raycastTarget = false;
                backdrop.gameObject.SetActive(false);
                Save(panel); Save(backdrop.gameObject);
            }
            SetTop(root, backdrop, dividerTop, true);
            SetTop(root, videos, dividerTop + 10f, true);
            PlaylistThemeGraphics.SetColor(videoImage, Color.clear);
            foreach (var panel in new[] { view.queuePanel, view.historyPanel, view.userPanel })
            {
                if (panel == null) continue;
                SetTop(root, (RectTransform)panel.transform, dividerTop, true);
                var viewport = panel.transform.Find("List viewport") as RectTransform;
                if (viewport == null || Mathf.Approximately(viewport.offsetMax.y, -10f)) continue;
                Undo.RecordObject(viewport, "Align list content with playlist rows");
                viewport.offsetMax = new Vector2(viewport.offsetMax.x, -10f);
                Save(viewport);
            }

            const float buttonSize = 48f;
            const float buttonGap = 12f;
            var upperRight = root.InverseTransformPoint(backdrop.TransformPoint(new Vector3(backdrop.rect.xMax, backdrop.rect.yMax)));
            var upperLeft = root.InverseTransformPoint(backdrop.TransformPoint(new Vector3(backdrop.rect.xMin, backdrop.rect.yMax)));
            float right = upperRight.x - root.rect.xMin;
            float left = upperLeft.x - root.rect.xMin;
            if (root.Find("Playback mode") is RectTransform mode)
            {
                Place(mode, right - buttonSize, 11f, buttonSize, buttonSize);
                if (view.playbackModeIcon != null)
                {
                    var icon = view.playbackModeIcon.rectTransform;
                    Undo.RecordObject(icon, "Size playback mode icon");
                    icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(.5f, .5f);
                    icon.anchoredPosition = Vector2.zero;
                    icon.sizeDelta = new Vector2(22f, 22f);
                    Save(icon);
                }
            }
            // Reserve one additional button slot to the left of the two existing controls.
            var header = Rect(root, "Video list header");
            float headerWidth = right - left - 3f * (buttonSize + buttonGap);
            float headerHeight = dividerTop - 8f;
            Place(header, left, 8f, headerWidth, headerHeight);
            if (header.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(header.gameObject);
            var panelColor = backdrop.GetComponent<Image>().color;
            var tab = HeaderImage(header, "Tab background", panelColor);
            var tabSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaylistFactory.Root + "/Icons/modern-rounded.png");
            if (tab.sprite != tabSprite || tab.type != UnityEngine.UI.Image.Type.Sliced)
            {
                Undo.RecordObject(tab, "Apply rounded playlist tab");
                tab.sprite = tabSprite;
                tab.type = UnityEngine.UI.Image.Type.Sliced;
                Save(tab);
            }
            Place(tab.rectTransform, 0f, 0f, headerWidth, headerHeight + 16f);
            var textTint = view.iconColor;
            textTint.a = panelColor.a;
            var rule = HeaderImage(header, "Tab separator", Color.Lerp(panelColor, textTint, .12f));
            Place(rule.rectTransform, 20f, headerHeight - 6f, headerWidth - 40f, 1f);
            var libraryFont = title.GetComponent<Text>().font;
            var titleLabel = VideoListLabel(header, backdrop, "Playlist title", libraryFont, 16, FontStyle.Bold, view.iconColor, 7f, 22f);
            var descLabel = VideoListLabel(header, backdrop, "Playlist description", libraryFont, 12, FontStyle.Normal, view.sidebarMutedColor, 29f, 18f);
            if (view.videoListBackdrop != backdrop || view.videoListHeader != header ||
                view.videoListTitle != titleLabel || view.videoListDescription != descLabel)
            {
                Undo.RecordObject(view, "Connect playlist list heading");
                view.videoListBackdrop = backdrop; view.videoListHeader = header;
                view.videoListTitle = titleLabel; view.videoListDescription = descLabel;
                Save(view);
            }
            SetInitialHeader(view);
            PlaylistRemoteToggle.PositionButton(view);
            RefineWideFooter(view, tabs, backdrop, videos, right);
            PlaylistQueueUI.ApplyWideQueueFooter(view);
            PlaylistReleaseVersion.AlignWithBrand(view);
        }

        static void SetInitialHeader(PlaylistView view)
        {
            string title = "", description = "";
            if (view.queuePanel != null && view.queuePanel.activeSelf)
                title = PlaylistView.QueueTitle;
            else if (view.historyPanel != null && view.historyPanel.activeSelf)
            {
                title = PlaylistView.HistoryTitle;
                description = PlaylistView.HistoryDescription;
            }
            else if (view.userPanel != null && view.userPanel.activeSelf)
            {
                title = PlaylistView.SavedTitle;
                description = PlaylistView.SavedDescription;
            }
            bool special = title.Length > 0;
            bool show = special || view.videoListBackdrop.gameObject.activeSelf;
            SetHeaderVisibility(view.videoListHeader.gameObject, show);
            if (view.descriptionLabel != null) SetHeaderVisibility(view.descriptionLabel.gameObject, !show);
            if (!special) return;
            var heading = view.videoListTitle;
            var subtitle = view.videoListDescription;
            Undo.RecordObjects(new UnityEngine.Object[] { heading, subtitle, heading.rectTransform }, "Set initial playlist tab heading");
            heading.text = title;
            subtitle.text = description;
            var rect = heading.rectTransform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, description.Length == 0 ? -14f : -7f);
            SetHeaderVisibility(heading.gameObject, true);
            SetHeaderVisibility(subtitle.gameObject, description.Length > 0);
            Save(heading); Save(subtitle); Save(rect);
        }

        static void SetHeaderVisibility(GameObject target, bool visible)
        {
            if (target.activeSelf == visible) return;
            Undo.RecordObject(target, "Match playlist header visibility");
            target.SetActive(visible);
            Save(target);
        }

        static Image HeaderImage(RectTransform parent, string name, Color color)
        {
            var rect = Rect(parent, name);
            var image = rect.GetComponent<Image>();
            if (image == null)
            {
                image = Undo.AddComponent<Image>(rect.gameObject);
                image.raycastTarget = false;
                Save(image);
            }
            PlaylistThemeGraphics.SetColor(image, color);
            return image;
        }

        static Text VideoListLabel(RectTransform parent, RectTransform previousParent, string name, Font labelFont, int size,
                                   FontStyle style, Color color, float top, float height)
        {
            var previous = previousParent.Find(name) as RectTransform;
            var rect = parent.Find(name) as RectTransform;
            if (rect == null && previous != null)
            {
                rect = previous;
                Undo.SetTransformParent(rect, parent, "Move playlist caption into tab");
            }
            if (rect == null) rect = Rect(parent, name);
            Undo.RecordObject(rect, "Place playlist caption");
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f);
            rect.offsetMin = new Vector2(20f, -top - height);
            rect.offsetMax = new Vector2(-20f, -top);
            var label = rect.GetComponent<Text>();
            if (label == null)
            {
                label = Undo.AddComponent<Text>(rect.gameObject);
                label.font = labelFont;
                label.fontSize = size;
                label.fontStyle = style;
                label.alignment = TextAnchor.MiddleLeft;
                label.raycastTarget = false;
                label.supportRichText = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.color = color;
                Save(label);
            }
            Save(rect);
            return label;
        }

        static void RefineWideFooter(PlaylistView view, RectTransform tabs, RectTransform backdrop, RectTransform videos, float right)
        {
            var root = (RectTransform)view.transform;
            var play = root.Find("Play") as RectTransform;
            var rail = view.volumeSlider == null ? null : (RectTransform)view.volumeSlider.transform;
            var value = view.volumeLabel == null ? null : view.volumeLabel.rectTransform;
            var caption = root.Find("Volume caption") as RectTransform;
            if (play != null && rail != null && value != null)
            {
                float valueRight = root.InverseTransformPoint(value.TransformPoint(new Vector3(value.rect.xMax, 0f))).x - root.rect.xMin;
                float growth = right - valueRight;
                if (growth > .01f)
                {
                    Undo.RecordObjects(new UnityEngine.Object[] { rail, value }, "Extend playlist volume slider");
                    rail.offsetMax += new Vector2(growth, 0f);
                    value.anchoredPosition += new Vector2(growth, 0f);
                    Save(rail); Save(value);
                }
                var track = rail.Find("Track") as RectTransform;
                float center = Top(root, play) + play.rect.height * .5f + 11f;
                float alignment = center - (track == null ? Top(root, rail) + rail.rect.height * .5f :
                    Top(root, track) + track.rect.height * .5f);
                foreach (var item in new[] { caption, rail, value })
                    if (item != null) SetTop(root, item, Top(root, item) + alignment, false);
            }
            float footerTop = float.PositiveInfinity;
            foreach (var control in new[] { play, root.Find("Now playing title viewport") as RectTransform, caption, rail, value })
                if (control != null && control.gameObject.activeSelf)
                    footerTop = Mathf.Min(footerTop, Top(root, control));
            if (float.IsPositiveInfinity(footerTop)) return;
            foreach (var pane in new[] { tabs, backdrop, videos, view.queuePanel?.transform as RectTransform,
                     view.historyPanel?.transform as RectTransform, view.userPanel?.transform as RectTransform })
            {
                if (pane == null) continue;
                float growth = footerTop - 12f - (Top(root, pane) + pane.rect.height);
                if (growth <= .01f) continue;
                Undo.RecordObject(pane, "Use spare space above playlist footer");
                pane.offsetMin -= new Vector2(0f, growth);
                Save(pane);
            }
        }

        static void SetWidth(RectTransform rect, float width)
        {
            if (Mathf.Abs(rect.rect.width - width) < .01f) return;
            Undo.RecordObject(rect, "Shorten divider to sidebar width");
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            Save(rect);
        }

        static float Top(RectTransform root, RectTransform rect) =>
            root.rect.yMax - root.InverseTransformPoint(rect.TransformPoint(new Vector3(0f, rect.rect.yMax))).y;

        static void SetTop(RectTransform root, RectTransform rect, float top, bool keepBottom)
        {
            if (rect == null) return;
            float delta = Top(root, rect) - top;
            if (Mathf.Abs(delta) < .01f) return;
            Undo.RecordObject(rect, "Adjust playlist vertical spacing");
            if (keepBottom) rect.offsetMax += new Vector2(0f, delta);
            else rect.anchoredPosition += new Vector2(0f, delta);
            Save(rect);
        }

        static void MoveFromOldTop(RectTransform root, GameObject panel, float oldTop, float newTop)
        {
            if (panel != null && panel.transform is RectTransform rect && Mathf.Abs(Top(root, rect) - oldTop) < .1f)
                SetTop(root, rect, newTop, true);
        }

        static Color VideoListSurface(PlaylistView view, Color fallback)
        {
            var image = view.listPickerPanel == null && view.videoListBackdrop != null ? view.videoListBackdrop.GetComponent<Image>() :
                view.videoScroll != null ? view.videoScroll.GetComponent<Image>() : null;
            return image == null ? fallback : image.color;
        }
        public static void EnsureNowPlayingProgress(PlaylistView view)
        {
            if (view.nowPlayingTitle == null) return;
            var title = view.nowPlayingTitle.rectTransform;
            var bounds = title.parent.name == "Now playing title viewport" ? (RectTransform)title.parent : title;
            var track = Rect(view.transform, "Now playing progress");
            Undo.RecordObject(track, "Position progress below now playing title");
            track.anchorMin = bounds.anchorMin;
            track.anchorMax = bounds.anchorMax;
            track.pivot = bounds.pivot;
            track.sizeDelta = new Vector2(bounds.rect.width, 3);
            track.anchoredPosition = bounds.anchoredPosition + new Vector2(0, -bounds.rect.height - 5);
            var sprite = PlaylistPresentation.SolidProgress();
            var background = track.GetComponent<Image>();
            if (background == null) background = Undo.AddComponent<Image>(track.gameObject);
            Undo.RecordObject(background, "Style now playing progress track");
            background.sprite = sprite;
            background.color = new Color(view.iconColor.r, view.iconColor.g, view.iconColor.b, .04f);
            background.raycastTarget = false;
            var fillRect = Rect(track, "Fill");
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var fill = fillRect.GetComponent<Image>();
            if (fill == null) fill = Undo.AddComponent<Image>(fillRect.gameObject);
            Undo.RecordObject(fill, "Style now playing progress fill");
            fill.sprite = sprite; fill.color = view.accentColor; fill.raycastTarget = false;
            fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = 0; fill.fillAmount = 0;
            Undo.RecordObject(view, "Wire now playing progress");
            view.nowPlayingProgress = fill; view.nowPlayingProgressTrack = track.gameObject;
            foreach (var old in view.videoProgress.Concat(view.queueProgress))
                if (old != null) { Undo.RecordObject(old.gameObject, "Hide row playback progress"); old.gameObject.SetActive(false); Save(old.gameObject); }
            track.gameObject.SetActive(false);
            Save(track); Save(track.gameObject); Save(background); Save(fillRect); Save(fill); Save(view);
        }
        public static void EnsureNowPlayingMarquee(PlaylistView view)
        {
            var label = view.nowPlayingTitle;
            if (label == null) return;
            var rect = label.rectTransform;
            var viewport = rect.parent.name == "Now playing title viewport" ? rect.parent as RectTransform : null;
            if (viewport == null)
            {
                viewport = Rect(rect.parent, "Now playing title viewport");
                Undo.RecordObject(viewport, "Keep now playing title bounds");
                viewport.anchorMin = rect.anchorMin;
                viewport.anchorMax = rect.anchorMax;
                viewport.pivot = rect.pivot;
                viewport.sizeDelta = rect.sizeDelta;
                viewport.anchoredPosition = rect.anchoredPosition;
                Save(viewport);
                Undo.SetTransformParent(rect, viewport, "Clip scrolling now playing title");
                Undo.RecordObject(rect, "Fit now playing title viewport");
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                Save(rect);
            }
            if (viewport.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(viewport.gameObject);
            var marquee = viewport.GetComponent<PlaylistTitleMarquee>();
            if (marquee != null && UdonSharpEditorUtility.GetBackingUdonBehaviour(marquee) == null)
            {
                Undo.DestroyObjectImmediate(marquee);
                marquee = null;
            }
            if (marquee == null) marquee = UdonSharpUndo.AddComponent<PlaylistTitleMarquee>(viewport.gameObject);
            UdonSharpEditorUtility.CopyUdonToProxy(marquee);
            Undo.RecordObject(marquee, "Scroll overflowing now playing title");
            marquee.label = label;
            marquee.viewport = viewport;
            marquee.scrollOverflow = true;
            marquee.speed = 28f;
            marquee.pause = 1.5f;
            Save(marquee);
        }
        public static void ApplyControlRefinements(PlaylistView view)
        {
            var mode = view.transform.Find("Playback mode") as RectTransform;
            if (mode != null)
            {
                var version = mode.Find("Release version") as RectTransform;
                Vector3 versionPosition = version == null ? Vector3.zero : version.position;
                // Keep the existing right edge and version placement.
                float right = mode.anchoredPosition.x + mode.rect.width;
                Undo.RecordObject(mode, "Use icon-only playback mode");
                mode.sizeDelta = new Vector2(40, mode.sizeDelta.y);
                mode.anchoredPosition = new Vector2(right - 40, mode.anchoredPosition.y);
                Save(mode);
                if (version != null)
                {
                    Undo.RecordObject(version, "Keep version placement");
                    version.position = versionPosition;
                    Save(version);
                }
                if (view.playbackModeIcon != null)
                {
                    var rect = view.playbackModeIcon.rectTransform;
                    Undo.RecordObject(rect, "Center playback mode icon");
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                    rect.anchoredPosition = Vector2.zero;
                    Save(rect);
                }
                if (view.playbackModeLabel != null)
                {
                    Undo.RecordObject(view.playbackModeLabel.gameObject, "Hide playback mode text");
                    view.playbackModeLabel.gameObject.SetActive(false);
                    Save(view.playbackModeLabel.gameObject);
                }
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaylistFactory.Root + "/Icons/modern-rounded.png");
            foreach (var row in view.queueRows)
            {
                if (row == null) continue;
                var remove = row.transform.Find("Remove queued item");
                if (remove == null) continue;
                var button = remove.GetComponent<Button>();
                var image = remove.GetComponent<Image>();
                if (button == null || image == null) continue;
                Undo.RecordObject(image, "Restyle queue remove button");
                image.sprite = sprite;
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.color = Color.white;
                Save(image);
                Undo.RecordObject(button, "Quiet queue remove interaction");
                var colors = button.colors;
                colors.normalColor = colors.selectedColor = Color.clear;
                colors.highlightedColor = new Color(1, 1, 1, .06f);
                colors.pressedColor = new Color(1, 1, 1, .1f);
                button.colors = colors;
                Save(button);
                var label = remove.GetComponentInChildren<Text>(true);
                if (label == null) continue;
                Undo.RecordObject(label, "Match queue remove foreground");
                label.color = view.sidebarMutedColor;
                Save(label);
            }
        }
        static void Queue(PlaylistView v)
        {
            if (v.queuePanel == null) return;
            var panel = (RectTransform)v.queuePanel.transform; float width = panel.rect.width;
            var add = panel.Find("Add video") as RectTransform; var next = panel.Find("Skip queued playback") as RectTransform;
            Skin(next?.GetComponent<Image>(), new Color(text.r, text.g, text.b, .06f));
            Place(add, 0, 10, width - 114, 38); Caption(add, "＋ 動画を追加 (URL入力)", 11, accent); Skin(add?.GetComponent<Image>(), new Color(accent.r, accent.g, accent.b, .12f));
            Place(next, width - 104, 10, 104, 38); Caption(next, "次の動画へ", 12, text); v.queueNextButton = next == null ? null : next.GetComponent<Button>(); if (v.queueNextButton != null) { v.queueNextButton.interactable = false; Save(v.queueNextButton); }
            var viewport = panel.Find("List viewport") as RectTransform;
            if (viewport != null) { Undo.RecordObject(viewport, "Reserve queue action bar"); viewport.offsetMax = new Vector2(viewport.offsetMax.x, -60); Save(viewport); }
            foreach (var bar in panel.GetComponentsInChildren<Scrollbar>(true)) { bar.gameObject.SetActive(false); Save(bar.gameObject); }
            var empty = Rect(panel, "Empty queue"); Place(empty, 16, 60, width - 32, panel.rect.height - 60); v.queueEmptyState = empty.gameObject;
            var icon = Image(empty, "Icon", muted); icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaylistFactory.Root + "/Icons/tab-queue.png"); icon.type = UnityEngine.UI.Image.Type.Simple; Place(icon.rectTransform, (width - 80) / 2, (empty.rect.height - 110) / 2, 32, 32);
            var title = Label(empty, "Title", "再生キューは空です", 13, muted); title.alignment = TextAnchor.MiddleCenter; Place(title.rectTransform, 0, empty.rect.height / 2 - 8, width - 32, 24);
            var hint = empty.Find("Guide"); if (hint != null) { hint.gameObject.SetActive(false); Save(hint.gameObject); }
            if (v.queueAddPanel != null) { var form = (RectTransform)v.queueAddPanel.transform; Place(form, 8, 60, width - 16, 132); }
        }
        static void Details(PlaylistView v, float width, float height, float left, float top)
        {
            if (v.historyUrlPanel == null) return;
            var panel = (RectTransform)v.historyUrlPanel.transform; Place(panel, left, top, width, height); Skin(panel.GetComponent<Image>(), surface);
            var viewport = Rect(panel, "Detail viewport"); Place(viewport, 0, 0, width, height - 62);
            if (panel.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(panel.gameObject);
            var content = Rect(viewport, "Detail content"); Place(content, 0, 0, width, height - 62); v.detailContent = content;
            foreach (var name in new[] { "Heading", "URL input", "Play video", "Queue video", "Close URL", "Remove user video", "Select URL", "Copy hint" })
            {
                var item = panel.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == name);
                if (item != null && item.parent != panel) Undo.SetTransformParent(item, panel, "Keep original detail controls and prefab links");
            }
            var oldScroll = viewport.GetComponent<ScrollRect>(); if (oldScroll != null) { oldScroll.enabled = false; Save(oldScroll); }
            var scroll = panel.GetComponent<ScrollRect>(); if (scroll == null) scroll = Undo.AddComponent<ScrollRect>(panel.gameObject);
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true; scroll.scrollSensitivity = 0; scroll.movementType = ScrollRect.MovementType.Clamped; Save(scroll);
            var hit = viewport.GetComponent<Image>(); if (hit != null) { hit.raycastTarget = false; Save(hit); }
            var source = content.Find("Source playlist"); if (source != null) Undo.SetTransformParent(source, panel, "Keep detail caption beside existing controls");
            v.detailSourceLabel = Label(panel, "Source playlist", "", 11, muted); Place(v.detailSourceLabel.rectTransform, 24, 18, width - 48, 22);
            if (v.detailTitle != null) { Place(v.detailTitle.rectTransform, 24, 56, width - 48, 58); v.detailTitle.fontSize = 18; v.detailTitle.resizeTextForBestFit = false; v.detailTitle.horizontalOverflow = HorizontalWrapMode.Wrap; v.detailTitle.verticalOverflow = VerticalWrapMode.Overflow; v.detailTitle.alignment = TextAnchor.UpperLeft; v.detailTitle.fontStyle = FontStyle.Bold; Save(v.detailTitle); }
            if (v.detailUrlInput != null) { Place(v.detailUrlInput.GetComponent<RectTransform>(), 24, 134, width - 48, 44); Skin(v.detailUrlInput.GetComponent<Image>(), background); SingleLine(v.detailUrlInput.textComponent, 12); }
            var select = panel.Find("Select URL") as RectTransform;
            if (select != null && v.detailUrlInput != null)
            {
                select.gameObject.SetActive(false); Save(select.gameObject); v.detailSelectButton = select;
                var label = v.detailUrlInput.textComponent.rectTransform;
                Undo.RecordObject(label, "Use full URL field width"); label.offsetMax = new Vector2(-8, label.offsetMax.y); Save(label);
            }
            var hint = panel.Find("Copy hint"); if (hint != null) hint.gameObject.SetActive(false);
            var play = panel.Find("Play video") as RectTransform; Place(play, 24, 202, (width - 60) / 2, 46); Skin(play?.GetComponent<Image>(), accent); Caption(play, "▶ 今すぐ再生", 14, background); v.detailPlayButton = play;
            PlaylistAppearance.ApplyDetailPlayTheme(v.GetComponent<PlaylistSetup>());
            var queue = panel.Find("Queue video") as RectTransform; Place(queue, 36 + (width - 60) / 2, 202, (width - 60) / 2, 46); Skin(queue?.GetComponent<Image>(), new Color(text.r, text.g, text.b, .06f)); Caption(queue, "＋ キューへ追加", 14, text);
            var barImage = Image(panel, "Detail scrollbar", Color.clear); barImage.raycastTarget = true; Place(barImage.rectTransform, width - 8, 0, 6, height - 62);
            var bar = barImage.GetComponent<Scrollbar>(); if (bar == null) bar = Undo.AddComponent<Scrollbar>(barImage.gameObject);
            var area = Rect(bar.transform, "Sliding area"); Place(area, 0, 0, 6, height - 62);
            var thumb = Image(area, "Handle", new Color(text.r, text.g, text.b, .2f)); thumb.raycastTarget = true; thumb.rectTransform.anchorMin = Vector2.zero; thumb.rectTransform.anchorMax = Vector2.one; thumb.rectTransform.offsetMin = thumb.rectTransform.offsetMax = Vector2.zero;
            bar.handleRect = thumb.rectTransform; bar.targetGraphic = thumb; bar.direction = Scrollbar.Direction.BottomToTop; scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            if (scroll.onValueChanged.GetPersistentEventCount() == 0) UnityEventTools.AddStringPersistentListener(scroll.onValueChanged, UdonSharpEditorUtility.GetBackingUdonBehaviour(v).SendCustomEvent, "_ScrollModernDetails");
            Save(bar); Save(scroll); Save(barImage); Save(thumb); Save(area); Save(thumb.rectTransform);
            foreach (var name in new[] { "Close URL", "Remove user video" })
            {
                var r = panel.Find(name) as RectTransform; if (r == null) continue;
                Undo.RecordObject(r, "Keep detail footer at bottom"); r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = Vector2.zero; r.anchoredPosition = new Vector2(12, 12); r.sizeDelta = new Vector2(name == "Close URL" ? width - 24 : (width - 32) / 2, 38); Save(r);
                Skin(r.GetComponent<Image>(), new Color(text.r, text.g, text.b, .04f)); if (name == "Close URL") Caption(r, "← リストに戻る", 12, muted);
                r.SetAsLastSibling();
            }
        }
        public static void RepairDetails(PlaylistView v)
        {
            UdonSharpEditorUtility.CopyUdonToProxy(v); var root = (RectTransform)v.transform;
            rounded = AssetDatabase.LoadAssetAtPath<Sprite>(PlaylistFactory.Root + "/Icons/modern-rounded.png");
            circle = AssetDatabase.LoadAssetAtPath<Sprite>(PlaylistFactory.Root + "/Icons/modern-circle.png");
            text = v.iconColor; muted = v.connectionLabel.color; accent = v.accentColor; font = root.Find("Library title").GetComponent<Text>().font;
            background = root.Find("Background").GetComponent<Image>().color; surface = VideoListSurface(v, background);
            var panel = (RectTransform)v.historyUrlPanel.transform;
            Details(v, panel.rect.width, panel.rect.height, panel.anchoredPosition.x, -panel.anchoredPosition.y);
            foreach (var c in panel.GetComponentsInChildren<Component>(true)) if (c != null && !(c is UdonSharp.UdonSharpBehaviour)) Save(c);
            Save(v);
        }
    }
}
