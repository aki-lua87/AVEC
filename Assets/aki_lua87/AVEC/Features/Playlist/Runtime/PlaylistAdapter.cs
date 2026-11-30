using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common;

namespace aki_lua87.CommonVideoPlaylist
{
    // One adapter per native player, on the SAME GameObject as its playback authority.
    // Only the sequence cursor and queue are synced here; playback remains owned by the native player.
    //
    // NetworkCalling.InNetworkCall guards: keep them even on "_" methods, which cannot be network
    // events themselves. Native listener callbacks must use names chosen by the native player
    // (OnVideoEnd, AfterVideoEnded, OnKinelVideoEnd...), so anyone can call them as network events,
    // and they forward here. InNetworkCall stays true through that nested call, so these guards are
    // what drops spoofed calls. Trade-off: native callbacks raised inside the player's own network
    // events are dropped too (KineL V2 ResetLocal, VizVid LocalSync, KineL V3 AddTrack); the 0.5 s
    // state poll and the next start/end event recover from them.
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public abstract class PlaylistAdapter : UdonSharpBehaviour
    {
        // Persisted editor wiring; all UIs for this player share one cursor.
        [HideInInspector] public PlaylistView[] views = new PlaylistView[0];
        // Persisted editor wiring, on a child GameObject (see PlaylistHistorySync). Null in scenes that
        // have not been reconnected since it was added; history is then sent with the cursor as before.
        [HideInInspector] public PlaylistHistorySync historySync;
        // Runtime-only snapshot shared by all views. Native controls are sampled once per player.
        [System.NonSerialized] public bool localAvailable;
        [System.NonSerialized] public float localVolume = -1f;
        [System.NonSerialized] public bool localMuted;
        [System.NonSerialized] public bool localPlaying;
        [System.NonSerialized] public float localProgress = -1f;
        [System.NonSerialized] public VRCUrl localUrl = VRCUrl.Empty;
        [System.NonSerialized] public string localTitle = "";
        private bool localStateInitialized;
        private bool localMonitorScheduled;
        private bool localReady;
        private bool localRepeat;
        private GameObject[] localRemotes = new GameObject[0];
        private bool[] localRemoteEnabled = new bool[0];

        public void _EnsureLocalStateMonitor()
        {
            if (NetworkCalling.InNetworkCall) return;
            if (!localStateInitialized)
            {
                for (int v = 0; v < views.Length; v++)
                {
                    if (views[v] == null) continue;
                    var remotes = views[v].remoteObjects;
                    for (int r = 0; r < remotes.Length; r++)
                    {
                        if (remotes[r] == null || System.Array.IndexOf(localRemotes, remotes[r]) >= 0) continue;
                        int count = localRemotes.Length;
                        var expanded = new GameObject[count + 1];
                        System.Array.Copy(localRemotes, expanded, count);
                        expanded[count] = remotes[r]; localRemotes = expanded;
                    }
                }
                localRemoteEnabled = new bool[localRemotes.Length];
                SampleLocalState(true);
            }
            if (localMonitorScheduled) return;
            localMonitorScheduled = true;
            SendCustomEventDelayedSeconds(nameof(_PollLocalState), .5f);
        }
        public void _PollLocalState()
        {
            if (NetworkCalling.InNetworkCall) return;
            localMonitorScheduled = false;
            SampleLocalState(false);
            _EnsureLocalStateMonitor();
        }
        // Call after an AVEC operation; external/native operations use the single fallback poll.
        public void _NotifyLocalStateChanged()
        {
            if (NetworkCalling.InNetworkCall) return;
            _EnsureLocalStateMonitor();
            SampleLocalState(true);
        }
        public int _ChangeLocalVolume(float value)
        {
            if (NetworkCalling.InNetworkCall) return PlaylistResult.Unavailable;
            int result = _SetVolume(value);
            _NotifyLocalStateChanged();
            return result;
        }
        public int _ChangeLocalMute(bool value)
        {
            if (NetworkCalling.InNetworkCall) return PlaylistResult.Unavailable;
            int result = _SetMute(value);
            _NotifyLocalStateChanged();
            return result;
        }
        public int _ChangeLocalPlayback(bool pause)
        {
            if (NetworkCalling.InNetworkCall) return PlaylistResult.Unavailable;
            int result = _ControlPlayback(pause);
            _NotifyLocalStateChanged();
            return result;
        }
        private void SampleLocalState(bool refreshProgress)
        {
            bool available = _Available();
            float volume = available ? _GetVolume() : -1f;
            bool muted = available && _GetMute();
            bool playing = available && _IsPlaybackRunning();
            bool ready = available && _NativeReady();
            bool repeat = available && _GetNativeRepeat();
            VRCUrl url = available ? _CurrentUrl() : VRCUrl.Empty;
            string raw = VRCUrl.IsNullOrEmpty(url) ? "" : url.Get();
            string previous = VRCUrl.IsNullOrEmpty(localUrl) ? "" : localUrl.Get();
            bool matchesPlaylist = available && MatchesCurrent();
            string title = ResolveLocalTitle(raw, matchesPlaylist);
            bool playbackChanged = !localStateInitialized || available != localAvailable || playing != localPlaying || ready != localReady || raw != previous;
            bool controlsChanged = playbackChanged || title != localTitle || volume != localVolume || muted != localMuted || repeat != localRepeat;
            bool remotesChanged = !localStateInitialized;
            for (int i = 0; i < localRemotes.Length; i++)
            {
                bool enabled = localRemotes[i] != null && localRemotes[i].activeSelf;
                if (localRemoteEnabled[i] != enabled) remotesChanged = true;
                localRemoteEnabled[i] = enabled;
            }
            float progress = localProgress;
            // Paused/stopped playback has no periodic time query. Transitions and explicit events refresh once.
            if (playing || playbackChanged || refreshProgress) progress = available ? _GetProgress() : -1f;
            bool progressChanged = playbackChanged || progress != localProgress;
            localAvailable = available; localVolume = volume; localMuted = muted;
            localPlaying = playing; localReady = ready; localRepeat = repeat;
            localUrl = url; localTitle = title; localProgress = progress; localStateInitialized = true;
            ApplyNativeTitle(matchesPlaylist ? queuePlayingTitle : "");
            for (int i = 0; i < views.Length; i++)
            {
                var view = views[i];
                if (view == null || !view.gameObject.activeInHierarchy || !view.enabled) continue;
                if (controlsChanged) view._RefreshVolume();
                else if (remotesChanged) view._RefreshRemoteToggle();
                if (progressChanged) view._RefreshProgress();
            }
        }
        // Native UI bridges use the synchronized current entry, including when metadata arrives after Start.
        protected virtual void ApplyNativeTitle(string title) { }
        private string ResolveLocalTitle(string url, bool matchesPlaylist)
        {
            if (string.IsNullOrEmpty(url)) return "";
            if (matchesPlaylist && !string.IsNullOrEmpty(queuePlayingTitle)) return queuePlayingTitle;
            for (int i = 0; i < historyUrls.Length; i++)
                if (!VRCUrl.IsNullOrEmpty(historyUrls[i]) && historyUrls[i].Get() == url && !string.IsNullOrEmpty(historyTitles[i]))
                    return historyTitles[i];
            return url;
        }
        [UdonSynced] private int syncedView = -1;
        [UdonSynced] private int syncedVideo = -1;
        [UdonSynced] private int syncedRevision;
        [UdonSynced] private int syncedRandomSeed;
        [UdonSynced] private int syncedSequenceStart = -1;
        [UdonSynced] private int syncedModeOverride = -1;
        private int modeOverride = -1; // -1: authored default; 0: ordered; 1: random; 2: repeat one
        private int randomSeed;
        private int sequenceStart = -1;
        private int cursorView = -1;
        private int cursorVideo = -1;
        private int revision;
        private bool armed;
        private bool requesting;
        private bool endPending;
        private int pendingRevision;
        private int stopRevision;
        private bool stopDuringEnd;
        private float lastLoadTime = -10f;
        // FIFO keeps source indices for playback, and captures titles at submission for all clients.
        [UdonSynced] private int[] syncedQueueViews = new int[0];
        [UdonSynced] private int[] syncedQueueVideos = new int[0];
        [UdonSynced] private bool syncedQueueOnly;
        private int[] queueViews = new int[0];
        private int[] queueVideos = new int[0];
        private bool queueOnly;
        [UdonSynced] private string[] syncedQueueTitles = new string[0];
        private string[] queueTitles = new string[0];
        [UdonSynced] private VRCUrl[] syncedQueueUrls = new VRCUrl[0];
        [UdonSynced] private VRCUrl syncedQueuePlayingUrl = new VRCUrl("");
        private VRCUrl[] queueUrls = new VRCUrl[0];
        [UdonSynced] private string[] syncedQueueSubmitters = new string[0];
        private string[] queueSubmitters = new string[0];
        // Capture at submission, rather than attributing automatic playback to the current owner.
        [UdonSynced] private string syncedPlayingSubmitter = "";
        private string playingSubmitter = "";
        private VRCUrl queuePlayingUrl = new VRCUrl("");
        [UdonSynced] private string syncedQueuePlayingTitle = "";
        private string queuePlayingTitle = "";
        private VRCUrl endedUrl;
        private float endedAt;
        [UdonSynced] private bool syncedQueueActive;
        private bool queueActive;
        [UdonSynced] private bool syncedQueueAdvanceRequested;
        private bool queueAdvanceRequested;
        private bool queueAdvanceScheduled;
        public bool _QueueAdvancePending() { return queueAdvanceRequested; }
        // Bounded shared history, newest first; playback position stays native/local.
        [UdonSynced] private VRCUrl[] syncedHistoryUrls = new VRCUrl[0];
        [UdonSynced] private string[] syncedHistoryTitles = new string[0];
        private VRCUrl[] historyUrls = new VRCUrl[0];
        private string[] historyTitles = new string[0];
        [UdonSynced] private string[] syncedHistoryCopyUrls = new string[0];
        private string[] historyCopyUrls = new string[0];
        [UdonSynced] private string[] syncedHistorySubmitters = new string[0];
        private string[] historySubmitters = new string[0];
        private VRCUrl lastHistoryUrl = new VRCUrl("");
        private int lastHistoryRevision = -1;
        [UdonSynced] private int previousMode;
        // Every commit sends the whole queue and history, so stored titles are bounded
        // (same limit as the saved list) and failed sends are retried.
        private const int MaxTitleLength = 256;
        private const int MaxSerializationRetries = 5;
        private int serializationFailures;
        private bool serializationRetryScheduled;
        private string ClipTitle(string title)
        {
            return title != null && title.Length > MaxTitleLength ? title.Substring(0, MaxTitleLength) : title;
        }

        public virtual float _GetProgress() { return -1f; }
        public virtual void _SetNativeMode(int mode) { }
        public virtual bool _GetNativeRepeat() { return false; }
        public bool _IsRepeatMode() { return _Available() && _GetNativeRepeat(); }
        public bool _QueueIsPlaying(int index) { return index == 0 && queueActive && MatchesCurrent(); }
        public bool _IsPlayingEntry(PlaylistView view, int index)
        {
            if (!_Available() || !_NativeReady()) return false;
            if (ActiveView() == view && cursorVideo == index && MatchesCurrent()) return true;
            VRCUrl current = _CurrentUrl();
            return ValidEntry(view, index) && !VRCUrl.IsNullOrEmpty(current) && current.Get() == view.urls[index].Get();
        }
        public int _HistoryCount() { return historyUrls.Length; }
        public VRCUrl _HistoryUrl(int index) { return index >= 0 && index < historyUrls.Length ? historyUrls[index] : VRCUrl.Empty; }
        public string _HistoryCopyUrl(int index)
        {
            if (index >= 0 && index < historyCopyUrls.Length && !string.IsNullOrEmpty(historyCopyUrls[index])) return historyCopyUrls[index];
            VRCUrl url = _HistoryUrl(index); return VRCUrl.IsNullOrEmpty(url) ? "" : url.Get();
        }
        private string CopyUrl(VRCUrl url)
        {
            if (VRCUrl.IsNullOrEmpty(url)) return "";
            for (int v = 0; v < views.Length; v++)
            {
                PlaylistView view = views[v]; if (view == null || view.resolvedUrls == null) continue;
                for (int i = 0; i < view.urls.Length && i < view.resolvedUrls.Length; i++)
                    if (!VRCUrl.IsNullOrEmpty(view.urls[i]) && view.urls[i].Get() == url.Get() && !string.IsNullOrEmpty(view.resolvedUrls[i])) return view.resolvedUrls[i];
            }
            return url.Get();
        }
        public string _HistoryTitle(int index) { return index >= 0 && index < historyTitles.Length ? historyTitles[index] : ""; }
        public string _HistoryDisplayTitle(int index)
        {
            return FormatSubmission(index >= 0 && index < historySubmitters.Length ? historySubmitters[index] : "", _HistoryTitle(index));
        }
        private string LocalSubmitter()
        {
            return Utilities.IsValid(Networking.LocalPlayer) ? Networking.LocalPlayer.displayName : "";
        }
        private string FormatSubmission(string submitter, string title)
        {
            // Names are plain text even on a rich-text-enabled Text component.
            string name = string.IsNullOrEmpty(submitter) ? "不明" : submitter.Replace("<", "＜").Replace(">", "＞");
            return "(" + name + ") " + title;
        }
        public int _PlayHistory(int index)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (index < 0 || index >= historyUrls.Length) return PlaylistResult.NoTarget;
            return _PlayUserUrl(historyUrls[index], historyTitles[index]);
        }
        public int _PlayUserUrl(VRCUrl url, string title)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (VRCUrl.IsNullOrEmpty(url)) return PlaylistResult.Invalid;
            string raw = url.Get();
            if (!PlaylistLimits.IsRequestableUrl(raw)) return PlaylistResult.Invalid;
            if (Time.realtimeSinceStartup - lastLoadTime < PlaylistLimits.UrlLoadInterval) return PlaylistResult.Busy;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            requesting = true;
            _SetNativeMode(modeOverride == 2 ? 2 : 0);
            if (string.IsNullOrEmpty(title)) title = raw;
            int result = _Request(url, title);
            requesting = false;
            if (result != PlaylistResult.Ok) return result;
            queueAdvanceRequested = false;
            FinishQueued();
            cursorView = -1; cursorVideo = -1; queueOnly = true;
            queuePlayingUrl = url; revision++; armed = false; endPending = false;
            queuePlayingTitle = ClipTitle(title);
            playingSubmitter = LocalSubmitter();
            CommitCursor(); return PlaylistResult.Ok;
        }
        private void RecordHistory()
        {
            if (!CanWrite() || !_NativeReady()) return;
            bool enabled = false;
            for (int i = 0; i < views.Length; i++) if (views[i] != null && views[i].enableHistory) enabled = true;
            if (!enabled) return;
            VRCUrl url = _CurrentUrl();
            if (VRCUrl.IsNullOrEmpty(url)) return;
            if (lastHistoryRevision == revision && !VRCUrl.IsNullOrEmpty(lastHistoryUrl) && lastHistoryUrl.Get() == url.Get()) return;
            lastHistoryRevision = revision; lastHistoryUrl = url;
            int length = Mathf.Min(PlaylistLimits.MaxHistory, historyUrls.Length + 1);
            var newUrls = new VRCUrl[length]; var newTitles = new string[length]; var newSubmitters = new string[length]; var newCopies = new string[length];
            for (int i = 1; i < length; i++) { newUrls[i] = historyUrls[i - 1]; newTitles[i] = historyTitles[i - 1]; newSubmitters[i] = historySubmitters[i - 1]; newCopies[i] = i - 1 < historyCopyUrls.Length ? historyCopyUrls[i - 1] : ""; }
            // An empty copy URL means "same as the playback URL" (see _HistoryCopyUrl); avoid sending it twice.
            string copy = CopyUrl(url);
            newUrls[0] = url; newCopies[0] = copy == url.Get() ? "" : copy;
            newTitles[0] = MatchesCurrent() && !string.IsNullOrEmpty(queuePlayingTitle) ? queuePlayingTitle : url.Get();
            if (string.IsNullOrEmpty(newTitles[0])) newTitles[0] = url.Get();
            newTitles[0] = ClipTitle(newTitles[0]);
            newSubmitters[0] = MatchesCurrent() ? playingSubmitter : "";
            historyUrls = newUrls; historyTitles = newTitles; historySubmitters = newSubmitters; historyCopyUrls = newCopies;
            CommitHistory();
        }
        private void CommitHistory()
        {
            if (!CanWrite()) return;
            if (historySync == null) { CommitCursor(); return; }
            if (!_IsLocalPlayback()) historySync._Send(historyUrls, historyTitles, historyCopyUrls, historySubmitters, lastHistoryRevision);
            for (int i = 0; i < views.Length; i++) if (views[i] != null) views[i]._RefreshHistory();
        }
        public void _ApplySyncedHistory(VRCUrl[] urls, string[] titles, string[] copyUrls, string[] submitters, int recordedRevision)
        {
            if (NetworkCalling.InNetworkCall || _IsLocalPlayback()) return;
            SetHistory(urls, titles, copyUrls, submitters);
            // Baseline received history so taking ownership doesn't add the current track twice.
            if (historyUrls.Length > 0) { lastHistoryUrl = historyUrls[0]; lastHistoryRevision = recordedRevision; }
            for (int i = 0; i < views.Length; i++) if (views[i] != null) views[i]._RefreshHistory();
        }
        public void _ResendHistory(bool trim)
        {
            if (NetworkCalling.InNetworkCall || !CanWrite()) return;
            if (trim && historyUrls.Length > 0) TrimHistory(historyUrls.Length / 2);
            CommitHistory();
        }
        private void SetHistory(VRCUrl[] urls, string[] titles, string[] copyUrls, string[] submitters)
        {
            historyCopyUrls = copyUrls == null ? new string[0] : (string[])copyUrls.Clone();
            historyUrls = urls == null ? new VRCUrl[0] : (VRCUrl[])urls.Clone();
            historyTitles = titles == null ? new string[0] : (string[])titles.Clone();
            historySubmitters = submitters == null ? new string[0] : (string[])submitters.Clone();
            if (historyUrls.Length != historyTitles.Length) { historyUrls = new VRCUrl[0]; historyTitles = new string[0]; }
            // Missing attribution must not discard otherwise valid queue/history entries.
            if (historyCopyUrls.Length != historyUrls.Length) historyCopyUrls = new string[historyUrls.Length];
            if (historySubmitters.Length != historyUrls.Length) historySubmitters = new string[historyUrls.Length];
        }
        private void FinishQueued()
        {
            if (queueActive && queueViews.Length > 0) RemoveQueued(0);
            queueActive = false;
        }

        // 0 unavailable, 1 submitted (possibly queued), 2 permission denied, 3 invalid URL.
        public abstract int _Request(VRCUrl url, string title);
        public abstract bool _Available();
        public abstract VRCUrl _CurrentUrl();
        public abstract bool _IsLocalPlayback();
        public abstract bool _NativeReady();
        public abstract bool _AcquireSequenceControl();
        // Optional native controls. Volume is local; playback uses native permissions.
        public virtual float _GetVolume() { return -1f; }
        public virtual int _SetVolume(float value) { return PlaylistResult.Unavailable; }
        public virtual int _ControlPlayback(bool stop) { return PlaylistResult.Unavailable; }
        public virtual bool _IsPlaybackRunning() { return false; }
        public virtual bool _GetMute() { return false; }
        public virtual int _SetMute(bool value) { return PlaylistResult.Unavailable; }
        public int _QueueCount() { return queueViews.Length; }
        public string _QueueDisplayTitle(int index)
        {
            return FormatSubmission(index >= 0 && index < queueSubmitters.Length ? queueSubmitters[index] : "", _QueueTitle(index));
        }
        private void AppendQueueTitle(string title)
        {
            var values = new string[queueTitles.Length + 1];
            System.Array.Copy(queueTitles, values, queueTitles.Length);
            values[values.Length - 1] = ClipTitle(title);
            queueTitles = values;
        }
        private void AppendQueueSubmitter()
        {
            var names = new string[queueSubmitters.Length + 1];
            System.Array.Copy(queueSubmitters, names, queueSubmitters.Length);
            names[names.Length - 1] = LocalSubmitter();
            queueSubmitters = names;
        }
        public string _QueueTitle(int index)
        {
            if (index < 0 || index >= queueViews.Length || index >= queueVideos.Length) return "";
            if (index < queueTitles.Length && !string.IsNullOrEmpty(queueTitles[index])) return queueTitles[index];
            return index < queueUrls.Length && !VRCUrl.IsNullOrEmpty(queueUrls[index]) ? queueUrls[index].Get() : "無効な動画";
        }
        public int _EnqueueFrom(PlaylistView view, int index)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            int source = System.Array.IndexOf(views, view);
            if (source < 0 || !ValidEntry(view, index)) return PlaylistResult.Invalid;
            if (queueViews.Length >= PlaylistLimits.MaxQueue) return PlaylistResult.Full;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            int length = queueViews.Length;
            var sources = new int[length + 1]; var videos = new int[length + 1];
            System.Array.Copy(queueViews, sources, length); System.Array.Copy(queueVideos, videos, length);
            sources[length] = source; videos[length] = index;
            queueViews = sources; queueVideos = videos;
            var inputs = new VRCUrl[length + 1];
            System.Array.Copy(queueUrls, inputs, length); inputs[length] = VRCUrl.Empty; queueUrls = inputs;
            AppendQueueSubmitter();
            AppendQueueTitle(string.IsNullOrEmpty(view.titles[index]) ? view.urls[index].Get() : view.titles[index]);
            CommitCursor();
            if (VRCUrl.IsNullOrEmpty(_CurrentUrl()) && !_NativeReady())
                SendCustomEventDelayedSeconds(nameof(_StartQueue), Mathf.Max(.1f, PlaylistLimits.UrlLoadInterval - (Time.realtimeSinceStartup - lastLoadTime)));
            return PlaylistResult.Ok;
        }
        public int _EnqueueUrl(VRCUrl url)
        {
            return _EnqueueTitledUrl(url, "");
        }
        public int _EnqueueTitledUrl(VRCUrl url, string title)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (VRCUrl.IsNullOrEmpty(url)) return PlaylistResult.Invalid;
            string raw = url.Get();
            if (!PlaylistLimits.IsRequestableUrl(raw)) return PlaylistResult.Invalid;
            if (queueViews.Length >= PlaylistLimits.MaxQueue) return PlaylistResult.Full;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            int length = queueViews.Length;
            var sources = new int[length + 1]; var videos = new int[length + 1]; var inputs = new VRCUrl[length + 1];
            System.Array.Copy(queueViews, sources, length); System.Array.Copy(queueVideos, videos, length); System.Array.Copy(queueUrls, inputs, length);
            sources[length] = -1; videos[length] = -1; inputs[length] = url;
            queueViews = sources; queueVideos = videos; queueUrls = inputs;
            AppendQueueSubmitter();
            AppendQueueTitle(string.IsNullOrEmpty(title) ? raw : title);
            CommitCursor();
            if (VRCUrl.IsNullOrEmpty(_CurrentUrl()) && !_NativeReady())
                SendCustomEventDelayedSeconds(nameof(_StartQueue), Mathf.Max(.1f, PlaylistLimits.UrlLoadInterval - (Time.realtimeSinceStartup - lastLoadTime)));
            return PlaylistResult.Ok;
        }
        public int _RemoveQueued(int index)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (index < 0 || index >= queueViews.Length) return PlaylistResult.Invalid;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            if (index == 0 && queueActive)
            {
                if (queueViews.Length > 1 && Time.realtimeSinceStartup - lastLoadTime < PlaylistLimits.UrlLoadInterval)
                {
                    int paused = _ControlPlayback(true);
                    if (paused != 1) return paused;
                    queueActive = false; RemoveQueued(0);
                    armed = false; endPending = false; cursorView = -1; cursorVideo = -1;
                    queuePlayingUrl = VRCUrl.Empty; queuePlayingTitle = ""; queueOnly = true; revision++;
                    queueAdvanceRequested = true;
                    CommitCursor(); ScheduleRemovedQueue(); return PlaylistResult.Ok;
                }
                int[] oldViews = queueViews; int[] oldVideos = queueVideos;
                VRCUrl[] oldUrls = queueUrls; string[] oldTitles = queueTitles; string[] oldNames = queueSubmitters;
                queueActive = false; RemoveQueued(0);
                int result = queueViews.Length > 0 ? PlayQueued() : _ControlPlayback(true);
                if (result != PlaylistResult.Ok)
                {
                    queueViews = oldViews; queueVideos = oldVideos; queueUrls = oldUrls;
                    queueTitles = oldTitles; queueSubmitters = oldNames; queueActive = true;
                    return result;
                }
                if (queueViews.Length == 0)
                {
                    armed = false; endPending = false; cursorView = -1; cursorVideo = -1;
                    queuePlayingUrl = VRCUrl.Empty; queuePlayingTitle = ""; queueOnly = true; revision++;
                }
                CommitCursor(); return PlaylistResult.Ok;
            }
            RemoveQueued(index); CommitCursor(); return PlaylistResult.Ok;
        }
        public int _ClearQueue()
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            while (queueViews.Length > (queueActive ? 1 : 0)) RemoveQueued(queueViews.Length - 1);
            if (queueViews.Length == 0) queueAdvanceRequested = false;
            CommitCursor(); return PlaylistResult.Ok;
        }
        private void ScheduleRemovedQueue()
        {
            if (!queueAdvanceRequested || queueAdvanceScheduled || !CanWrite()) return;
            queueAdvanceScheduled = true;
            SendCustomEventDelayedSeconds(nameof(_ContinueRemovedQueue), Mathf.Max(.1f, PlaylistLimits.UrlLoadInterval - (Time.realtimeSinceStartup - lastLoadTime)));
        }
        public void _ContinueRemovedQueue()
        {
            if (NetworkCalling.InNetworkCall) return;
            queueAdvanceScheduled = false;
            if (!queueAdvanceRequested || requesting || !_Available() || !CanWrite()) return;
            if (Time.realtimeSinceStartup - lastLoadTime < PlaylistLimits.UrlLoadInterval) { ScheduleRemovedQueue(); return; }
            if (queueViews.Length > 0) PlayQueued();
            queueAdvanceRequested = false; CommitCursor();
        }
        private void RemoveQueued(int index)
        {
            int length = queueViews.Length - 1;
            var sources = new int[length]; var videos = new int[length];
            var inputs = new VRCUrl[length];
            var names = new string[length]; var titles = new string[length];
            for (int from = 0, to = 0; from < queueViews.Length; from++)
            {
                if (from == index) continue;
                sources[to] = queueViews[from]; videos[to] = queueVideos[from]; inputs[to] = queueUrls[from]; names[to] = queueSubmitters[from]; titles[to] = queueTitles[from]; to++;
            }
            queueViews = sources; queueVideos = videos; queueUrls = inputs; queueSubmitters = names; queueTitles = titles;
        }
        private int PlayQueued()
        {
            if (queueActive) return _ControlPlayback(false);
            if (queueViews.Length == 0 || queueVideos.Length != queueViews.Length) return PlaylistResult.NoTarget;
            int source = queueViews[0];
            if (source == -1)
            {
                VRCUrl url = queueUrls[0];
                requesting = true;
                _SetNativeMode(modeOverride == 2 ? 2 : 0);
                string title = _QueueTitle(0);
                int submitted = _Request(url, title);
                requesting = false;
                if (submitted != 1) return submitted;
                queueAdvanceRequested = false;
                queuePlayingUrl = url; queueOnly = true;
                queuePlayingTitle = ClipTitle(title);
                playingSubmitter = queueSubmitters[0];
                cursorView = -1; cursorVideo = -1; revision++; endPending = false; armed = false;
                queueActive = true; CommitCursor(); return PlaylistResult.Ok;
            }
            if (source < 0 || source >= views.Length) return PlaylistResult.Invalid;
            int result = PlayEntry(views[source], queueVideos[0], false, queueSubmitters[0], _QueueTitle(0));
            if (result == PlaylistResult.Ok) { queueActive = true; queueOnly = true; CommitCursor(); }
            return result;
        }
        public void _StartQueue()
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available() || !CanWrite() || queueViews.Length == 0) return;
            // Do not interrupt a native track which began after the queue was added.
            if (!VRCUrl.IsNullOrEmpty(_CurrentUrl()) || _NativeReady()) return;
            PlayQueued();
        }
        public int _PlayQueueNext()
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (Time.realtimeSinceStartup - lastLoadTime < PlaylistLimits.UrlLoadInterval) return PlaylistResult.Busy;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            return PlayQueued();
        }

        public int _SkipToNextQueued()
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (queueAdvanceRequested) return PlaylistResult.Ok;
            if (queueActive) return _RemoveQueued(0);
            if (queueViews.Length == 0) return PlaylistResult.NoTarget;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            if (Time.realtimeSinceStartup - lastLoadTime < PlaylistLimits.UrlLoadInterval)
            {
                if (!_NativeReady()) return PlaylistResult.Busy;
                int paused = _ControlPlayback(true);
                if (paused != 1) return paused;
                armed = false; endPending = false; cursorView = -1; cursorVideo = -1;
                queuePlayingUrl = VRCUrl.Empty; queuePlayingTitle = ""; queueOnly = true; revision++;
                queueAdvanceRequested = true;
                CommitCursor(); ScheduleRemovedQueue(); return PlaylistResult.Ok;
            }
            return PlayQueued();
        }

        // Random state of the current sequence; a tab default only applies before anything plays.
        private bool CursorRandom() { return modeOverride >= 0 ? modeOverride == 1 : ActiveView() != null && randomSeed != 0; }
        public bool _IsRandomMode(PlaylistView view, int tab)
        {
            if (modeOverride >= 0) return modeOverride == 1;
            if (ActiveView() != null) return randomSeed != 0;
            return view != null && view.randomTabs != null && tab >= 0 && tab < view.randomTabs.Length && view.randomTabs[tab];
        }
        // Explicit, idempotent remote mode selection; never reload the current video.
        public int _SetPlaybackMode(PlaylistView view, int nextMode)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (System.Array.IndexOf(views, view) < 0) return PlaylistResult.Unavailable;
            if (nextMode < 0 || nextMode > 2) return PlaylistResult.Invalid;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            if (modeOverride == nextMode && _GetNativeRepeat() == (nextMode == 2)) { _SetNativeMode(nextMode); return PlaylistResult.Ok; }
            modeOverride = nextMode;
            if (nextMode != 2) previousMode = nextMode;
            _SetNativeMode(nextMode);
            if (ValidEntry(ActiveView(), cursorVideo))
            {
                sequenceStart = cursorVideo;
                randomSeed = nextMode == 1 ? Random.Range(1, int.MaxValue) : 0;
            }
            // Preserve the current load and a pending natural End; only its successor changes.
            CommitCursor();
            return PlaylistResult.Ok;
        }
        public int _TogglePlaybackMode(PlaylistView view, int tab)
        {
            return _SetPlaybackMode(view, _IsRepeatMode() ? 0 : _IsRandomMode(view, tab) ? 2 : 1);
        }
        public int _ToggleRepeat()
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            if (_GetNativeRepeat()) modeOverride = modeOverride == 2 ? previousMode : (CursorRandom() ? 1 : 0);
            else { previousMode = CursorRandom() ? 1 : 0; modeOverride = 2; }
            _SetNativeMode(modeOverride);
            sequenceStart = cursorVideo;
            randomSeed = modeOverride == 1 ? Random.Range(1, int.MaxValue) : 0;
            CommitCursor(); return PlaylistResult.Ok;
        }

        public int _PlayFrom(PlaylistView view, int index)
        {
            if (NetworkCalling.InNetworkCall) return PlaylistResult.Unavailable;
            return PlayEntry(view, index, true, LocalSubmitter(), null);
        }

        // Manual remote navigation shares the native-player cursor; no second cursor is synced.
        // Random navigation follows the same stable seeded order in either direction.
        public int _StepVideo(PlaylistView fallback, int direction)
        {
            if (NetworkCalling.InNetworkCall || requesting || !_Available()) return PlaylistResult.Unavailable;
            if (fallback == null || System.Array.IndexOf(views, fallback) < 0) return PlaylistResult.Invalid;
            if (Time.realtimeSinceStartup - lastLoadTime < PlaylistLimits.UrlLoadInterval) return PlaylistResult.Busy;
            if (direction > 0 && queueViews.Length > (queueActive ? 1 : 0))
            {
                if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
                // Keep the current queue entry if the successor request is rejected.
                int[] oldViews = queueViews; int[] oldVideos = queueVideos;
                VRCUrl[] oldUrls = queueUrls; string[] oldTitles = queueTitles; string[] oldNames = queueSubmitters;
                bool oldActive = queueActive;
                if (queueActive) FinishQueued();
                int queuedResult = PlayQueued();
                if (queuedResult != PlaylistResult.Ok) { queueViews = oldViews; queueVideos = oldVideos; queueUrls = oldUrls; queueTitles = oldTitles; queueSubmitters = oldNames; queueActive = oldActive; }
                return queuedResult;
            }
            if (direction > 0 && queueActive) return PlaylistResult.NoTarget;
            var view = ActiveView();
            int current = cursorVideo;
            if (!ValidEntry(view, current) || !MatchesCurrent())
            {
                view = fallback;
                int selectedTab = fallback._SelectedTab();
                for (int i = 0; i < view.urls.Length; i++)
                    if (ValidEntry(view, i) && view.videoTabs[i] == selectedTab) return PlayEntry(view, i, true, LocalSubmitter(), null);
                return PlaylistResult.NoTarget;
            }
            int next = NavigationIndex(view, current, direction);
            if (next < 0) return PlaylistResult.NoTarget;
            // Preserve the current random seed but make a manual selection the new pass origin.
            int result = PlayEntry(view, next, false, LocalSubmitter(), null);
            if (result == PlaylistResult.Ok) { FinishQueued(); queueOnly = false; sequenceStart = next; CommitCursor(); }
            return result;
        }
        private int NavigationIndex(PlaylistView view, int current, int direction)
        {
            int tab = view.videoTabs[current];
            int next = -1;
            int rank = randomSeed == 0 ? current : RandomRank(current);
            int nextRank = direction < 0 ? int.MinValue : int.MaxValue;
            for (int i = 0; i < view.urls.Length; i++)
            {
                if (i == current || !ValidEntry(view, i) || view.videoTabs[i] != tab) continue;
                int candidate = randomSeed == 0 ? i : RandomRank(i);
                bool after = candidate > rank || (candidate == rank && i > current);
                if (direction < 0 ? after : !after) continue;
                if (next < 0 || (direction < 0 ? candidate > nextRank || (candidate == nextRank && i > next) : candidate < nextRank || (candidate == nextRank && i < next)))
                { next = i; nextRank = candidate; }
            }
            return next;
        }

        private int PlayEntry(PlaylistView view, int index, bool beginSequence, string submitter, string capturedTitle)
        {
            if (NetworkCalling.InNetworkCall || view == null || !_Available()) return PlaylistResult.Unavailable;
            int source = System.Array.IndexOf(views, view);
            if (source < 0 || !ValidEntry(view, index)) return PlaylistResult.Invalid;
            if (!_AcquireSequenceControl() || !CanWrite()) return PlaylistResult.Denied;
            requesting = true;
            // Starting an AVEC sequence applies its authored mode, overriding native defaults.
            _SetNativeMode(modeOverride == 2 ? 2 : _IsRandomMode(view, view.videoTabs[index]) ? 1 : 0);
            string title = string.IsNullOrEmpty(capturedTitle) ? view.titles[index] : capturedTitle;
            if (string.IsNullOrEmpty(title)) title = view.urls[index].Get();
            int result = _Request(view.urls[index], title);
            requesting = false;
            if (result != PlaylistResult.Ok) return result;
            // Queue APIs can transfer a frontend without transferring its playback core.
            queueAdvanceRequested = false;
            if (!_IsLocalPlayback() && !Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
            if (!CanWrite()) return PlaylistResult.Denied;
            if (beginSequence)
            {
                FinishQueued();
                queueOnly = false;
                sequenceStart = index;
                int tab = view.videoTabs[index];
                bool random = modeOverride >= 0 ? modeOverride == 1 : view.randomTabs != null && tab >= 0 && tab < view.randomTabs.Length && view.randomTabs[tab];
                randomSeed = random
                    ? Random.Range(1, int.MaxValue) : 0;
            }
            cursorView = source; cursorVideo = index; revision++;
            playingSubmitter = submitter;
            queuePlayingUrl = VRCUrl.Empty;
            queuePlayingTitle = ClipTitle(title);
            endPending = false; armed = false;
            CommitCursor();
            // Wait for the actual native Ready/Start callback, even if a queued URL
            // happens to equal the URL which is playing right now.
            return PlaylistResult.Ok;
        }

        private bool CanWrite() { return _IsLocalPlayback() || Networking.IsOwner(gameObject); }
        private bool ValidEntry(PlaylistView view, int index)
        {
            if (view == null || index < 0 || index >= view.urls.Length || index >= view.titles.Length || index >= view.videoTabs.Length || !view._EntryVisible(index)) return false;
            if (VRCUrl.IsNullOrEmpty(view.urls[index])) return false;
            string raw = view.urls[index].Get();
            return PlaylistLimits.IsHttpUrl(raw);
        }
        private PlaylistView ActiveView()
        {
            return cursorView >= 0 && cursorView < views.Length ? views[cursorView] : null;
        }
        private bool MatchesCurrent()
        {
            var view = ActiveView();
            VRCUrl current = _CurrentUrl();
            if (queueOnly && !VRCUrl.IsNullOrEmpty(queuePlayingUrl)) return !VRCUrl.IsNullOrEmpty(current) && current.Get() == queuePlayingUrl.Get();
            return ValidEntry(view, cursorVideo) && !VRCUrl.IsNullOrEmpty(current) && current.Get() == view.urls[cursorVideo].Get();
        }
        private void CommitCursor()
        {
            if (!CanWrite()) return;
            if (!_IsLocalPlayback())
            {
                syncedView = cursorView; syncedVideo = cursorVideo; syncedRevision = revision;
                syncedRandomSeed = randomSeed; syncedSequenceStart = sequenceStart;
                syncedModeOverride = modeOverride;
                syncedQueueViews = (int[])queueViews.Clone(); syncedQueueVideos = (int[])queueVideos.Clone();
                syncedQueueOnly = queueOnly;
                syncedQueueTitles = (string[])queueTitles.Clone();
                syncedQueueUrls = (VRCUrl[])queueUrls.Clone(); syncedQueuePlayingUrl = queuePlayingUrl;
                syncedQueueSubmitters = (string[])queueSubmitters.Clone(); syncedPlayingSubmitter = playingSubmitter;
                syncedQueuePlayingTitle = queuePlayingTitle;
                syncedQueueActive = queueActive;
                syncedQueueAdvanceRequested = queueAdvanceRequested;
                if (historySync == null)
                {
                    syncedHistoryUrls = (VRCUrl[])historyUrls.Clone(); syncedHistoryTitles = (string[])historyTitles.Clone();
                    syncedHistorySubmitters = (string[])historySubmitters.Clone();
                    syncedHistoryCopyUrls = (string[])historyCopyUrls.Clone();
                }
                else
                {
                    // historySync carries the history; keep the cursor payload small.
                    syncedHistoryUrls = new VRCUrl[0]; syncedHistoryTitles = new string[0];
                    syncedHistorySubmitters = new string[0]; syncedHistoryCopyUrls = new string[0];
                }
                RequestSerialization();
            }
            ShowCursor();
        }
        private void ShowCursor()
        {
            _NotifyLocalStateChanged();
            var view = ActiveView();
            for (int i = 0; i < views.Length; i++) if (views[i] != null) views[i]._ShowSequenceSelection(views[i] == view ? cursorVideo : -1);
            for (int i = 0; i < views.Length; i++) if (views[i] != null) { views[i]._RefreshPlaybackMode(); views[i]._RefreshQueue(); views[i]._RefreshHistory(); }
        }
        public override void OnDeserialization()
        {
            if (_IsLocalPlayback()) return;
            bool changed = revision != syncedRevision || cursorView != syncedView || cursorVideo != syncedVideo;
            cursorView = syncedView; cursorVideo = syncedVideo; revision = syncedRevision;
            randomSeed = syncedRandomSeed; sequenceStart = syncedSequenceStart;
            modeOverride = syncedModeOverride;
            // Synced arrays must be applied even when the playback cursor did not change.
            queueViews = syncedQueueViews == null ? new int[0] : (int[])syncedQueueViews.Clone();
            queueVideos = syncedQueueVideos == null ? new int[0] : (int[])syncedQueueVideos.Clone();
            queueOnly = syncedQueueOnly;
            queueTitles = syncedQueueTitles == null ? new string[0] : (string[])syncedQueueTitles.Clone();
            queueUrls = syncedQueueUrls == null ? new VRCUrl[0] : (VRCUrl[])syncedQueueUrls.Clone();
            queueSubmitters = syncedQueueSubmitters == null ? new string[0] : (string[])syncedQueueSubmitters.Clone();
            playingSubmitter = syncedPlayingSubmitter;
            queuePlayingUrl = syncedQueuePlayingUrl;
            queuePlayingTitle = syncedQueuePlayingTitle;
            queueActive = syncedQueueActive;
            queueAdvanceRequested = syncedQueueAdvanceRequested;
            if (historySync == null)
            {
                SetHistory(syncedHistoryUrls, syncedHistoryTitles, syncedHistoryCopyUrls, syncedHistorySubmitters);
                // Baseline received history so taking ownership doesn't add the current track twice.
                if (historyUrls.Length > 0) { lastHistoryUrl = historyUrls[0]; lastHistoryRevision = revision; }
            }
            if (queueViews.Length != queueVideos.Length || queueViews.Length != queueUrls.Length) {
                queueViews = new int[0]; queueVideos = new int[0]; queueUrls = new VRCUrl[0];
            }
            if (queueTitles.Length != queueViews.Length) queueTitles = new string[queueViews.Length];
            if (queueSubmitters.Length != queueViews.Length) queueSubmitters = new string[queueViews.Length];
            if (changed) { endPending = false; armed = false; }
            // Cursor and native URL can arrive in either order, including for late joiners.
            if (_Available() && _NativeReady() && MatchesCurrent()) armed = true;
            ShowCursor();
            ScheduleRemovedQueue();
        }

        public override void OnPostSerialization(SerializationResult result)
        {
            if (result.success) { serializationFailures = 0; return; }
            if (_IsLocalPlayback() || !Networking.IsOwner(gameObject)) return;
            serializationFailures++;
            Debug.LogWarning("[CVP] Playlist sync failed (" + result.byteCount + " bytes, attempt " + serializationFailures + ").", this);
            if (serializationFailures > MaxSerializationRetries || serializationRetryScheduled) return;
            // Repeated failures are most likely size related. History is the least important
            // synced data, so drop its older half rather than leaving every client out of date.
            // With historySync the history is not part of this payload (it retries on its own).
            if (serializationFailures >= 2 && historySync == null && historyUrls.Length > 0) TrimHistory(historyUrls.Length / 2);
            serializationRetryScheduled = true;
            SendCustomEventDelayedSeconds(nameof(_RetrySerialization), 2f);
        }
        public void _RetrySerialization()
        {
            if (NetworkCalling.InNetworkCall) return;
            serializationRetryScheduled = false;
            // A later successful commit already resent the current state.
            if (serializationFailures == 0 || !CanWrite()) return;
            CommitCursor();
        }
        private void TrimHistory(int length)
        {
            var urls = new VRCUrl[length]; var titles = new string[length]; var copies = new string[length]; var names = new string[length];
            for (int i = 0; i < length; i++)
            {
                urls[i] = historyUrls[i]; titles[i] = historyTitles[i];
                copies[i] = i < historyCopyUrls.Length ? historyCopyUrls[i] : "";
                names[i] = i < historySubmitters.Length ? historySubmitters[i] : "";
            }
            historyUrls = urls; historyTitles = titles; historyCopyUrls = copies; historySubmitters = names;
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal || !_Available()) return;
            if (queueAdvanceRequested) { ScheduleRemovedQueue(); return; }
            if (endPending) SendCustomEventDelayedFrames(nameof(_AdvanceSequence), 1);
            else if (_NativeReady() && MatchesCurrent()) armed = true;
        }

        public void _NativeLoading()
        {
            if (NetworkCalling.InNetworkCall) return;
            _NotifyLocalStateChanged();
            lastLoadTime = Time.realtimeSinceStartup;
            if (queueAdvanceRequested && !requesting && CanWrite()) { queueAdvanceRequested = false; CommitCursor(); }
        }
        public void _NativeStarted()
        {
            _NotifyLocalStateChanged();
            if (NetworkCalling.InNetworkCall || requesting || !_Available() || endPending) return;
            if (queueAdvanceRequested && CanWrite()) { queueAdvanceRequested = false; CommitCursor(); }
            if (MatchesCurrent())
            {
                if (_NativeReady())
                {
                    armed = true;
                    if (CanWrite()) _SetNativeMode(modeOverride == 2 ? 2 : queueOnly ? 0 : CursorRandom() ? 1 : 0);
                }
            }
            else if (armed) _CancelSequence();
            RecordHistory();
        }
        public void _NativeEnded()
        {
            _NotifyLocalStateChanged();
            if (NetworkCalling.InNetworkCall || requesting || endPending || (!armed && queueViews.Length == 0)) return;
            if (_IsRepeatMode() && MatchesCurrent()) return;
            if (CanWrite()) { FinishQueued(); CommitCursor(); }
            endedUrl = _CurrentUrl(); endedAt = Time.realtimeSinceStartup;
            armed = false; endPending = true; pendingRevision = revision;
            // Let the player's own end/queue handlers finish before requesting another URL.
            SendCustomEventDelayedSeconds(nameof(_AdvanceSequence), Mathf.Max(.2f, PlaylistLimits.UrlLoadInterval - (Time.realtimeSinceStartup - lastLoadTime)));
        }
        public void _AdvanceSequence()
        {
            if (NetworkCalling.InNetworkCall || !endPending || pendingRevision != revision) return;
            if (!_Available()) { endPending = false; return; }
            if (!CanWrite()) return;
            float remaining = PlaylistLimits.UrlLoadInterval - (Time.realtimeSinceStartup - lastLoadTime);
            if (remaining > 0) { SendCustomEventDelayedSeconds(nameof(_AdvanceSequence), remaining); return; }
            endPending = false;
            // A native queue may start another track before our delayed callback.
            // Let it finish instead of submitting a competing request.
            var current = _CurrentUrl();
            if (lastLoadTime > endedAt || (!VRCUrl.IsNullOrEmpty(current) && !VRCUrl.IsNullOrEmpty(endedUrl) && current.Get() != endedUrl.Get())) return;
            // An End received before gaining ownership could not consume the playing head.
            // Consume it now instead of resuming that same queue entry.
            if (queueActive) { FinishQueued(); CommitCursor(); }
            if (queueViews.Length > 0)
            {
                PlayQueued();
                return;
            }
            if (queueOnly) { _CancelSequence(); return; }
            var view = ActiveView();
            if (!ValidEntry(view, cursorVideo)) { _CancelSequence(); return; }
            int next = randomSeed == 0 ? view._NextVideoInTab(cursorVideo) : NextRandomVideo(view);
            if (next < 0)
            {
                _CancelSequence();
                return;
            }
            int result = PlayEntry(view, next, false, playingSubmitter, null);
            if (result != PlaylistResult.Ok)
            {
                _CancelSequence();
            }
        }
        // Seeded ranks define a stable circular permutation without syncing a large array.
        // Index breaks rank ties. Returning to the manually selected start ends the pass.
        private int RandomRank(int index)
        {
            int value = index ^ randomSeed;
            value = ((value >> 16) ^ value) * 0x45d9f3b;
            value = ((value >> 16) ^ value) * 0x45d9f3b;
            return ((value >> 16) ^ value) & int.MaxValue;
        }
        private int NextRandomVideo(PlaylistView view)
        {
            int currentRank = RandomRank(cursorVideo);
            int first = -1, firstRank = int.MaxValue;
            int next = -1, nextRank = int.MaxValue;
            int tab = view.videoTabs[cursorVideo];
            for (int i = 0; i < view.urls.Length; i++)
            {
                if (!ValidEntry(view, i) || view.videoTabs[i] != tab) continue;
                int rank = RandomRank(i);
                if (first < 0 || rank < firstRank || (rank == firstRank && i < first)) { first = i; firstRank = rank; }
                if ((rank > currentRank || (rank == currentRank && i > cursorVideo)) &&
                    (next < 0 || rank < nextRank || (rank == nextRank && i < next))) { next = i; nextRank = rank; }
            }
            if (next < 0) next = first;
            return next == sequenceStart ? -1 : next;
        }
        public void _NativeStopped()
        {
            _NotifyLocalStateChanged();
            if (NetworkCalling.InNetworkCall || requesting) return;
            stopRevision = revision; stopDuringEnd = endPending;
            SendCustomEventDelayedFrames(nameof(_CheckSequenceStop), 1);
        }
        public void _CheckSequenceStop()
        {
            if (NetworkCalling.InNetworkCall || stopRevision != revision || requesting || !_Available()) return;
            // YamaPlayer emits Stop immediately BEFORE its natural End event.
            if ((!endPending || stopDuringEnd) && VRCUrl.IsNullOrEmpty(_CurrentUrl())) _CancelSequence();
        }
        public void _NativeError()
        {
            if (NetworkCalling.InNetworkCall) return;
            _NotifyLocalStateChanged();
            armed = false; endPending = false; // Native retry may arm this entry again.
        }
        public void _CancelSequence()
        {
            _NotifyLocalStateChanged();
            if (NetworkCalling.InNetworkCall || requesting) return;
            armed = false; endPending = false;
            if (!CanWrite()) return;
            queueAdvanceRequested = false;
            FinishQueued();
            cursorView = -1; cursorVideo = -1; revision++;
            queueOnly = false;
            queuePlayingUrl = VRCUrl.Empty;
            queuePlayingTitle = "";
            playingSubmitter = "";
            randomSeed = 0; sequenceStart = -1;
            CommitCursor();
        }
    }
}
