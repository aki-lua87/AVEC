namespace aki_lua87.CommonVideoPlaylist
{
    // Limits shared by the playlist and AVEC-SimpleScreen. Optional packages (connectors and
    // extensions) do not reference this class, so they keep compiling against older Core versions.
    public static class PlaylistLimits
    {
        // VRChat rate-limits URL loads to one per 5 seconds; the extra 0.1 s is a safety margin.
        public const float UrlLoadInterval = 5.1f;
        public const int MaxUrlLength = 2048;
        public const int MaxQueue = 32;
        public const int MaxHistory = 32;
        public const int MaxSavedUrls = 32;

        public static bool IsHttpUrl(string raw)
        {
            return raw.StartsWith("https://") || raw.StartsWith("http://");
        }
        // A URL a user may request: http(s) and within the length VRChat accepts.
        public static bool IsRequestableUrl(string raw)
        {
            return raw.Length <= MaxUrlLength && IsHttpUrl(raw);
        }
    }
}
