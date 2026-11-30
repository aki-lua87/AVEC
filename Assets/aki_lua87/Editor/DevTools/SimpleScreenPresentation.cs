using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;
using aki_lua87.CommonVideoPlaylist;
using aki_lua87.CommonVideoPlaylist.Editor;

namespace aki_lua87.AVEC.SimpleScreen.Editor
{
    // Property-only migration for an existing SimpleScreen UI.
    public static class SimpleScreenPresentation
    {
        static readonly Color TextColor = new Color(.94f, .95f, .97f, 1);
        static readonly Color Muted = new Color(.58f, .65f, .73f, 1);
        static readonly Color Accent = new Color(.18f, .90f, .62f, 1);
        static readonly Color Surface = new Color(.07f, .08f, .095f, .96f);
        static void Save(Object value) { PlaylistConnections.Save(value); }
        static RectTransform Child(Transform parent, string name)
        {
            var existing = parent.Find(name) as RectTransform;
            if (existing != null) return existing;
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(go, "Add SimpleScreen UI element");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }
        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            Undo.RecordObject(rect, "Position SimpleScreen control");
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            Save(rect);
        }
        static void Stretch(RectTransform rect, float padding = 0)
        {
            Undo.RecordObject(rect, "Fit SimpleScreen control");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * padding;
            rect.offsetMax = -Vector2.one * padding;
            Save(rect);
        }
        static Image Image(RectTransform rect, Sprite sprite, Color color, bool sliced = false)
        {
            var image = rect.GetComponent<Image>();
            if (image == null) image = Undo.AddComponent<Image>(rect.gameObject);
            Undo.RecordObject(image, "Style SimpleScreen surface");
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = false;
            Save(image);
            return image;
        }
        static Text Label(Transform parent, string name, Font font, string text, int size, Color color)
        {
            var rect = Child(parent, name);
            var label = rect.GetComponent<Text>();
            if (label == null) label = Undo.AddComponent<Text>(rect.gameObject);
            Undo.RecordObject(label, "Style SimpleScreen label");
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.resizeTextForBestFit = false;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            Save(label);
            return label;
        }
        static Button Button(Transform parent, string name, SimpleScreenUI ui, string method, Sprite sprite, Color color)
        {
            var rect = Child(parent, name);
            var image = Image(rect, sprite, color, true);
            image.raycastTarget = true;
            Save(image);
            var button = rect.GetComponent<Button>();
            bool created = button == null;
            if (created) button = Undo.AddComponent<Button>(rect.gameObject);
            Undo.RecordObject(button, "Style SimpleScreen button");
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1);
            colors.pressedColor = new Color(.8f, .8f, .8f, 1);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (created) UnityEventTools.AddStringPersistentListener(button.onClick,
                UdonSharpEditorUtility.GetBackingUdonBehaviour(ui).SendCustomEvent, method);
            Save(button);
            return button;
        }
        static Sprite AssetSprite(string name, bool gradient)
        {
            string path = SimpleScreenBuilder.Root + "/Icons/" + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            int width = gradient ? 4 : 64, height = gradient ? 256 : 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                if (gradient)
                {
                    float t = y / (float)(height - 1);
                    float power = name == "OverlayBottomStrong" ? .75f : 1.6f;
                    pixels[y * width + x] = new Color(0, 0, 0, Mathf.Pow(name == "OverlayTop" ? t : 1 - t, power) * .99f);
                    continue;
                }
                var point = new Vector2((x + .5f) / 64 * 24, (y + .5f) / 64 * 24);
                float distance = float.PositiveInfinity;
                if (name == "Sync")
                {
                    Vector2 delta = point - new Vector2(12, 12);
                    float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                    if ((angle > 20 && angle < 160) || (angle > -160 && angle < -20)) distance = Mathf.Abs(delta.magnitude - 7);
                    distance = Mathf.Min(distance, Segment(point, new Vector2(5, 20), new Vector2(5, 15)));
                    distance = Mathf.Min(distance, Segment(point, new Vector2(5, 15), new Vector2(10, 15)));
                    distance = Mathf.Min(distance, Segment(point, new Vector2(19, 4), new Vector2(19, 9)));
                    distance = Mathf.Min(distance, Segment(point, new Vector2(19, 9), new Vector2(14, 9)));
                }
                else
                {
                    distance = Mathf.Min(Capsule(point, new Vector2(7, 7), new Vector2(11, 11)), Capsule(point, new Vector2(13, 13), new Vector2(17, 17)));
                    distance = Mathf.Min(distance, Segment(point, new Vector2(8, 8), new Vector2(16, 16)));
                }
                pixels[y * width + x] = new Color(1, 1, 1, Mathf.Clamp01((.7f - distance) * 2.66f + .5f));
            }
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static float Segment(Vector2 point, Vector2 a, Vector2 b)
        {
            var line = b - a;
            return (point - a - line * Mathf.Clamp01(Vector2.Dot(point - a, line) / line.sqrMagnitude)).magnitude;
        }
        static float Capsule(Vector2 point, Vector2 a, Vector2 b) { return Mathf.Abs(Segment(point, a, b) - 3); }
        static void Slider(Slider slider, float x, float y, float width, Sprite rounded, Sprite circle)
        {
            Place((RectTransform)slider.transform, x, y, width, 36);
            var rootImage = slider.GetComponent<Image>();
            if (rootImage != null) { Undo.RecordObject(rootImage, "Keep slider hit area transparent"); rootImage.color = Color.clear; Save(rootImage); }
            Place((RectTransform)slider.transform.Find("Track"), 10, 14, width - 20, 7);
            Image((RectTransform)slider.transform.Find("Track"), rounded, new Color(.25f, .25f, .29f, 1), true);
            Place((RectTransform)slider.fillRect.parent, 10, 14, width - 20, 7);
            Image(slider.fillRect, rounded, Accent, true);
            Place((RectTransform)slider.handleRect.parent, 10, 7, width - 20, 22);
            Undo.RecordObject(slider.handleRect, "Round slider handle");
            slider.handleRect.anchorMin = new Vector2(slider.handleRect.anchorMin.x, 0);
            slider.handleRect.anchorMax = new Vector2(slider.handleRect.anchorMax.x, 1);
            slider.handleRect.anchoredPosition = Vector2.zero;
            slider.handleRect.sizeDelta = new Vector2(22, 0);
            Save(slider.handleRect);
            Image(slider.handleRect, circle, TextColor);
        }
        public static void Apply(SimpleScreenUI ui)
        {
            UdonSharpEditorUtility.CopyUdonToProxy(ui);
            var panel = (RectTransform)ui.panel.transform;
            Font font = ui.timeLabel.font;
            string icons = PlaylistFactory.Root + "/Icons/";
            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(icons + "modern-rounded.png");
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(icons + "modern-circle.png");
            var outline = AssetDatabase.LoadAssetAtPath<Sprite>(icons + "rounded-outline.png");
            Undo.RecordObject(ui, "Apply SimpleScreen onscreen design");
            Stretch(panel);
            Image(panel, null, Color.clear);
            var top = Child(panel, "Top gradient"); Place(top, 0, 0, 1280, 160);
            Image(top, AssetSprite("OverlayTop", true), Color.white); top.SetAsFirstSibling();
            var bottom = Child(panel, "Bottom gradient"); Place(bottom, 0, 540, 1280, 180);
            Image(bottom, AssetSprite("OverlayBottom", true), Color.white); bottom.SetSiblingIndex(1);
            var titleViewport = Child(panel, "Title viewport"); Place(titleViewport, 42, 24, 1060, 42);
            if (titleViewport.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(titleViewport.gameObject);
            ui.titleLabel = Label(titleViewport, "Title", font, "AVEC-PLAYER", 23, TextColor);
            ui.titleLabel.fontStyle = FontStyle.Bold; Save(ui.titleLabel); Stretch(ui.titleLabel.rectTransform);
            var marquee = titleViewport.GetComponent<PlaylistTitleMarquee>();
            if (marquee == null) marquee = UdonSharpUndo.AddComponent<PlaylistTitleMarquee>(titleViewport.gameObject);
            UdonSharpEditorUtility.CopyUdonToProxy(marquee);
            marquee.label = ui.titleLabel; marquee.viewport = titleViewport; marquee.singleLine = true; Save(marquee);
            ui.syncButton = Button(panel, "Sync", ui, nameof(SimpleScreenUI._Resync), rounded, Surface);
            Place((RectTransform)ui.syncButton.transform, 1142, 24, 108, 44);
            var syncBorder = Child(ui.syncButton.transform, "Outline"); Stretch(syncBorder);
            Image(syncBorder, outline, new Color(1, 1, 1, .025f), true); syncBorder.SetAsFirstSibling();
            var syncIcon = Child(ui.syncButton.transform, "Icon"); Place(syncIcon, 14, 12, 20, 20);
            Image(syncIcon, AssetSprite("Sync", false), Accent);
            var syncCaption = Label(ui.syncButton.transform, "Caption", font, "Sync", 17, TextColor);
            Place(syncCaption.rectTransform, 46, 0, 58, 44);
            Place(ui.statusLabel.rectTransform, 42, 72, 1140, 28); ui.statusLabel.fontSize = 16; Save(ui.statusLabel);
            Place(ui.timeLabel.rectTransform, 32, 599, 64, 28); ui.timeLabel.fontSize = 14; Save(ui.timeLabel);
            Slider(ui.seek, 96, 595, 1088, rounded, circle);
            ui.durationLabel = Label(panel, "Duration", font, "--:--", 14, Muted);
            Place(ui.durationLabel.rectTransform, 1190, 599, 64, 28);
            var play = Button(panel, "Playback", ui, nameof(SimpleScreenUI._TogglePlayback), circle, new Color(.14f, .15f, .18f, 1));
            Place((RectTransform)play.transform, 28, 644, 52, 52);
            var playIcon = Child(play.transform, "Icon"); Place(playIcon, 13, 13, 26, 26);
            ui.playSprite = PlaylistIcons.Get("play"); ui.pauseSprite = PlaylistIcons.Get("pause");
            ui.transportIcon = Image(playIcon, ui.playSprite, TextColor);
            var stop = Button(panel, "Stop", ui, nameof(SimpleScreenUI._Stop), circle, new Color(.09f, .10f, .12f, 1));
            Place((RectTransform)stop.transform, 92, 644, 52, 52);
            var stopIcon = Child(stop.transform, "Icon"); Place(stopIcon, 16, 16, 20, 20);
            Image(stopIcon, PlaylistIcons.Get("stop"), TextColor);
            var urlBar = Child(panel, "URL bar"); Place(urlBar, 164, 646, 814, 48);
            Image(urlBar, rounded, Surface, true);
            var urlBorder = Child(urlBar, "Outline"); Stretch(urlBorder);
            Image(urlBorder, outline, new Color(1, 1, 1, .025f), true); urlBorder.SetAsFirstSibling();
            var link = Child(urlBar, "Link icon"); Place(link, 14, 14, 20, 20); Image(link, AssetSprite("Link", false), Muted);
            Place((RectTransform)ui.urlInput.transform, 206, 648, 684, 44);
            var fieldImage = ui.urlInput.GetComponent<Image>(); Undo.RecordObject(fieldImage, "Transparent URL field"); fieldImage.color = Color.clear; Save(fieldImage);
            Stretch(ui.urlInput.textComponent.rectTransform, 4); ui.urlInput.textComponent.fontSize = 17; Save(ui.urlInput.textComponent);
            var placeholder = ui.urlInput.placeholder as Text;
            if (placeholder != null) { Stretch(placeholder.rectTransform, 4); placeholder.text = "Video URL..."; placeholder.fontSize = 17; Save(placeholder); }
            var load = ui.GetComponentsInChildren<Button>(true).First(b => b.name == "Load URL");
            Place((RectTransform)load.transform, 900, 653, 70, 34);
            Image((RectTransform)load.transform, rounded, Accent, true).raycastTarget = true;
            var loadCaption = load.GetComponentInChildren<Text>(true); loadCaption.text = "Play"; loadCaption.color = new Color(.025f,.06f,.05f,1); loadCaption.fontSize = 18; loadCaption.fontStyle = FontStyle.Bold;
            Stretch(loadCaption.rectTransform); Save(loadCaption);
            // Keep the existing prefab children in place and draw the shared URL surface behind them.
            int inputIndex = ui.urlInput.transform.GetSiblingIndex();
            if (urlBar.GetSiblingIndex() < inputIndex) inputIndex--;
            urlBar.SetSiblingIndex(inputIndex);
            var mute = ui.muteIcon.transform.parent as RectTransform; Place(mute, 994, 646, 40, 48);
            Image(mute, null, Color.clear).raycastTarget = true;
            Place(ui.muteIcon.rectTransform, 8, 12, 24, 24);
            ui.soundSprite = PlaylistIcons.Get("speaker"); ui.mutedSprite = PlaylistIcons.Get("speaker-muted");
            ui.muteIcon.sprite = ui.soundSprite; ui.muteIcon.color = TextColor; Save(ui.muteIcon);
            Slider(ui.volume, 1038, 652, 160, rounded, circle);
            Place(ui.volumeLabel.rectTransform, 1204, 652, 50, 36); ui.volumeLabel.fontSize = 14; Save(ui.volumeLabel);
            ui.hideDelay = 0;
            ui.panel.alpha = 0; ui.panel.interactable = false; ui.panel.blocksRaycasts = false; Save(ui.panel);
            foreach (var component in panel.GetComponentsInChildren<Component>(true))
                if (component != null && !(component is UdonSharp.UdonSharpBehaviour)) Save(component);
            Save(ui);
            RefineBottomMenu(ui);
        }
        public static void RefineBottomMenu(SimpleScreenUI ui)
        {
            UdonSharpEditorUtility.CopyUdonToProxy(ui);
            Undo.RecordObject(ui, "Refine SimpleScreen bottom menu");
            var panel = (RectTransform)ui.panel.transform;
            var rootImage = ui.GetComponent<Image>();
            Undo.RecordObject(rootImage, "Restrict ray activation to lower third");
            rootImage.raycastTarget = false; Save(rootImage);
            var region = Child(ui.transform, "Interaction region");
            Place(region, 0, 480, 1280, 240);
            var hit = Image(region, null, Color.clear); hit.raycastTarget = true; Save(hit);
            region.SetAsFirstSibling(); Save(region);
            var top = panel.Find("Top gradient");
            if (top != null) { Undo.RecordObject(top.gameObject, "Keep overlay in lower third"); top.gameObject.SetActive(false); Save(top.gameObject); }
            var bottom = panel.Find("Bottom gradient") as RectTransform;
            Place(bottom, 0, 480, 1280, 240);
            Image(bottom, AssetSprite("OverlayBottomStrong", true), Color.white);
            Place((RectTransform)ui.titleLabel.transform.parent, 42, 24, 1196, 42);
            Place(ui.statusLabel.rectTransform, 42, 548, 1196, 26);
            Place((RectTransform)ui.syncButton.transform, 1142, 648, 108, 44);
            var urlBar = panel.Find("URL bar") as RectTransform;
            Place(urlBar, 164, 646, 688, 48);
            Place((RectTransform)ui.urlInput.transform, 206, 648, 632, 44);
            Undo.RecordObject(ui.urlInput, "Submit URL on confirmation");
            ui.urlInput.AllowSendingOnEndEdit = true; Save(ui.urlInput);
            var load = ui.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Load URL");
            if (load != null) { Undo.RecordObject(load.gameObject, "Remove URL Play button"); load.gameObject.SetActive(false); Save(load.gameObject); }
            ui.loadingLabel = Label(panel, "URL loading", ui.urlInput.textComponent.font, "Loading...", ui.urlInput.textComponent.fontSize, TextColor);
            Place(ui.loadingLabel.rectTransform, 210, 648, 624, 44);
            ui.loadingLabel.gameObject.SetActive(false); Save(ui.loadingLabel.gameObject);
            Place((RectTransform)ui.muteIcon.transform.parent, 870, 646, 40, 48);
            Place((RectTransform)ui.volume.transform, 914, 652, 160, 36);
            Place(ui.volumeLabel.rectTransform, 1082, 652, 50, 36);
            ui.hideDelay = .5f; ui.fadeDuration = .5f;
            ui.panel.alpha = 0; ui.panel.interactable = false; ui.panel.blocksRaycasts = false; Save(ui.panel);
            Save(ui);
        }
    }
}
