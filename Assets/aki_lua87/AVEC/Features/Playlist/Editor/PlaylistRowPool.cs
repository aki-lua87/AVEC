using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;
using VRC.SDKBase;

namespace aki_lua87.CommonVideoPlaylist.Editor
{
    // Keeps a fixed set of reusable video rows instead of one UdonBehaviour per entry.
    // Migration keeps the first existing rows, so their styling and recorded network IDs stay.
    public static class PlaylistRowPool
    {
        public static IEnumerable<Image> Rows(PlaylistView view) =>
            (view.videoImages ?? new Image[0]).Concat(view.videoPoolRows ?? new Image[0]).Where(row => row != null);
        public static IEnumerable<Text> Labels(PlaylistView view) =>
            (view.videoLabels ?? new Text[0]).Concat(view.videoPoolLabels ?? new Text[0]).Where(label => label != null);

        // Rows needed to cover the list height, the partly visible row, and the margins on both sides.
        public static int TargetSize(PlaylistView view, RectTransform row)
        {
            int largestTab = (view.videoTabs ?? new int[0]).GroupBy(tab => tab).Select(g => g.Count()).DefaultIfEmpty(0).Max();
            if (largestTab == 0 || view.videoScroll == null || view.videoScroll.content == null) return 0;
            float height = view.videoScroll.viewport != null ? view.videoScroll.viewport.rect.height : 0f;
            if (height <= 0f) height = ((RectTransform)view.videoScroll.transform).rect.height;
            var layout = view.videoScroll.content.GetComponent<VerticalLayoutGroup>();
            float spacing = layout != null ? layout.spacing : 0f;
            int visible = Mathf.CeilToInt(Mathf.Max(1f, height) / (RowHeight(row, layout) + spacing)) + 1;
            return Mathf.Min(largestTab, visible + 2 * PlaylistView.VideoPoolMargin);
        }

        static float RowHeight(RectTransform row, VerticalLayoutGroup layout)
        {
            if (row == null) return 1f;
            var element = row.GetComponent<LayoutElement>();
            float height = layout != null && layout.childControlHeight && element != null
                ? Mathf.Max(element.minHeight, element.preferredHeight) : row.rect.height;
            if (height <= 0f) height = row.rect.height;
            return Mathf.Max(1f, height);
        }

        static bool IsVideoRow(Transform t)
        {
            var click = t.GetComponent<PlaylistButton>();
            return click != null && !click.isTab && !click.enqueue && !click.removeQueueSlot && !click.historySlot && !click.userSlot &&
                t.GetComponent<Image>() != null && t.GetComponentInChildren<Text>(true) != null;
        }

        // Prefab-asset parts cannot be deleted from an instance.
        static bool Locked(GameObject go) => PrefabUtility.IsPartOfPrefabInstance(go) && !PrefabUtility.IsAddedGameObjectOverride(go);

        public static bool Ensure(PlaylistSetup setup)
        {
            var view = setup.view;
            var content = setup.videoContent as RectTransform;
            if (view == null || content == null || view.videoScroll == null || view.videoScroll.content != content) return false;
            PlaylistVirtualization.Ensure(view);
            bool migrating = view.videoImages != null && view.videoImages.Length > 0;
            // Current pool first, then per-entry rows from older releases, then rows left outside both arrays.
            var candidates = new List<Image>();
            foreach (var row in (view.videoPoolRows ?? new Image[0]).Concat(view.videoImages ?? new Image[0])
                .Concat(content.Cast<Transform>().Select(t => t.GetComponent<Image>())))
                if (row != null && row.transform.parent == content && IsVideoRow(row.transform) && !candidates.Contains(row)) candidates.Add(row);
            var sample = candidates.Count > 0 ? candidates[0].rectTransform : setup.videoTemplate == null ? null : setup.videoTemplate.GetComponent<RectTransform>();
            int target = TargetSize(view, sample);
            var keep = new List<Image>();
            var doomed = new List<GameObject>();
            foreach (var row in candidates)
            {
                if (keep.Count < target) keep.Add(row);
                else doomed.Add(row.gameObject);
            }
            // The row-level queue action was replaced by the details screen and is always hidden.
            foreach (var row in keep)
                foreach (var click in row.GetComponentsInChildren<PlaylistButton>(true))
                    if (click.enqueue && click.transform != row.transform) doomed.Add(click.gameObject);
            int removed = 0, hidden = 0, forgotten = 0;
            if (doomed.Count > 0) forgotten = RemoveGenerated(doomed, out removed, out hidden);
            int created = 0;
            while (keep.Count < target) { keep.Add(Create(setup, keep)); created++; }

            bool changed = removed + hidden + created > 0;
            var rows = keep.ToArray();
            var labels = keep.Select(row => row.GetComponentInChildren<Text>(true)).ToArray();
            var buttons = keep.Select(row => row.GetComponent<PlaylistButton>()).ToArray();
            if (!rows.SequenceEqual(view.videoPoolRows ?? new Image[0]) || !labels.SequenceEqual(view.videoPoolLabels ?? new Text[0]) ||
                !buttons.SequenceEqual(view.videoPoolButtons ?? new PlaylistButton[0]) ||
                (view.videoImages?.Length ?? 0) != 0 || (view.videoLabels?.Length ?? 0) != 0)
            {
                PlaylistUndo.RecordObject(view, "Pool playlist rows");
                view.videoPoolRows = rows; view.videoPoolLabels = labels; view.videoPoolButtons = buttons;
                view.videoImages = new Image[0]; view.videoLabels = new Text[0];
                view.videoProgress = keep.Select(row => PlaylistEnhancements.Progress(row.transform, view)).ToArray();
                changed = true;
            }
            if (doomed.Count > 0)
                view.queueAddButtons = setup.GetComponentsInChildren<PlaylistButton>(true).Where(b => b.enqueue).Select(b => b.gameObject).ToArray();
            Order(view, keep);
            Preview(view, keep);
            PlaylistVirtualization.Ensure(view);
            if (changed) PlaylistConnections.Save(view);
            // A migration always logs: the update guide asks users to save when this message appears.
            if (migrating || removed + hidden + created > 0)
                Debug.Log("[CVP] " + setup.name + ": " + (migrating ? "動画行を再利用方式に移行しました" : "動画行の数を調整しました") +
                    "（" + keep.Count + "行 / 追加" + created + " / 削除" + removed + " / Network ID記録の整理" + forgotten + "件）", setup);
            if (hidden > 0)
                Debug.LogWarning("[CVP] " + setup.name + ": Prefabに含まれる動画行・ボタン" + hidden + "個は削除できないため非表示にしました。", setup);
            return changed;
        }

        // Deletes generated objects and their scene network ID records. Prefab-asset parts cannot be
        // deleted from an instance, so they are hidden and keep their records.
        public static int RemoveGenerated(IEnumerable<GameObject> targets, out int removed, out int hidden)
        {
            var deletable = new List<GameObject>();
            hidden = 0;
            foreach (var go in targets.Distinct())
            {
                if (go == null) continue;
                if (!Locked(go)) { deletable.Add(go); continue; }
                if (go.activeSelf)
                {
                    PlaylistUndo.RecordObject(go, "Hide playlist row");
                    go.SetActive(false); PlaylistConnections.Save(go);
                }
                hidden++;
            }
            // A parent and its child may both be listed; delete the outermost only.
            deletable = deletable.Where(go => !deletable.Any(other => other != go && go.transform.IsChildOf(other.transform))).ToList();
            int forgotten = ForgetNetworkIds(deletable);
            foreach (var go in deletable) PlaylistUndo.DestroyObjectImmediate(go);
            removed = deletable.Count;
            return forgotten;
        }

        // The SDK does not drop records of deleted objects, and the upload step fails on them
        // (InvalidObject). Remove only the records that point into the objects being deleted.
        public static int ForgetNetworkIds(IEnumerable<GameObject> roots)
        {
            var objects = new HashSet<GameObject>();
            var scenes = new HashSet<UnityEngine.SceneManagement.Scene>();
            foreach (var root in roots)
            {
                if (root == null) continue;
                scenes.Add(root.scene);
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) objects.Add(t.gameObject);
            }
            int forgotten = 0;
            foreach (var scene in scenes)
            {
                if (!scene.IsValid() || !scene.isLoaded) continue;
                foreach (var go in scene.GetRootGameObjects())
                    foreach (var container in go.GetComponentsInChildren<INetworkIDContainer>(true))
                    {
                        var records = container.NetworkIDCollection;
                        if (records == null || !records.Any(p => p != null && p.gameObject != null && objects.Contains(p.gameObject))) continue;
                        var target = (Object)container;
                        PlaylistUndo.RecordObject(target, "Remove network IDs of deleted playlist rows");
                        forgotten += records.RemoveAll(p => p != null && p.gameObject != null && objects.Contains(p.gameObject));
                        PlaylistConnections.Save(target);
                    }
            }
            return forgotten;
        }

        static Image Create(PlaylistSetup setup, List<Image> keep)
        {
            int index = keep.Count;
            if (keep.Count == 0)
            {
                var first = PlaylistBaker.Row(setup, setup.videoTemplate, setup.videoContent, "", index, false);
                first.GetComponentInChildren<Text>(true).supportRichText = false;
                PlaylistConnections.Save(first.gameObject);
                return first;
            }
            // Clone a styled row so added rows keep the user's UI adjustments.
            var go = Object.Instantiate(keep[keep.Count - 1].gameObject, setup.videoContent, false);
            go.name = "Video " + index;
            PlaylistUndo.RegisterCreatedObjectUndo(go, "Add playlist row");
            foreach (var click in go.GetComponentsInChildren<PlaylistButton>(true))
            {
                click.view = setup.view; click.index = index;
                PlaylistConnections.Save(click);
                var button = click.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                UnityEventTools.AddStringPersistentListener(button.onClick, UdonSharpEditorUtility.GetBackingUdonBehaviour(click).SendCustomEvent, "_Click");
                PlaylistConnections.Save(button);
            }
            return go.GetComponent<Image>();
        }

        // Runtime rotation assumes the rows are contiguous and in pool order after the top spacer.
        static void Order(PlaylistView view, List<Image> keep)
        {
            if (view.videoTopSpacer == null) return;
            for (int i = 0; i < keep.Count; i++)
            {
                int index = view.videoTopSpacer.transform.GetSiblingIndex() + 1 + i;
                if (keep[i].transform.GetSiblingIndex() == index) continue;
                PlaylistUndo.RecordObject(keep[i].transform, "Order playlist rows");
                keep[i].transform.SetSiblingIndex(index);
                PlaylistConnections.Save(keep[i].transform);
            }
        }

        // Edit-time look: the rows show the first entries of the selected tab. Runtime rebinds them.
        static void Preview(PlaylistView view, List<Image> keep)
        {
            int tab = view.tabImages == null ? -1 : System.Array.FindIndex(view.tabImages, image => image != null && image.color == view.selectedColor);
            if (tab < 0) tab = 0;
            var entries = new List<int>();
            for (int i = 0; i < (view.videoTabs?.Length ?? 0) && i < (view.titles?.Length ?? 0); i++) if (view.videoTabs[i] == tab) entries.Add(i);
            for (int i = 0; i < keep.Count; i++)
            {
                var row = keep[i];
                bool active = i < entries.Count;
                if (row.gameObject.activeSelf != active)
                {
                    PlaylistUndo.RecordObject(row.gameObject, "Update playlist row visibility");
                    row.gameObject.SetActive(active); PlaylistConnections.Save(row.gameObject);
                }
                var label = row.GetComponentInChildren<Text>(true);
                string title = active ? view.titles[entries[i]] : "";
                if (label != null && label.text != title)
                {
                    PlaylistUndo.RecordObject(label, "Update playlist title");
                    label.text = title; PlaylistConnections.Save(label);
                }
            }
        }
    }
}
