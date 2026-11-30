using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using Kinel.VideoPlayer.Udon;
using Kinel.VideoPlayer.Udon.Module;

namespace aki_lua87.CommonGestureRemote
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class KinelRemoteTarget : RemoteTarget
    {
        public KinelVideoPlayer player;
        public Kinel.VideoPlayer.Udon.Playlist.KinelPlaylist nativePlaylist;
        [HideInInspector] public int nativeVideoCount; // Editor-read native playlist size.
        public override bool _CanStep() { return nativePlaylist != null && nativeVideoCount > 0; }
        public override int _StepNative(int direction)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !_CanStep()) return RemoteResult.NoTarget;
            if (player.IsLock && !Networking.IsMaster) return RemoteResult.Denied;
            if (!Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.Unavailable;
            int index = nativePlaylist.NowPlayingFlag ? nativePlaylist.NowPlaylingItemIndex : -1;
            int next = index < 0 ? (direction < 0 ? nativeVideoCount - 1 : 0) : (index + (direction < 0 ? -1 : 1) + nativeVideoCount) % nativeVideoCount;
            nativePlaylist.PlayVideo(next); return RemoteResult.Ok;
        }
        // KineL's own volume UI writes AudioSource.volume with UnityEvents.
        public AudioSource[] audioSources = new AudioSource[0];
        public Slider[] volumeSliders = new Slider[0];
        public AudioModule[] muteModules = new AudioModule[0];
        public override bool _Ready() { return player != null && player.gameObject.activeInHierarchy && player.GetVideoPlayerController() != null && audioSources.Length > 0; }
        public override float _GetVolume()
        {
            // First assigned source; -1 when none is available.
            for (int i = 0; i < audioSources.Length; i++) if (audioSources[i] != null) return audioSources[i].volume;
            return -1f;
        }
        public override void _SetVolume(float value)
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            for (int i = 0; i < audioSources.Length; i++) if (audioSources[i] != null) audioSources[i].volume = value;
            for (int i = 0; i < volumeSliders.Length; i++) if (volumeSliders[i] != null) volumeSliders[i].SetValueWithoutNotify(value);
        }
        public override bool _GetMute() { return audioSources.Length > 0 && audioSources[0] != null && audioSources[0].mute; }
        public override void _SetMute(bool value)
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            // Keep the native module's private toggle state and its icons coherent.
            for (int i = 0; i < muteModules.Length; i++)
            {
                AudioModule module = muteModules[i];
                if (module == null) continue;
                object current = module.GetProgramVariable("mute");
                if (current != null && (bool)current != value) module.ToggleMute();
            }
            for (int i = 0; i < audioSources.Length; i++) if (audioSources[i] != null) audioSources[i].mute = value;
        }
        public override int _Playback(int action)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.PlaybackToggle) action = player.IsPause ? RemoteActionIds.Resume : RemoteActionIds.Pause;
            if (action != RemoteActionIds.StopPlayback && action != RemoteActionIds.Pause && action != RemoteActionIds.Resume && action != RemoteActionIds.RepeatToggle && action != RemoteActionIds.Restart && action != RemoteActionIds.RepeatOne) return RemoteResult.Unsupported;
            if ((action == RemoteActionIds.Pause || action == RemoteActionIds.Resume || action == RemoteActionIds.Restart) && !player.IsPlaying && !player.IsPause) return RemoteResult.NoTarget;
            if (action == RemoteActionIds.Restart) {
                float duration = player.GetVideoPlayerController().GetCurrentVideoPlayer().GetDuration();
                if (duration <= 0 || float.IsInfinity(duration) || float.IsNaN(duration)) return RemoteResult.NoTarget;
            }
            if (player.IsLock && !Networking.IsMaster) return RemoteResult.Denied;
            // KineL.Play resets the clock when called during playback.
            if ((action == RemoteActionIds.Resume && player.IsPlaying) || (action == RemoteActionIds.Pause && player.IsPause)) return RemoteResult.Ok;
            player.TakeOwnership();
            if (!Networking.IsOwner(player.gameObject)) return RemoteResult.Denied;
            if (action == RemoteActionIds.RepeatToggle || action == RemoteActionIds.RepeatOne) { player.Loop = action == RemoteActionIds.RepeatOne || !player.Loop; player.RequestSerialization(); }
            else if (action == RemoteActionIds.Restart) { player.SetVideoTime(0f); player.Play(); }
            else if (action == RemoteActionIds.StopPlayback) player.ResetGlobal();
            else if (action == RemoteActionIds.Pause) player.Pause();
            else player.Play();
            return RemoteResult.Ok;
        }
    }
}
