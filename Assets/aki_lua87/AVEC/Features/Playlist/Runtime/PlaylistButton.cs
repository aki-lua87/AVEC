using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace aki_lua87.CommonVideoPlaylist
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlaylistButton : UdonSharpBehaviour
    {
        public PlaylistView view;
        public int index;
        public bool isTab;
        public bool enqueue;
        public bool removeQueueSlot;
        public bool historySlot;
        public bool userSlot;
        private Button button;

        // Animation events mirror the native Button tint without taking over click or drag handling.
        public void _PointerPressed()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (view != null && view.videoScroll != null) view.videoScroll.StopMovement();
            SetTint(2);
        }
        public void _PointerNormal() { SetTint(0); }
        public void _PointerHighlighted() { SetTint(1); }
        public void _PointerSelected() { SetTint(3); }
        public void _PointerDisabled() { SetTint(4); }
        private void SetTint(int state)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (button == null) button = GetComponent<Button>();
            if (button == null || button.targetGraphic == null) return;
            var colors = button.colors;
            Color tint = state == 2 ? colors.pressedColor : state == 1 ? colors.highlightedColor :
                state == 3 ? colors.selectedColor : state == 4 ? colors.disabledColor : colors.normalColor;
            button.targetGraphic.CrossFadeColor(tint * colors.colorMultiplier, colors.fadeDuration, true, true);
        }
        public void _Click()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || view == null) return;
            if (userSlot) view._ClickUserSlot(index);
            else if (historySlot) view._PlayHistorySlot(index);
            else if (enqueue) view._EnqueueVideo(index);
            else if (removeQueueSlot) view._RemoveQueueSlot(index);
            else if (isTab) view._SelectTab(index);
            else view._SelectVideo(index);
        }
    }
}
