using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.UdonNetworkCalling;

namespace aki_lua87.CommonGestureRemote
{
    // Overlaps PlaylistAdapter (volume, mute, playback) on purpose: the Remote package works without
    // the Playlist package, and both are separate serialized components in existing scenes.
    // Keep the conventions aligned: _GetVolume returns -1 when the volume cannot be read.
    // Targets keep their NetworkCalling.InNetworkCall guards even on "_" methods so that a call
    // chain started by a network event never operates the player (see PlaylistAdapter).
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public abstract class RemoteTarget : UdonSharpBehaviour
    {
        // Retained serialized output references for existing connectors.
        public Renderer[] screens = new Renderer[0];
        public Graphic[] screenGraphics = new Graphic[0];
        public virtual bool _CanStep() { return false; }
        public virtual int _StepNative(int direction) { return RemoteResult.NoTarget; }
        public virtual bool _Ready() { return false; }
        public virtual float _GetVolume() { return -1f; }
        public virtual void _SetVolume(float value) { }
        public virtual bool _GetMute() { return false; }
        public virtual void _SetMute(bool value) { }
        public virtual int _Playback(int action) { return RemoteResult.Unsupported; }
        // Optional bridge implemented by the Playlist extension, preserving package independence.
        public virtual void _NotifyPlayerStateChanged() { }
        public virtual int _Execute(int action, float amount)
        {
            if (NetworkCalling.InNetworkCall || !_Ready()) return RemoteResult.Unavailable;
            if (action == RemoteActionIds.VolumeUp || action == RemoteActionIds.VolumeDown || action == RemoteActionIds.MuteToggle)
            {
                if (action == RemoteActionIds.MuteToggle) _SetMute(!_GetMute());
                else
                {
                    // -1 means the volume cannot be read; do not step from an unknown value.
                    float volume = _GetVolume();
                    if (volume < 0f) return RemoteResult.Unavailable;
                    _SetVolume(Mathf.Clamp01(volume + (action == RemoteActionIds.VolumeUp ? amount : -amount)));
                }
                return RemoteResult.Ok;
            }
            return _Playback(action);
        }
    }
}
