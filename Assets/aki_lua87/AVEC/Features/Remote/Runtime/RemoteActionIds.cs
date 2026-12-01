namespace aki_lua87.CommonGestureRemote
{
    // Remote action IDs shared by GestureRemote, every RemoteTarget and the authoring enum
    // (RemoteAction). The values are persisted in GestureData assets and GestureRemote.actions,
    // so never renumber or reuse them; add new actions with new numbers only.
    public static class RemoteActionIds
    {
        public const int NextVideo = 1;
        public const int PreviousVideo = 2;
        public const int VolumeUp = 3;
        public const int VolumeDown = 4;
        public const int StopPlayback = 8;
        public const int TogglePlaybackMode = 9;
        public const int NextTab = 10;
        public const int PreviousTab = 11;
        public const int Pause = 12;
        public const int Resume = 13;
        public const int MuteToggle = 14;
        public const int CustomEvent = 15;
        public const int RepeatToggle = 16;
        public const int Restart = 17;
        public const int OrderedPlayback = 18;
        public const int RepeatOne = 19;
        public const int ShufflePlayback = 20;
        public const int PlaybackToggle = 21;
        public const int SummonToggle = 22;
        public const int SummonTablet = 23;
        public const int ToggleShuffle = 24;
        public const int ToggleRepeatOne = 25;
    }
}
