using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using HoshinoLabs.IwaSync3.Udon;

namespace aki_lua87.CommonGestureRemote
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class IwaSyncRemoteTarget : RemoteTarget
    {
        public VideoCore player;
        public HoshinoLabs.IwaSync3.Udon.Playlist nativePlaylist;
        // Native public UI sender protocol: the clicked row temporarily disables its Button.
        [UnityEngine.HideInInspector] public UnityEngine.UI.Button[] nativeButtons = new UnityEngine.UI.Button[0];
        [UnityEngine.HideInInspector] public VRCUrl[] nativeUrls = new VRCUrl[0];
        public override bool _CanStep() { return nativePlaylist != null && nativeUrls.Length > 0 && nativeButtons.Length == nativeUrls.Length; }
        public override int _StepNative(int direction)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !_CanStep() || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.NoTarget;
            if (player.locked && !Networking.IsMaster && !(player.isAllowInstanceOwner && Networking.LocalPlayer.isInstanceOwner)) return RemoteResult.Denied;
            int current = -1;
            for (int i = 0; i < nativeUrls.Length; i++) if (!VRCUrl.IsNullOrEmpty(player.url) && !VRCUrl.IsNullOrEmpty(nativeUrls[i]) && nativeUrls[i].Get() == player.url.Get()) { current = i; break; }
            int next = current < 0 ? (direction < 0 ? nativeUrls.Length - 1 : 0) : (current + (direction < 0 ? -1 : 1) + nativeUrls.Length) % nativeUrls.Length;
            if (nativeButtons[next] == null) return RemoteResult.NoTarget;
            for (int i = 0; i < nativeButtons.Length; i++) if (nativeButtons[i] != null && !nativeButtons[i].enabled) return RemoteResult.NoTarget;
            nativeButtons[next].enabled = false; nativePlaylist.OnButtonClicked(); nativeButtons[next].enabled = true;
            return RemoteResult.Ok;
        }
        public override bool _Ready() { return player != null && player.gameObject.activeInHierarchy; }
        public override float _GetVolume() { return player == null ? 0f : UnityEngine.Mathf.InverseLerp(player.minVolume, player.maxVolume, player.volume); }
        public override void _SetVolume(float value) { if (!NetworkCalling.InNetworkCall && player != null) player.volume = UnityEngine.Mathf.Lerp(player.minVolume, player.maxVolume, UnityEngine.Mathf.Clamp01(value)); }
        public override bool _GetMute() { return player != null && player.muted; }
        public override void _SetMute(bool value) { if (!NetworkCalling.InNetworkCall && player != null) player.muted = value; }
        public override int _Playback(int action)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.PlaybackToggle) action = player.paused ? RemoteActionIds.Resume : RemoteActionIds.Pause;
            if (action != RemoteActionIds.StopPlayback && action != RemoteActionIds.Pause && action != RemoteActionIds.Resume && action != RemoteActionIds.RepeatToggle && action != RemoteActionIds.Restart && action != RemoteActionIds.RepeatOne) return RemoteResult.Unsupported;
            if ((action == RemoteActionIds.Pause || action == RemoteActionIds.Resume || action == RemoteActionIds.Restart) && !player.isPlaying) return RemoteResult.NoTarget;
            if (action == RemoteActionIds.Restart && (player.isLive || player.duration <= 0f || !player.allowSeeking)) return RemoteResult.NoTarget;
            if (player.locked && !Networking.IsMaster && !(player.isAllowInstanceOwner && Networking.LocalPlayer.isInstanceOwner)) return RemoteResult.Denied;
            player.TakeOwnership();
            if (!Networking.IsOwner(player.gameObject)) return RemoteResult.Denied;
            if (action == RemoteActionIds.RepeatToggle || action == RemoteActionIds.RepeatOne) player.loop = action == RemoteActionIds.RepeatOne || !player.loop;
            else if (action == RemoteActionIds.Restart) { player.clockTime = Networking.GetServerTimeInMilliseconds(); player.time = 0f; player.Play(); }
            else if (action == RemoteActionIds.StopPlayback) player.Stop();
            else if (action == RemoteActionIds.Pause) player.Pause();
            else player.Play();
            player.RequestSerialization();
            return RemoteResult.Ok;
        }
    }
}
