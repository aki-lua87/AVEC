using UdonSharp;
using VRC.SDK3.UdonNetworkCalling;
using aki_lua87.CommonVideoPlaylist;

namespace aki_lua87.CommonGestureRemote
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlaylistRemoteTarget : RemoteTarget
    {
        public PlaylistView view;
        public PlaylistTabletTouch tablet;
        public override bool _CanStep() { return _Ready() && view.urls != null && view.urls.Length > 0; }
        public override bool _Ready() { return view != null && view.adapter != null && view.adapter._Available(); }
        public override void _NotifyPlayerStateChanged()
        {
            if (!NetworkCalling.InNetworkCall && view != null && view.adapter != null) view.adapter._NotifyLocalStateChanged();
        }
        public override int _Execute(int action, float amount)
        {
            if (NetworkCalling.InNetworkCall) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.SummonTablet) return tablet == null ? RemoteResult.NoTarget : tablet._Summon();
            if (!_Ready()) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.NextVideo || action == RemoteActionIds.PreviousVideo)
                return view.adapter._StepVideo(view, action == RemoteActionIds.NextVideo ? 1 : -1);
            if (action == RemoteActionIds.TogglePlaybackMode) return view.adapter._TogglePlaybackMode(view, view._SelectedTab());
            if (action == RemoteActionIds.RepeatToggle) return view.adapter._ToggleRepeat();
            if (action == RemoteActionIds.ToggleRepeatOne)
                return view.adapter._SetPlaybackMode(view, view.adapter._IsRepeatMode() ? 0 : 2);
            if (action == RemoteActionIds.ToggleShuffle)
            {
                bool shuffling = !view.adapter._IsRepeatMode() && view.adapter._IsRandomMode(view, view._SelectedTab());
                return view.adapter._SetPlaybackMode(view, shuffling ? 0 : 1);
            }
            if (action == RemoteActionIds.OrderedPlayback || action == RemoteActionIds.RepeatOne || action == RemoteActionIds.ShufflePlayback)
                return view.adapter._SetPlaybackMode(view, action == RemoteActionIds.OrderedPlayback ? 0 : action == RemoteActionIds.ShufflePlayback ? 1 : 2);
            if (action == RemoteActionIds.NextTab || action == RemoteActionIds.PreviousTab)
                return view._StepTab(action == RemoteActionIds.NextTab ? 1 : -1);
            return RemoteResult.Unsupported;
        }
    }
}
