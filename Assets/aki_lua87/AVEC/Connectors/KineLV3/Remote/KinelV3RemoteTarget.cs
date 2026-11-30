using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using Kinel.VideoPlayer.V3.Udon.System;
using Kinel.VideoPlayer.V3.Udon.System.Sync;
using Kinel.VideoPlayer.V3.Udon.System.Component;

namespace aki_lua87.CommonGestureRemote
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class KinelV3RemoteTarget : RemoteTarget
    {
        public KinelPlayerController player;
        public KinelVariableSyncer syncer;
        public KinelAudioManager audioManager;
        public override bool _Ready() { return player != null && player.gameObject.activeInHierarchy && syncer != null && audioManager != null && player.NowSelectedMediaModule != null; }
        public override float _GetVolume() { return audioManager == null ? 0f : audioManager.MasterVolume; }
        public override bool _GetMute() { return audioManager != null && audioManager.Mute; }
        public override void _SetVolume(float value) { if (!NetworkCalling.InNetworkCall && audioManager != null) audioManager.MasterVolume = Mathf.Clamp01(value); }
        public override void _SetMute(bool value) { if (!NetworkCalling.InNetworkCall && audioManager != null) audioManager.Mute = value; }
        public override int _Playback(int action)
        {
            if (NetworkCalling.InNetworkCall || !_Ready() || !Utilities.IsValid(Networking.LocalPlayer)) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.PlaybackToggle) action = player.IsPaused() ? RemoteActionIds.Resume : RemoteActionIds.Pause;
            if (action != RemoteActionIds.StopPlayback && action != RemoteActionIds.Pause && action != RemoteActionIds.Resume && action != RemoteActionIds.RepeatToggle && action != RemoteActionIds.Restart && action != RemoteActionIds.RepeatOne) return RemoteResult.Unsupported;
            if ((action == RemoteActionIds.Pause || action == RemoteActionIds.Resume || action == RemoteActionIds.Restart) && !player.IsPlaying() && !player.IsPaused()) return RemoteResult.NoTarget;
            if (action == RemoteActionIds.Restart) {
                float duration = player.GetDuration();
                if (duration <= 0f || float.IsInfinity(duration) || float.IsNaN(duration)) return RemoteResult.NoTarget;
            }
            if (player.IsLock && !player.CanOperate(Networking.LocalPlayer)) return RemoteResult.Denied;
            syncer.RequestOwnershipForUserAction();
            if (!Networking.IsOwner(syncer.gameObject)) return RemoteResult.Denied;
            if (action == RemoteActionIds.RepeatToggle || action == RemoteActionIds.RepeatOne) player.SetLoopMode(action == RemoteActionIds.RepeatOne || player.LoopMode != LoopMode.Single ? LoopMode.Single : LoopMode.None);
            else if (action == RemoteActionIds.Restart) { player.SetTime(0f); player.OnKinelSeek(0f); if (player.IsPaused()) player.NowSelectedMediaModule.Play(); }
            else if (action == RemoteActionIds.StopPlayback) { player.ResetMedia(); player.OnKinelMediaReset(); }
            else if (action == RemoteActionIds.Pause) { if (!player.IsPaused()) player.NowSelectedMediaModule.Pause(); }
            else if (!player.IsPlaying() || player.IsPaused()) player.NowSelectedMediaModule.Play();
            return RemoteResult.Ok;
        }
    }
}
