using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using Yamadev.YamaStream;
using Yamadev.YamaStream.UI;

namespace aki_lua87.CommonGestureRemote
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class YamaPlayerRemoteTarget : RemoteTarget
    {
        public UIController player;
        public Controller controller;
        public override bool _CanStep() { return controller != null && controller.PlaylistCount > 0; }
        public override int _StepNative(int direction)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !_CanStep() || player == null || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.NoTarget;
            if (!player.InvokeBeforeEvent(direction < 0 ? "BeforeUserBackward" : "BeforeUserForward")) return RemoteResult.Denied;
            controller.TakeOwnership();
            if (!controller.IsLocal && !Networking.IsOwner(controller.gameObject)) return RemoteResult.Denied;
            if (controller.ActivePlaylist == null)
            {
                for (int i = 0; i < controller.Playlists.Length; i++) if (controller.Playlists[i] != null && controller.Playlists[i].TrackCount > 0)
                { controller.PlayTrack(controller.Playlists[i], direction < 0 ? controller.Playlists[i].TrackCount - 1 : 0); return RemoteResult.Ok; }
                return RemoteResult.NoTarget;
            }
            if (direction < 0) controller.Backward(); else controller.Forward(); return RemoteResult.Ok;
        }
        // Local audio does not depend on an open native UI or a loaded video handler.
        public override bool _Ready() { return controller != null && controller.gameObject.activeInHierarchy; }
        public override float _GetVolume() { return controller == null ? 0f : controller.Volume; }
        public override void _SetVolume(float value) { if (!NetworkCalling.InNetworkCall && controller != null) controller.Volume = value; }
        public override bool _GetMute() { return controller != null && controller.Mute; }
        public override void _SetMute(bool value) { if (!NetworkCalling.InNetworkCall && controller != null) controller.Mute = value; }
        private bool pendingVolume;
        private bool pendingMute;
        private float desiredVolume;
        private bool desiredMute;
        private bool audioRetryScheduled;
        public override int _Execute(int action, float amount)
        {
            if (NetworkCalling.InNetworkCall || !_Ready()) return RemoteResult.Unavailable;
            if (action != RemoteActionIds.VolumeUp && action != RemoteActionIds.VolumeDown && action != RemoteActionIds.MuteToggle) return _Playback(action);
            if (player != null && !player.InvokeBeforeEvent(action == RemoteActionIds.MuteToggle ? "BeforeUserChangeMute" : "BeforeUserChangeVolume")) return RemoteResult.Denied;
            // Capture the requested absolute value once. Reapplying after native Start
            // cannot toggle mute twice or accumulate an extra volume step.
            if (action == RemoteActionIds.MuteToggle) { desiredMute = pendingMute ? !desiredMute : !controller.Mute; pendingMute = true; controller.Mute = desiredMute; }
            else { desiredVolume = UnityEngine.Mathf.Clamp01((pendingVolume ? desiredVolume : controller.Volume) + (action == RemoteActionIds.VolumeUp ? amount : -amount)); pendingVolume = true; controller.Volume = desiredVolume; }
            if (!audioRetryScheduled) { audioRetryScheduled = true; SendCustomEventDelayedFrames(nameof(_FinishLocalAudio), 1); }
            return RemoteResult.Ok;
        }
        public void _FinishLocalAudio()
        {
            if (NetworkCalling.InNetworkCall) return;
            audioRetryScheduled = false;
            if (_Ready()) { if (pendingVolume && controller.Volume != desiredVolume) controller.Volume = desiredVolume; if (pendingMute && controller.Mute != desiredMute) controller.Mute = desiredMute; }
            pendingVolume = false; pendingMute = false;
        }
        public override int _Playback(int action)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || player == null || controller.Handler == null || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.PlaybackToggle) action = controller.IsPlaying ? RemoteActionIds.Pause : RemoteActionIds.Resume;
            if (action != RemoteActionIds.StopPlayback && action != RemoteActionIds.Pause && action != RemoteActionIds.Resume && action != RemoteActionIds.RepeatToggle && action != RemoteActionIds.Restart && action != RemoteActionIds.RepeatOne) return RemoteResult.Unsupported;
            if ((action == RemoteActionIds.Pause || action == RemoteActionIds.Resume || action == RemoteActionIds.Restart) && (controller.Stopped || controller.IsLoading)) return RemoteResult.NoTarget;
            if (action == RemoteActionIds.Restart && (controller.IsLive || controller.Duration <= 0)) return RemoteResult.NoTarget;
            if (!player.InvokeBeforeEvent(action == RemoteActionIds.StopPlayback ? "BeforeUserStopVideo" : action == RemoteActionIds.Pause ? "BeforeUserPauseVideo" : action == RemoteActionIds.Restart ? "BeforeUserSetTime" : "BeforeUserPlayTrack")) return RemoteResult.Denied;
            if (action == RemoteActionIds.Restart && !player.InvokeBeforeEvent("BeforeUserPlayTrack")) return RemoteResult.Denied;
            controller.TakeOwnership();
            if (!controller.IsLocal && !Networking.IsOwner(controller.gameObject)) return RemoteResult.Denied;
            if (action == RemoteActionIds.RepeatToggle || action == RemoteActionIds.RepeatOne) { controller.Repeat = 0; controller.Loop = action == RemoteActionIds.RepeatOne || !controller.Loop; }
            else if (action == RemoteActionIds.Restart) { controller.SetTime(0f); controller.Play(); }
            else if (action == RemoteActionIds.StopPlayback) controller.Stop();
            else if (action == RemoteActionIds.Pause) controller.Pause();
            else controller.Play();
            return RemoteResult.Ok;
        }
    }
}
