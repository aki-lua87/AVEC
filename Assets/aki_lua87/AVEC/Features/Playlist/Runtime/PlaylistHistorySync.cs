using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;
using VRC.SDK3.UdonNetworkCalling;

namespace aki_lua87.CommonVideoPlaylist
{
    // Shared playback history, synced separately from PlaylistAdapter so that cursor, mode and
    // queue changes do not resend the whole history. Lives on a child GameObject of the adapter:
    // adding a synced behaviour to an object whose network ID is already recorded in the scene
    // descriptor makes the SDK refuse the upload (IncompatibleTypes), while a new object just gets
    // a new ID. Only the adapter's owner writes it, taking ownership of this object first.
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class PlaylistHistorySync : UdonSharpBehaviour
    {
        public PlaylistAdapter adapter;
        [UdonSynced] private VRCUrl[] syncedUrls = new VRCUrl[0];
        [UdonSynced] private string[] syncedTitles = new string[0];
        // "" means the copy URL equals the playback URL.
        [UdonSynced] private string[] syncedCopyUrls = new string[0];
        [UdonSynced] private string[] syncedSubmitters = new string[0];
        // Adapter revision when the newest entry was recorded; prevents a new owner from recording it again.
        [UdonSynced] private int syncedRevision = -1;
        private const int MaxRetries = 5;
        private int failures;
        private bool retryScheduled;

        public void _Send(VRCUrl[] urls, string[] titles, string[] copyUrls, string[] submitters, int revision)
        {
            if (NetworkCalling.InNetworkCall) return;
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return;
            // SetOwner is locally immediate; the adapter's owner is the only writer.
            if (!Networking.IsOwner(gameObject)) Networking.SetOwner(player, gameObject);
            if (!Networking.IsOwner(gameObject)) return;
            syncedUrls = (VRCUrl[])urls.Clone(); syncedTitles = (string[])titles.Clone();
            syncedCopyUrls = (string[])copyUrls.Clone(); syncedSubmitters = (string[])submitters.Clone();
            syncedRevision = revision;
            RequestSerialization();
        }
        public override void OnDeserialization()
        {
            if (adapter != null) adapter._ApplySyncedHistory(syncedUrls, syncedTitles, syncedCopyUrls, syncedSubmitters, syncedRevision);
        }
        public override void OnPostSerialization(SerializationResult result)
        {
            if (result.success) { failures = 0; return; }
            if (!Networking.IsOwner(gameObject)) return;
            failures++;
            Debug.LogWarning("[CVP] Playlist history sync failed (" + result.byteCount + " bytes, attempt " + failures + ").", this);
            if (failures > MaxRetries || retryScheduled) return;
            retryScheduled = true;
            SendCustomEventDelayedSeconds(nameof(_RetrySend), 2f);
        }
        public void _RetrySend()
        {
            if (NetworkCalling.InNetworkCall) return;
            retryScheduled = false;
            // A later successful send already delivered the current history.
            if (failures == 0 || adapter == null) return;
            // Repeated failures are most likely size related: drop the older half.
            adapter._ResendHistory(failures >= 2);
        }
    }
}
