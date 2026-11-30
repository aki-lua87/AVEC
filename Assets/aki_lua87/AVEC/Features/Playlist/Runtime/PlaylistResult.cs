namespace aki_lua87.CommonVideoPlaylist
{
    // Result codes returned by PlaylistAdapter, PlaylistView, PlaylistUserData and player adapters.
    // Never renumber: custom adapters return these values. Unavailable through NoTarget and Busy
    // must stay equal to RemoteResult because PlaylistRemoteTarget forwards them to GestureRemote.
    public static class PlaylistResult
    {
        public const int Unavailable = 0;
        public const int Ok = 1;
        public const int Denied = 2;
        public const int Invalid = 3;
        public const int NoTarget = 4;
        public const int Full = 5;
        public const int Restoring = 6;
        public const int Busy = 7;
        public const int Duplicate = 8;
        public const int StorageFull = 9;
    }
}
