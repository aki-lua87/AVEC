namespace aki_lua87.CommonGestureRemote
{
    // Result codes returned by RemoteTarget implementations and shown by GestureRemote.
    // Never renumber: custom targets return these values. Unavailable through NoTarget and Busy
    // must stay equal to PlaylistResult because PlaylistRemoteTarget forwards playlist results.
    public static class RemoteResult
    {
        public const int Unavailable = 0;
        public const int Ok = 1;
        public const int Denied = 2;
        public const int Invalid = 3;
        public const int NoTarget = 4;
        public const int Unsupported = 5;
        // Not returned by the built-in targets; kept for custom targets.
        public const int PlayerOff = 6;
        public const int Busy = 7;
    }
}
