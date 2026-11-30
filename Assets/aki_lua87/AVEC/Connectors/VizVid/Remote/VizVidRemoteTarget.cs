using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using JLChnToZ.VRC.VVMW;

namespace aki_lua87.CommonGestureRemote
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class VizVidRemoteTarget : RemoteTarget
    {
        public FrontendHandler player;
        public override bool _CanStep() { return player != null && player.PlayListUrls != null && player.PlayListUrls.Length > 0; }
        public override int _StepNative(int direction)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !_CanStep()) return RemoteResult.NoTarget;
            if (player.Locked) return RemoteResult.Denied;
            int list = player.PlayListIndex; if (list <= 0) list = 1;
            int[] offsets = player.PlayListUrlOffsets;
            if (offsets == null || list > offsets.Length) return RemoteResult.NoTarget;
            int start = offsets[list - 1];
            int end = list < offsets.Length ? offsets[list] : player.PlayListUrls.Length;
            int count = end - start; if (count <= 0) return RemoteResult.NoTarget;
            int current = player.CurrentPlayingIndex;
            int next = current < 0 ? (direction < 0 ? count - 1 : 0) : (current + (direction < 0 ? -1 : 1) + count) % count;
            player.PlayAt(list, next, false); return RemoteResult.Ok;
        }
        public override bool _Ready() { return player != null && player.gameObject.activeInHierarchy && player.core != null; }
        public override float _GetVolume() { return player == null || player.core == null ? 0f : player.core.Volume; }
        public override void _SetVolume(float value) { if (!NetworkCalling.InNetworkCall && player != null && player.core != null) player.core.Volume = value; }
        public override bool _GetMute() { return player != null && player.core != null && player.core.Muted; }
        public override void _SetMute(bool value) { if (!NetworkCalling.InNetworkCall && player != null && player.core != null) player.core.Muted = value; }
        public override int _Playback(int action)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.PlaybackToggle) action = player.core.IsPlaying ? RemoteActionIds.Pause : RemoteActionIds.Resume;
            if (action != RemoteActionIds.StopPlayback && action != RemoteActionIds.Pause && action != RemoteActionIds.Resume && action != RemoteActionIds.RepeatToggle && action != RemoteActionIds.Restart && action != RemoteActionIds.RepeatOne) return RemoteResult.Unsupported;
            if ((action == RemoteActionIds.Pause || action == RemoteActionIds.Resume || action == RemoteActionIds.Restart) && !player.core.IsReady) return RemoteResult.NoTarget;
            if (action == RemoteActionIds.Restart && (player.core.Duration <= 0f || float.IsInfinity(player.core.Duration) || float.IsNaN(player.core.Duration))) return RemoteResult.NoTarget;
            if (player.Locked) return RemoteResult.Denied;
            if (action == RemoteActionIds.RepeatToggle || action == RemoteActionIds.RepeatOne) {
                bool repeat = action == RemoteActionIds.RepeatOne || !player.RepeatOne;
                player.RepeatAll = false; player.Shuffle = false; player.RepeatOne = repeat; player.core.Loop = repeat;
            }
            else if (action == RemoteActionIds.Restart) { player.core.Progress = 0f; player._Play(); }
            else if (action == RemoteActionIds.StopPlayback) player._Stop();
            else if (action == RemoteActionIds.Pause) player._Pause();
            else player._Play();
            return RemoteResult.Ok;
        }
    }
}
