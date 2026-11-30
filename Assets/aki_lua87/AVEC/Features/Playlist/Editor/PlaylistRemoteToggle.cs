using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Optional Remote integration uses editor reflection, never a runtime assembly dependency.
    [InitializeOnLoad]
    public static class PlaylistRemoteToggle
    {
        static bool pending;
        static PlaylistRemoteToggle()
        {
            EditorApplication.hierarchyChanged += Schedule;
            Undo.postprocessModifications += OnModified;
            Schedule();
        }
        static UndoPropertyModification[] OnModified(UndoPropertyModification[] changes)
        {
            if (changes.Any(c => c.currentValue.target is PlaylistSetup ||
                (c.currentValue.target != null && c.currentValue.target.GetType().FullName == "aki_lua87.CommonGestureRemote.RemoteSetup"))) Schedule();
            return changes;
        }
        static void Schedule()
        {
            if (pending || EditorApplication.isPlayingOrWillChangePlaymode) return;
            pending = true;
            EditorApplication.delayCall += () =>
            {
                pending = false;
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                EnsureLoaded();
            };
        }
        public static void EnsureLoaded()
        {
            foreach (var setup in Object.FindObjectsOfType<PlaylistSetup>(true))
                if (setup.gameObject.scene.IsValid() && PrefabStageUtility.GetPrefabStage(setup.gameObject) == null) Ensure(setup);
        }
        static Component Reference(Component component, string field)
        {
            return component == null ? null : component.GetType().GetField(field)?.GetValue(component) as Component;
        }
        public static void Ensure(PlaylistSetup setup, bool wireRemotes = true)
        {
            var view = setup == null ? null : setup.view;
            if (view == null || view.connectionLabel == null) return;
            if (wireRemotes)
            {
                var objects = new List<GameObject>();
                var type = PlaylistConnections.Resolve("aki_lua87.CommonGestureRemote.RemoteSetup");
                if (type != null)
                    foreach (var item in Object.FindObjectsOfType(type, true).OfType<Component>())
                    {
                        if (item.gameObject.scene != setup.gameObject.scene || PrefabStageUtility.GetPrefabStage(item.gameObject) != null) continue;
                        var remote = Reference(item, "remote");
                        if (remote == null || remote.transform == view.transform || view.transform.IsChildOf(remote.transform)) continue;
                        // Explicit playlist links also support shared-adapter tablet copies.
                        var linked = Reference(item, "playlist") as PlaylistView;
                        bool samePlayer = setup.player != null && Reference(item, "player") == setup.player;
                        bool sameView = linked == view || (linked != null && view.adapter != null && linked.adapter == view.adapter);
                        if ((samePlayer || sameView) && !objects.Contains(remote.gameObject)) objects.Add(remote.gameObject);
                    }
                objects.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
                if (view.remoteObjects == null || !view.remoteObjects.SequenceEqual(objects))
                {
                    Undo.RecordObject(view, "Connect playlist remote visibility");
                    view.remoteObjects = objects.ToArray();
                    PlaylistConnections.Save(view);
                }
            }
            if (view.remoteToggleButton == null)
            {
                var existing = view.transform.Find("Remote toggle");
                if (existing != null)
                {
                    Undo.RecordObject(view, "Restore remote toggle references");
                    view.remoteToggleButton = existing.gameObject;
                    view.remoteOffSlash = existing.Find("Off slash")?.gameObject;
                    PlaylistConnections.Save(view);
                }
                // Never create the button implicitly; UI without one has no remote toggle.
            }
            bool available = view.remoteObjects != null && view.remoteObjects.Any(o => o != null);
            if (view.remoteToggleButton != null && view.remoteToggleButton.activeSelf != available)
            {
                Undo.RecordObject(view.remoteToggleButton, "Show connected remote toggle");
                view.remoteToggleButton.SetActive(available);
                PlaylistConnections.Save(view.remoteToggleButton);
            }
        }
        // Explicit layout updates only; never reset authored positions on refresh.
        public static void PositionButton(PlaylistView view)
        {
            var root = view == null ? null : view.transform as RectTransform;
            var play = root == null ? null : root.Find("Play") as RectTransform;
            var rect = view == null || view.remoteToggleButton == null ? null : view.remoteToggleButton.transform as RectTransform;
            if (root == null || play == null || rect == null) return;
            bool wideToolbar = view.listPickerPanel == null && view.videoListHeader != null;
            var mode = wideToolbar || (view.listPickerPanel != null && root.rect.width < 600)
                ? root.Find("Playback mode") as RectTransform : null;
            var reference = mode == null ? play : mode;
            Undo.RecordObject(rect, "Position remote toggle");
            var topLeft = root.InverseTransformPoint(reference.TransformPoint(new Vector3(reference.rect.xMin, reference.rect.yMax, 0)));
            var size = reference.rect.size;
            float left = topLeft.x - root.rect.xMin;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2((mode == null ? root.rect.width - left : left - (wideToolbar ? 12f : 8f)) - size.x, topLeft.y - root.rect.yMax);
            PlaylistConnections.Save(rect);
            var icon = rect.Find("Remote icon") as RectTransform;
            if (icon != null)
            {
                Undo.RecordObject(icon, "Fit remote icon to playback button size");
                icon.anchorMin = icon.anchorMax = new Vector2(.5f, .5f);
                icon.anchoredPosition = Vector2.zero;
                icon.localScale = Vector3.one * Mathf.Min((size.x - 16) / 34f, (size.y - 12) / 78f);
                PlaylistConnections.Save(icon);
            }
            var slash = rect.Find("Off slash") as RectTransform;
            if (slash != null)
            {
                Undo.RecordObject(slash, "Center remote off slash");
                slash.anchorMin = slash.anchorMax = new Vector2(.5f, .5f);
                slash.anchoredPosition = Vector2.zero;
                slash.sizeDelta = new Vector2(Mathf.Min(size.x, size.y) * .86f, slash.sizeDelta.y);
                PlaylistConnections.Save(slash);
            }
        }
    }
}
