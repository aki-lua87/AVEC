using UdonSharp;
using VRC.SDK3.UdonNetworkCalling;
using aki_lua87.CommonGestureRemote;

namespace aki_lua87.AVEC.SimpleScreen
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class SimpleScreenRemoteTarget : RemoteTarget
    {
        public SimpleScreenPlayer player;
        public override bool _Ready() { return player != null && player._Available(); }
        public override float _GetVolume() { return player == null ? -1f : player._Volume(); }
        public override void _SetVolume(float value) { if (!NetworkCalling.InNetworkCall && player != null) player._SetVolume(value); }
        public override bool _GetMute() { return player != null && player._Muted(); }
        public override void _SetMute(bool value) { if (!NetworkCalling.InNetworkCall && player != null) player._SetMute(value); }
        public override int _Playback(int action)
        {
            if (NetworkCalling.InNetworkCall || !_Ready()) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.PlaybackToggle) action = player._Playing() ? RemoteActionIds.Pause : RemoteActionIds.Resume;
            if (action == RemoteActionIds.StopPlayback) return player._Stop();
            if (action == RemoteActionIds.Pause || action == RemoteActionIds.Resume) return player._Pause(action == RemoteActionIds.Pause);
            if (action == RemoteActionIds.Restart) return player._Restart();
            if (action == RemoteActionIds.RepeatToggle || action == RemoteActionIds.RepeatOne) return player._SetRepeat(action == RemoteActionIds.RepeatOne || !player._Repeat());
            return RemoteResult.Unsupported;
        }
    }
}
