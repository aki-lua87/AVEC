using System;
using UnityEngine;

namespace aki_lua87.CommonGestureRemote
{
    // Values come from RemoteActionIds, which the Udon runtime uses; they are persisted in assets.
    public enum RemoteAction
    {
        NextVideo = RemoteActionIds.NextVideo, PreviousVideo = RemoteActionIds.PreviousVideo,
        VolumeUp = RemoteActionIds.VolumeUp, VolumeDown = RemoteActionIds.VolumeDown,
        StopPlayback = RemoteActionIds.StopPlayback, TogglePlaybackMode = RemoteActionIds.TogglePlaybackMode,
        NextTab = RemoteActionIds.NextTab, PreviousTab = RemoteActionIds.PreviousTab,
        Pause = RemoteActionIds.Pause, Resume = RemoteActionIds.Resume,
        MuteToggle = RemoteActionIds.MuteToggle, CustomEvent = RemoteActionIds.CustomEvent,
        RepeatToggle = RemoteActionIds.RepeatToggle, Restart = RemoteActionIds.Restart,
        OrderedPlayback = RemoteActionIds.OrderedPlayback, RepeatOne = RemoteActionIds.RepeatOne,
        ShufflePlayback = RemoteActionIds.ShufflePlayback, PlaybackToggle = RemoteActionIds.PlaybackToggle,
        SummonToggle = RemoteActionIds.SummonToggle, SummonTablet = RemoteActionIds.SummonTablet,
        ToggleShuffle = RemoteActionIds.ToggleShuffle, ToggleRepeatOne = RemoteActionIds.ToggleRepeatOne
    }
    [Serializable]
    public class GestureBinding
    {
        public string gesture;
        public string label;
        public RemoteAction action;
        public string customEvent;
    }
    [CreateAssetMenu(menuName = "AVEC/Remote/Gesture Data")]
    public class GestureData : ScriptableObject
    {
        public GestureBinding[] bindings = {
            new GestureBinding { gesture = "→←→", label = "次の動画", action = RemoteAction.NextVideo },
            new GestureBinding { gesture = "←→←", label = "前の動画", action = RemoteAction.PreviousVideo },
            new GestureBinding { gesture = "→↑", label = "音量を上げる", action = RemoteAction.VolumeUp },
            new GestureBinding { gesture = "→↓", label = "音量を下げる", action = RemoteAction.VolumeDown },
            new GestureBinding { gesture = "↓↑", label = "ミュート／解除", action = RemoteAction.MuteToggle },
            new GestureBinding { gesture = "↑↓", label = "一時停止／再生・再開", action = RemoteAction.PlaybackToggle },
            new GestureBinding { gesture = "←↓↑", label = "1動画リピート／順送り再生", action = RemoteAction.ToggleRepeatOne },
            new GestureBinding { gesture = "←↓←", label = "シャッフル／順送り再生", action = RemoteAction.ToggleShuffle },
            new GestureBinding { gesture = "↑←↓", label = "現在の動画を初めから再生", action = RemoteAction.Restart },
            new GestureBinding { gesture = "↑→↓", label = "呼び出し ON/OFF", action = RemoteAction.SummonToggle },
            new GestureBinding { gesture = "↓←↑", label = "登録オブジェクトを呼び出す", action = RemoteAction.SummonTablet }
        };
    }
}
