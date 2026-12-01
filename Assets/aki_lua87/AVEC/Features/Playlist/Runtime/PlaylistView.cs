using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using aki_lua87.AVEC;
using VRC.SDK3.Persistence;


namespace aki_lua87.CommonVideoPlaylist
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class PlaylistView : UdonSharpBehaviour
    {
        public const string QueueTitle = "再生キュー";
        public const string HistoryTitle = "再生履歴";
        public const string SavedTitle = "保存リスト";
        public const string HistoryDescription = "最近再生した動画（最新32件）";
        public const string SavedDescription = "ワールドに保存されるリスト";

        public PlaylistAdapter adapter;
        public bool enableQueue = true;
        public bool enableHistory = true;
        public bool enableUserList = true;
        public GameObject userPanel;
        public GameObject userAddPanel;
        public Image userTabImage;
        public Text userPageLabel;
        public Text[] userLabels = new Text[0];
        public GameObject[] userRows = new GameObject[0];
        public VRC.SDK3.Components.VRCUrlInputField userUrlInput;
        public PlaylistTitleResolver userTitleResolver;
        // Editor-wired queue affordances, kept serialized for runtime visibility control.
        [HideInInspector] public GameObject[] queueAddButtons = new GameObject[0];
        [System.NonSerialized] public PlaylistUserData localUserData;
        public Text heading;
        public Text status;
        public Text playbackModeLabel;
        public Image playbackModeIcon;
        public Sprite orderedIcon;
        public Sprite randomIcon;
        public Sprite repeatIcon;
        public GameObject historyPanel;
        public Text historyButtonLabel;
        public Text historyPageLabel;
        public Image historyTabImage;
        public Text[] historyLabels = new Text[0];
        public GameObject[] historyRows = new GameObject[0];
        public GameObject historyUrlPanel;
        public InputField detailUrlInput;
        public Text detailTitle;
        public GameObject detailQueueButton;
        public GameObject detailRemoveButton;
        public RectTransform detailBackButton;
        private bool detailFromUserList;
        private GameObject listBehindDetails;
        public Text descriptionLabel;
        [HideInInspector] public RectTransform videoListBackdrop;
        [HideInInspector] public RectTransform videoListHeader;
        [HideInInspector] public Text videoListTitle;
        [HideInInspector] public Text videoListDescription;
        // Serialized editor wiring for the optional compact list selector; state stays local.
        [HideInInspector] public GameObject listPickerPanel;
        [HideInInspector] public Text listPickerLabel;
        public GameObject loadingIcon;
        // Editor-baked descriptions; response URLs stay local and are never converted to VRCUrl.
        [HideInInspector] public string[] tabDescriptions = new string[0];
        [System.NonSerialized] public string[] resolvedUrls;
        [System.NonSerialized] public bool[] loadingTabs;
        private int detailVideo = -1;
        private bool loadingAnimationScheduled;
        private VRCUrl detailPlaybackUrl = new VRCUrl("");
        private string detailName = "";
        // Persisted references to row progress bars, created without rebuilding rows.
        [HideInInspector] public Image[] videoProgress = new Image[0];
        [HideInInspector] public Image[] queueProgress = new Image[0];
        [System.NonSerialized] public bool[] hiddenEntries;
        private int historyPage;
        public Slider volumeSlider;
        public Text volumeLabel;
        public Image volumeIcon;
        public Sprite speakerIcon;
        public Sprite mutedIcon;
        public Image transportIcon;
        public Sprite playIcon;
        public Sprite pauseIcon;
        public Text connectionLabel;
        // Optional presentation wiring; existing scenes without these references keep their layout.
        [HideInInspector] public bool modernPresentation;
        [HideInInspector] public Text nowPlayingStatus;
        [HideInInspector] public Text nowPlayingTitle;
        [HideInInspector] public float nowPlayingStandbyOffset;
        private bool nowPlayingTitleCentered = true;
        [HideInInspector] public Image nowPlayingProgress;
        [HideInInspector] public GameObject nowPlayingProgressTrack;
        [HideInInspector] public Image transportBackground;
        [HideInInspector] public Color transportActiveColor = Color.white;
        [HideInInspector] public Color transportStandbyColor = new Color(1, 1, 1, .06f);
        [HideInInspector] public GameObject queueEmptyState;
        [HideInInspector] public Button queueNextButton;
        [HideInInspector] public Text detailSourceLabel;
        [HideInInspector] public RectTransform detailContent;
        [HideInInspector] public RectTransform detailSelectButton;
        [HideInInspector] public RectTransform detailPlayButton;
        // Editor-wired sidebar presentation, in queue/history/saved/regular-tab order.
        [HideInInspector] public Image[] sidebarRows = new Image[0];
        [HideInInspector] public Text[] sidebarLabels = new Text[0];
        [HideInInspector] public Image[] sidebarIcons = new Image[0];
        [HideInInspector] public GameObject[] sidebarMarkers = new GameObject[0];
        [HideInInspector] public Color sidebarMutedColor;
        [HideInInspector] public Color sidebarSelectedColor;
        // Local visibility only. Editor wiring keeps the optional Remote package independent.
        [HideInInspector] public GameObject[] remoteObjects = new GameObject[0];
        [HideInInspector] public GameObject remoteToggleButton;
        [HideInInspector] public GameObject remoteOffSlash;
        // Persisted editor wiring for local ray-pointer hints; the panel never blocks rays.
        [HideInInspector] public RectTransform controlTip;
        [HideInInspector] public bool enableControlTips;
        [HideInInspector] public Text controlTipLabel;
        [HideInInspector] public RectTransform[] controlTipTargets = new RectTransform[0];
        private RectTransform activeTipTarget;
        // Editor-baked destination name; persisted because PlaylistSetup is EditorOnly.
        [HideInInspector] public string connectionName = "";
        public GameObject queuePanel;
        public Text queueButtonLabel;
        public Text queuePageLabel;
        public Image queueTabImage;
        public GameObject queueAddPanel;
        public VRC.SDK3.Components.VRCUrlInputField queueUrlInput;
        public Text[] queueLabels = new Text[0];
        public GameObject[] queueRows = new GameObject[0];
        private int queuePage;
        public Color accentColor = new Color(.25f, .86f, .76f);
        public Color iconColor = new Color(.92f, .96f, 1f);
        public ScrollRect videoScroll;
        // Editor-wired, inactive spacers preserve the full scroll extent while rows are windowed.
        [HideInInspector] public LayoutElement videoTopSpacer;
        [HideInInspector] public LayoutElement videoBottomSpacer;
        // RectOffset getters are not exposed to Udon; preserve the authored padding at edit time.
        [HideInInspector] public float videoWindowPaddingTop;
        private int[] windowEntries;
        private float[] windowOffsets;
        private float[] windowHeights;
        private int windowCount;
        private int windowTab = -1;
        private int windowFirst = -1;
        private int windowLast = -1;
        private float windowSpacing;
        private float windowRowsEnd;
        public Color normalColor = new Color(.12f, .16f, .22f);
        public Color selectedColor = new Color(.12f, .43f, .48f);
        // Persisted editor-baked data: no ScriptableObject access in Udon.
        [HideInInspector] public string[] tabNames = new string[0];
        [HideInInspector] public bool[] randomTabs = new bool[0];
        [HideInInspector] public int[] videoTabs = new int[0];
        [HideInInspector] public string[] titles = new string[0];
        [HideInInspector] public VRCUrl[] urls = new VRCUrl[0];
        [HideInInspector] public Image[] tabImages = new Image[0];
        [HideInInspector] public Image[] videoImages = new Image[0];
        // Persisted by PlaylistBaker, including URLs that cannot be constructed in Udon.
        [HideInInspector] public VRCUrl[] titleSourceUrls = new VRCUrl[0];
        [HideInInspector] public int[] dynamicTitleIndices = new int[0];
        [HideInInspector] public Text[] videoLabels = new Text[0];
        // Editor-baked reusable rows, in sibling order between the window spacers. When present,
        // rows are rebound to entries while scrolling and videoImages/videoLabels stay empty.
        // Scenes without a pool keep one row per entry.
        [HideInInspector] public Image[] videoPoolRows = new Image[0];
        [HideInInspector] public Text[] videoPoolLabels = new Text[0];
        [HideInInspector] public PlaylistButton[] videoPoolButtons = new PlaylistButton[0];
        // Rows bound above and below the visible range. The editor sizes the pool to cover it.
        public const int VideoPoolMargin = 2;
        private int[] poolEntries;
        private int[] poolOrder;
        private int poolFirst = -1;
        private float poolStride;
        [HideInInspector] public FeatureExtensionBehaviour[] extensions = new FeatureExtensionBehaviour[0];
        private int selectedTab = -1;
        private int selectedVideo = -1;
        private void Start() { _ApplySpecialLists(); SelectInitialList(); _RefreshLocalState(); }
        private void OnEnable() { _RefreshLocalState(); }
        public void _RefreshLocalState()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (adapter != null) adapter._NotifyLocalStateChanged();
            _RefreshVolume();
            _RefreshProgress();
        }
        public void _ApplySpecialLists()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (status != null) status.gameObject.SetActive(false);
            if (heading != null) heading.gameObject.SetActive(false);
            if (queueTabImage != null) queueTabImage.gameObject.SetActive(enableQueue);
            if (historyTabImage != null) historyTabImage.gameObject.SetActive(enableHistory);
            if (userTabImage != null) userTabImage.gameObject.SetActive(enableUserList);
            for (int i = 0; i < queueAddButtons.Length; i++) if (queueAddButtons[i] != null) queueAddButtons[i].SetActive(false);
            if (detailQueueButton != null) detailQueueButton.SetActive(enableQueue);
            if (!enableQueue && queuePanel != null) queuePanel.SetActive(false);
            if (!enableHistory && historyPanel != null) historyPanel.SetActive(false);
            if (!enableUserList && userPanel != null) userPanel.SetActive(false);
        }
        private void SelectInitialList()
        {
            if (enableQueue && queuePanel != null) _ToggleQueue();
            else if (enableHistory && historyPanel != null) _ToggleHistory();
            else if (enableUserList && userPanel != null) _ToggleUserList();
            else _SelectTab(0);
        }
        private void HideUserList()
        {
            _CloseHistoryUrl();
            if (userPanel != null) userPanel.SetActive(false);
            if (userAddPanel != null) userAddPanel.SetActive(false);
            if (userTabImage != null) userTabImage.color = normalColor;
        }
        public void _ToggleUserList()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableUserList || userPanel == null) return;
            _CloseListPicker();
            _CloseHistoryUrl();
            selectedTab = -3; _RefreshTabInfo();
            userPanel.SetActive(true);
            if (userAddPanel != null) userAddPanel.SetActive(false);
            if (queuePanel != null) queuePanel.SetActive(false);
            if (historyPanel != null) historyPanel.SetActive(false);
            if (videoScroll != null) videoScroll.gameObject.SetActive(false);
            if (queueTabImage != null) queueTabImage.color = normalColor;
            if (historyTabImage != null) historyTabImage.color = normalColor;
            if (userTabImage != null) userTabImage.color = selectedColor;
            for (int i = 0; i < tabImages.Length; i++) if (tabImages[i] != null) tabImages[i].color = normalColor;
            _RefreshUserList();
        }
        public void _OpenUserAdd()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableUserList || userAddPanel == null) return;
            if (localUserData == null || !localUserData._Ready()) return;
            userAddPanel.SetActive(true); _RefreshUserList();
        }
        public void _CloseUserAdd()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || userAddPanel == null) return;
            userAddPanel.SetActive(false); _RefreshUserList();
        }
        public void _SubmitUserUrl()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableUserList || userUrlInput == null) return;
            int result = localUserData == null ? PlaylistResult.Restoring : localUserData._Add(userUrlInput.GetUrl(), userTitleResolver);
            if (result == PlaylistResult.Ok) { userUrlInput.SetUrl(VRCUrl.Empty); _CloseUserAdd(); }
            _RefreshUserList();
        }
        public void _ClickUserSlot(int slot)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableUserList || localUserData == null || !localUserData._Ready() || slot < 0 || slot >= userLabels.Length) return;
            int index = slot;
            if (index >= localUserData._Count()) return;
            OpenDetails(-1, localUserData._Url(index), localUserData._Title(index), "", true);
        }
        public void _RefreshUserList()
        {
            int count = localUserData == null || !localUserData._Ready() ? 0 : localUserData._Count();
            if (userLabels.Length == 0) return;
            if (userPageLabel != null) userPageLabel.text = localUserData == null || !localUserData._Ready() ? "読み込み中…" : count == 0 ? "リストは空です" : count + "件";
            for (int i = 0; i < userLabels.Length; i++)
            {
                int index = i;
                bool visible = index < count && (userAddPanel == null || !userAddPanel.activeSelf);
                if (i < userRows.Length && userRows[i] != null) userRows[i].SetActive(visible);
                SetSingleLine(userLabels[i], visible ? localUserData._Title(index) : "");
            }
        }
        public void _PollVolume()
        {
            // Compatibility entry point; periodic polling now belongs to the shared adapter.
            _RefreshLocalState();
        }
        private bool remotePreferencesRestored;
        private bool remotePreferenceChanged;
        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal || remotePreferencesRestored) return;
            remotePreferencesRestored = true;
            for (int i = 0; i < remoteObjects.Length; i++)
            {
                var remote = remoteObjects[i];
                if (remote == null) continue;
                var behaviour = (VRC.Udon.UdonBehaviour)remote.GetComponent(typeof(VRC.Udon.UdonBehaviour));
                if (behaviour != null) behaviour.SendCustomEvent("_RestoreSummonPreference");
                string key = RemotePreferenceKey(remote.transform);
                if (remotePreferenceChanged) PlayerData.SetBool(key, remote.activeSelf);
                else
                {
                    bool saved;
                    if (PlayerData.TryGetBool(player, key, out saved)) SetRemoteActive(remote, saved);
                }
            }
            _RefreshRemoteToggle();
            if (adapter != null) adapter._NotifyLocalStateChanged();
        }
        private string RemotePreferenceKey(Transform node)
        {
            string path = "";
            while (node != null)
            {
                path = "/" + node.GetSiblingIndex() + ":" + node.name.Length + ":" + node.name + path;
                node = node.parent;
            }
            return "AVEC.Remote" + path + "/Enabled";
        }
        private void SetRemoteActive(GameObject remote, bool value)
        {
            // Drop our held remote before disabling its entire object and input loop.
            var pickup = (VRC.SDK3.Components.VRCPickup)remote.GetComponent(typeof(VRC.SDK3.Components.VRCPickup));
            if (!value && pickup != null && pickup.IsHeld && Utilities.IsValid(pickup.currentPlayer) && pickup.currentPlayer.isLocal) pickup.Drop();
            if (remote.activeSelf != value) remote.SetActive(value);
        }
        public void _ToggleRemote()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            bool enabled = false;
            for (int i = 0; i < remoteObjects.Length; i++)
                if (remoteObjects[i] != null && remoteObjects[i].activeSelf) enabled = true;
            for (int i = 0; i < remoteObjects.Length; i++)
            {
                var remote = remoteObjects[i];
                if (remote == null) continue;
                SetRemoteActive(remote, !enabled);
                if (remotePreferencesRestored) PlayerData.SetBool(RemotePreferenceKey(remote.transform), !enabled);
            }
            // Preserve input made while persistence is still loading; never write early.
            remotePreferenceChanged = true;
            _RefreshRemoteToggle();
            if (adapter != null) adapter._NotifyLocalStateChanged();
        }
        public void _ShowPlaybackTip() { ShowControlTip(0, "再生/一時停止"); }
        public void _ShowPlaybackModeTip() { ShowControlTip(1, "順送り/シャッフル/リピート"); }
        public void _ShowRemoteTip() { ShowControlTip(2, "リモコンON/OFF"); }
        public void _ShowMuteTip() { ShowControlTip(3, "ミュートON/OFF"); }
        private void ShowControlTip(int index, string caption)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableControlTips || controlTip == null || controlTipLabel == null ||
                index < 0 || index >= controlTipTargets.Length) return;
            var target = controlTipTargets[index];
            if (target == null || !target.gameObject.activeInHierarchy) return;
            var root = (RectTransform)transform;
            var top = root.InverseTransformPoint(target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMax, 0)));
            var bottom = root.InverseTransformPoint(target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMin, 0)));
            float halfWidth = controlTip.rect.width * .5f;
            float halfHeight = controlTip.rect.height * .5f;
            float x = Mathf.Clamp(top.x, root.rect.xMin + halfWidth + 8, root.rect.xMax - halfWidth - 8);
            float y = top.y + halfHeight + 8;
            if (y + halfHeight > root.rect.yMax - 8) y = bottom.y - halfHeight - 8;
            controlTip.position = root.TransformPoint(new Vector3(x, y, 0));
            controlTipLabel.text = caption;
            activeTipTarget = target;
            controlTip.SetAsLastSibling();
            controlTip.gameObject.SetActive(true);
        }
        public void _HideControlTip()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            activeTipTarget = null;
            if (controlTip != null) controlTip.gameObject.SetActive(false);
        }
        private void OnDisable() { _HideControlTip(); }
        public void _RefreshRemoteToggle()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            bool available = false;
            bool enabled = false;
            for (int i = 0; i < remoteObjects.Length; i++)
            {
                if (remoteObjects[i] == null) continue;
                available = true;
                if (remoteObjects[i].activeSelf) enabled = true;
            }
            if (remoteToggleButton != null && remoteToggleButton.activeSelf != available) remoteToggleButton.SetActive(available);
            if (remoteOffSlash != null && remoteOffSlash.activeSelf != !enabled) remoteOffSlash.SetActive(!enabled);
        }
        public void _RefreshVolume()
        {
            _RefreshRemoteToggle();
            if (activeTipTarget != null && !activeTipTarget.gameObject.activeInHierarchy) _HideControlTip();
            _RefreshPlaybackMode();
            if (connectionLabel != null && connectionLabel.gameObject.activeSelf) connectionLabel.gameObject.SetActive(false);
            if (volumeIcon != null) volumeIcon.sprite = adapter != null && adapter.localMuted ? mutedIcon : speakerIcon;
            if (transportIcon != null) transportIcon.sprite = adapter != null && adapter.localPlaying ? pauseIcon : playIcon;
            float value = adapter == null ? -1f : adapter.localVolume;
            if (volumeSlider != null) { volumeSlider.interactable = value >= 0f; if (value >= 0f) volumeSlider.SetValueWithoutNotify(value); }
            if (volumeLabel != null) volumeLabel.text = value < 0f ? "—" : Mathf.RoundToInt(value * 100f) + "%";
            if (modernPresentation) RefreshNowPlaying();
        }
        private void RefreshNowPlaying()
        {
            bool hasVideo = adapter != null && !VRCUrl.IsNullOrEmpty(adapter.localUrl);
            if (nowPlayingTitle != null && nowPlayingTitleCentered == hasVideo)
            {
                var bounds = nowPlayingTitle.transform.parent.name == "Now playing title viewport"
                    ? (RectTransform)nowPlayingTitle.transform.parent : nowPlayingTitle.rectTransform;
                var position = bounds.anchoredPosition;
                position.y += hasVideo ? -nowPlayingStandbyOffset : nowPlayingStandbyOffset;
                bounds.anchoredPosition = position;
                nowPlayingTitleCentered = !hasVideo;
            }
            if (nowPlayingStatus != null)
            {
                nowPlayingStatus.text = !hasVideo ? "" : adapter.localPlaying ? "NOW PLAYING" : "PAUSED";
                if (nowPlayingStatus.gameObject.activeSelf != hasVideo) nowPlayingStatus.gameObject.SetActive(hasVideo);
            }
            if (transportBackground != null) transportBackground.color = hasVideo ? transportActiveColor : transportStandbyColor;
            string title = "再生中の動画はありません";
            if (hasVideo)
            {
                title = string.IsNullOrEmpty(adapter.localTitle) ? adapter.localUrl.Get() : adapter.localTitle;
            }
            if (nowPlayingStatus != null) nowPlayingStatus.color = hasVideo ? accentColor : iconColor * new Color(1, 1, 1, .55f);
            if (transportIcon != null) transportIcon.color = hasVideo ? accentColor : iconColor * new Color(1, 1, 1, .55f);
            if (nowPlayingTitle != null) nowPlayingTitle.text = title.Replace("\r", " ").Replace("\n", " ").TrimEnd();
            if (nowPlayingTitle != null) nowPlayingTitle.color = hasVideo ? iconColor : iconColor * new Color(1, 1, 1, .55f);
        }
        private void SetSingleLine(Text label, string value)
        {
            if (label == null) return;
            if (modernPresentation && value != null) value = value.Replace("\r", " ").Replace("\n", " ");
            label.text = value;
            if (!modernPresentation || string.IsNullOrEmpty(value)) return;
            float width = label.rectTransform.rect.width;
            if (width <= 0 || label.preferredWidth <= width) return;
            int low = 0; int high = value.Length;
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                label.text = value.Substring(0, mid) + "…";
                if (label.preferredWidth <= width) low = mid; else high = mid - 1;
            }
            // Avoid ending a label on the first half of a UTF-16 pair.
            if (low > 0 && value[low - 1] >= '\uD800' && value[low - 1] <= '\uDBFF') low--;
            label.text = value.Substring(0, low) + "…";
        }
        public void _EnqueueVideo(int index)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue) return;
            int result = adapter == null ? PlaylistResult.Unavailable : adapter._EnqueueFrom(this, index);
            if (result == PlaylistResult.Ok) _CloseHistoryUrl();
            _RefreshQueue();
        }
        public void _ToggleQueue()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue || queuePanel == null) return;
            _CloseListPicker();
            HideUserList();
            queuePanel.SetActive(true);
            if (historyPanel != null) historyPanel.SetActive(false);
            if (historyTabImage != null) historyTabImage.color = normalColor;
            if (queueAddPanel != null) queueAddPanel.SetActive(false);
            if (videoScroll != null) videoScroll.gameObject.SetActive(false);
            selectedTab = -1; _RefreshTabInfo();
            if (queueTabImage != null) queueTabImage.color = selectedColor;
            for (int i = 0; i < tabImages.Length; i++) if (tabImages[i] != null) tabImages[i].color = normalColor;
            _RefreshQueue();
        }
        public void _OpenQueueAdd()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue || queueAddPanel == null) return;
            queueAddPanel.SetActive(true);
            _RefreshQueue();
        }
        public void _CloseQueueAdd()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || queueAddPanel == null) return;
            queueAddPanel.SetActive(false);
            _RefreshQueue();
        }
        public void _SubmitQueueUrl()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue || queueUrlInput == null) return;
            int result = adapter == null ? PlaylistResult.Unavailable : adapter._EnqueueUrl(queueUrlInput.GetUrl());
            if (result == PlaylistResult.Ok) { queueUrlInput.SetUrl(VRCUrl.Empty); _CloseQueueAdd(); }
            _RefreshQueue();
        }
        public void _QueueNextPage() { if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return; queuePage++; _RefreshQueue(); }
        public void _QueuePreviousPage() { if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return; queuePage--; _RefreshQueue(); }
        public void _ClearQueue()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue) return;
            if (adapter != null) adapter._ClearQueue();
            _RefreshQueue();
        }
        public void _StartQueuedPlayback()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue) return;
            if (adapter != null) adapter._PlayQueueNext();
        }
        public void _RemoveQueueSlot(int slot)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue || queueLabels.Length == 0) return;
            if (adapter != null) adapter._RemoveQueued(queuePage * queueLabels.Length + slot);
            _RefreshQueue();
        }
        public void _SkipQueuedPlayback()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue) return;
            if (adapter != null) adapter._SkipToNextQueued();
            _RefreshQueue();
        }
        public void _RefreshQueue()
        {
            int count = adapter == null ? 0 : adapter._QueueCount();
            if (queueEmptyState != null) queueEmptyState.SetActive(count == 0 && (queueAddPanel == null || !queueAddPanel.activeSelf));
            if (queueNextButton != null) queueNextButton.interactable = count > 0;
            if (queueButtonLabel != null) queueButtonLabel.text = "再生キュー";
            if (queueLabels.Length == 0) return;
            int pages = Mathf.Max(1, (count + queueLabels.Length - 1) / queueLabels.Length);
            queuePage = Mathf.Clamp(queuePage, 0, pages - 1);
            if (queuePageLabel != null) queuePageLabel.text = "";
            for (int i = 0; i < queueLabels.Length; i++)
            {
                int index = queuePage * queueLabels.Length + i;
                bool visible = index < count && (queueAddPanel == null || !queueAddPanel.activeSelf);
                if (i < queueRows.Length && queueRows[i] != null) queueRows[i].SetActive(visible);
                SetSingleLine(queueLabels[i], visible ? adapter._QueueDisplayTitle(index) : "");
            }
            _RefreshProgress();
        }
        public void _ToggleHistory()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableHistory || historyPanel == null) return;
            _CloseListPicker();
            HideUserList();
            selectedTab = -2; _RefreshTabInfo();
            historyPanel.SetActive(true);
            if (queuePanel != null) queuePanel.SetActive(false);
            if (videoScroll != null) videoScroll.gameObject.SetActive(false);
            if (queueAddPanel != null) queueAddPanel.SetActive(false);
            if (queueTabImage != null) queueTabImage.color = normalColor;
            if (historyTabImage != null) historyTabImage.color = selectedColor;
            for (int i = 0; i < tabImages.Length; i++) if (tabImages[i] != null) tabImages[i].color = normalColor;
            _RefreshHistory();
        }
        public void _HistoryNextPage() { if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return; historyPage++; _RefreshHistory(); }
        public void _HistoryPreviousPage() { if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return; historyPage--; _RefreshHistory(); }
        public void _PlayHistorySlot(int slot)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableHistory || adapter == null || slot < 0 || slot >= historyLabels.Length) return;
            int index = historyPage * historyLabels.Length + slot;
            if (index >= adapter._HistoryCount()) return;
            VRCUrl url = adapter._HistoryUrl(index);
            if (VRCUrl.IsNullOrEmpty(url)) return;
            string title = adapter._HistoryTitle(index);
            string copyUrl = adapter._HistoryCopyUrl(index);
            OpenDetails(-1, url, title, copyUrl, false);
        }
        private void OpenDetails(int index, VRCUrl url, string title, string displayUrl, bool fromUserList)
        {
            if (historyUrlPanel == null || detailUrlInput == null) return;
            if (VRCUrl.IsNullOrEmpty(url)) return;
            detailVideo = index; detailPlaybackUrl = url; detailName = title;
            detailFromUserList = fromUserList; RefreshDetailUserAction();
            if (detailTitle != null) detailTitle.text = title;
            if (modernPresentation) LayoutModernDetails();
            detailUrlInput.text = string.IsNullOrEmpty(displayUrl) ? url.Get() : displayUrl;
            if (detailQueueButton != null) detailQueueButton.SetActive(enableQueue);
            if (!historyUrlPanel.activeSelf)
            {
                var sourceList = fromUserList ? userPanel : historyPanel;
                if (index >= 0) sourceList = videoScroll != null ? videoScroll.gameObject : null;
                if (sourceList != null && sourceList.activeSelf &&
                    sourceList != historyUrlPanel && !historyUrlPanel.transform.IsChildOf(sourceList.transform))
                {
                    listBehindDetails = sourceList;
                    sourceList.SetActive(false);
                }
            }
            historyUrlPanel.transform.SetAsLastSibling();
            historyUrlPanel.SetActive(true);
            if (modernPresentation && detailContent != null)
            {
                var scroll = historyUrlPanel.GetComponent<ScrollRect>();
                if (scroll != null) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1; }
                _ScrollModernDetails();
            }
        }
        public void _PlayDetails()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || adapter == null) return;
            if (detailVideo >= 0) { PlayVideo(detailVideo); return; }
            RefreshSavedDetailTitle();
            int result = adapter._PlayUserUrl(detailPlaybackUrl, detailName);
            if (result == PlaylistResult.Ok) _CloseHistoryUrl();
        }
        public void _EnqueueDetails()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableQueue || adapter == null) return;
            if (detailVideo >= 0) { _EnqueueVideo(detailVideo); return; }
            RefreshSavedDetailTitle();
            int result = adapter._EnqueueTitledUrl(detailPlaybackUrl, detailName);
            if (result == PlaylistResult.Ok) _CloseHistoryUrl();
        }
        // Metadata can arrive while the details screen is already open.
        private void RefreshSavedDetailTitle()
        {
            if (!detailFromUserList || localUserData == null || VRCUrl.IsNullOrEmpty(detailPlaybackUrl)) return;
            for (int i = 0; i < localUserData._Count(); i++)
                if (!VRCUrl.IsNullOrEmpty(localUserData._Url(i)) && localUserData._Url(i).Get() == detailPlaybackUrl.Get())
                {
                    detailName = localUserData._Title(i);
                    if (detailTitle != null) detailTitle.text = detailName;
                    if (modernPresentation) LayoutModernDetails();
                    return;
                }
        }
        private void LayoutModernDetails()
        {
            if (detailTitle == null || detailContent == null || detailUrlInput == null) return;
            if (detailSourceLabel != null) detailSourceLabel.text = selectedTab >= 0 && selectedTab < tabNames.Length ? tabNames[selectedTab] : selectedTab == -3 ? "保存リスト" : "再生履歴";
            float titleHeight = Mathf.Max(30, detailTitle.preferredHeight);
            var rect = detailTitle.rectTransform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, titleHeight);
            float available = ((RectTransform)detailContent.parent).rect.height;
            detailContent.sizeDelta = new Vector2(detailContent.sizeDelta.x, Mathf.Max(available, 62 + titleHeight + 126));
            _ScrollModernDetails();
        }
        public void _ScrollModernDetails()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !modernPresentation || detailContent == null || detailTitle == null || detailUrlInput == null) return;
            float offset = detailContent.anchoredPosition.y;
            var rect = detailTitle.rectTransform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, offset - 56);
            float urlTop = 62 + rect.rect.height;
            rect = detailUrlInput.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, offset - urlTop);
            if (detailSourceLabel != null) { rect = detailSourceLabel.rectTransform; rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, offset - 18); }
            if (detailPlayButton != null) detailPlayButton.anchoredPosition = new Vector2(detailPlayButton.anchoredPosition.x, offset - urlTop - 64);
            if (detailQueueButton != null) { rect = detailQueueButton.GetComponent<RectTransform>(); rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, offset - urlTop - 64); }
            if (detailSelectButton != null) detailSelectButton.anchoredPosition = new Vector2(detailSelectButton.anchoredPosition.x, offset - urlTop - 8);
        }
        private void RefreshDetailUserAction()
        {
            bool show = detailFromUserList && enableUserList;
            if (detailRemoveButton != null) detailRemoveButton.SetActive(show);
            if (detailBackButton == null) return;
            float width = ((RectTransform)detailBackButton.parent).rect.width;
            detailBackButton.sizeDelta = new Vector2(show ? (width - 32) / 2 : width - 24, detailBackButton.sizeDelta.y);
            detailBackButton.anchoredPosition = new Vector2(show ? (width + 8) / 2 : 12, detailBackButton.anchoredPosition.y);
        }
        public void _RemoveUserDetails()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || !enableUserList || !detailFromUserList || historyUrlPanel == null || !historyUrlPanel.activeSelf) return;
            if (localUserData == null || !localUserData._Ready() || VRCUrl.IsNullOrEmpty(detailPlaybackUrl)) return;
            // Resolve by URL again so list changes cannot delete a different row.
            int index = -1;
            for (int i = 0; i < localUserData._Count(); i++)
                if (!VRCUrl.IsNullOrEmpty(localUserData._Url(i)) && localUserData._Url(i).Get() == detailPlaybackUrl.Get()) { index = i; break; }
            int result = index < 0 ? PlaylistResult.Invalid : localUserData._Remove(index);
            if (result == PlaylistResult.Ok) { _CloseHistoryUrl(); _RefreshUserList(); }
        }
        public void _FocusHistoryUrl()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || detailUrlInput == null) return;
            detailUrlInput.Select(); detailUrlInput.ActivateInputField();
        }
        public void _CloseHistoryUrl()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            detailFromUserList = false; RefreshDetailUserAction();
            if (detailUrlInput != null) detailUrlInput.DeactivateInputField();
            if (historyUrlPanel != null && historyUrlPanel.activeSelf) historyUrlPanel.SetActive(false);
            if (listBehindDetails != null)
            {
                var sourceList = listBehindDetails;
                listBehindDetails = null;
                sourceList.SetActive(true);
            }
        }
        public void _RefreshTabInfo()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            RefreshSidebarSelection();
            string name = "";
            string description = "";
            if (selectedTab >= 0)
            {
                if (tabNames != null && selectedTab < tabNames.Length) name = tabNames[selectedTab];
                if (tabDescriptions != null && selectedTab < tabDescriptions.Length) description = tabDescriptions[selectedTab];
            }
            else if (selectedTab == -1) name = QueueTitle;
            else if (selectedTab == -2) { name = HistoryTitle; description = HistoryDescription; }
            else if (selectedTab == -3) { name = SavedTitle; description = SavedDescription; }

            if (listPickerLabel != null)
                listPickerLabel.text = (string.IsNullOrEmpty(name) ? "リストを選択" : name) + "  ▾";
            if (descriptionLabel != null)
                descriptionLabel.text = string.IsNullOrEmpty(description) ? "" : description.Replace("\r", " ").Replace("\n", " ");
            if (videoListBackdrop != null && listPickerPanel == null)
            {
                bool showVideoList = selectedTab >= 0 && videoScroll != null &&
                    (videoScroll.gameObject.activeSelf || listBehindDetails == videoScroll.gameObject);
                videoListBackdrop.gameObject.SetActive(showVideoList);
                bool showSpecialHeader = videoListHeader != null &&
                    ((selectedTab == -1 && enableQueue && queuePanel != null) ||
                     (selectedTab == -2 && enableHistory && historyPanel != null) ||
                     (selectedTab == -3 && enableUserList && userPanel != null));
                bool showHeader = showVideoList || showSpecialHeader;
                if (videoListHeader != null) videoListHeader.gameObject.SetActive(showHeader);
                if (descriptionLabel != null) descriptionLabel.gameObject.SetActive(!showHeader);
                if (showHeader)
                {
                    UpdateVideoListHeader(name, description);
                }
            }
            if (loadingIcon != null)
            {
                bool show = selectedTab >= 0 && loadingTabs != null && selectedTab < loadingTabs.Length && loadingTabs[selectedTab];
                loadingIcon.SetActive(show);
                if (show && !loadingAnimationScheduled) { loadingAnimationScheduled = true; SendCustomEventDelayedSeconds(nameof(_AnimateLoading), .1f); }
            }
        }
        private void UpdateVideoListHeader(string title, string description)
        {
            if (videoListTitle == null || videoListDescription == null) return;
            title = string.IsNullOrEmpty(title) ? "" : title.Replace("\r", " ").Replace("\n", " ").Trim();
            description = string.IsNullOrEmpty(description) ? "" : description.Replace("\r", " ").Replace("\n", " ").Trim();
            bool showTitle = title.Length != 0;
            bool showDescription = description.Length != 0;
            videoListTitle.gameObject.SetActive(showTitle);
            videoListDescription.gameObject.SetActive(showDescription);
            SetSingleLine(videoListTitle, title);
            SetSingleLine(videoListDescription, description);
            if (videoListHeader != null)
            {
                var titleRect = videoListTitle.rectTransform;
                var subtitleRect = videoListDescription.rectTransform;
                titleRect.anchoredPosition = new Vector2(titleRect.anchoredPosition.x, showDescription ? -7f : -14f);
                subtitleRect.anchoredPosition = new Vector2(subtitleRect.anchoredPosition.x, showTitle ? -29f : -16f);
                return;
            }
            var descriptionRect = videoListDescription.rectTransform;
            descriptionRect.anchoredPosition = new Vector2(descriptionRect.anchoredPosition.x, showTitle ? -30f : -8f);
            var scroll = (RectTransform)videoScroll.transform;
            float headerHeight = 12f + (showTitle ? 22f : 0f) + (showDescription ? 18f : 0f);
            scroll.offsetMax = new Vector2(scroll.offsetMax.x, videoListBackdrop.offsetMax.y - headerHeight);
        }
        private void RefreshSidebarSelection()
        {
            if (!modernPresentation) return;
            for (int i = 0; i < sidebarRows.Length; i++)
            {
                bool selected = i == 0 ? selectedTab == -1 : i == 1 ? selectedTab == -2 : i == 2 ? selectedTab == -3 : selectedTab == i - 3;
                Color color = selected ? accentColor : sidebarMutedColor;
                if (sidebarRows[i] != null) sidebarRows[i].color = selected ? sidebarSelectedColor : Color.clear;
                if (i < sidebarLabels.Length && sidebarLabels[i] != null)
                {
                    sidebarLabels[i].color = color;
                    sidebarLabels[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
                }
                if (i < sidebarIcons.Length && sidebarIcons[i] != null) sidebarIcons[i].color = color;
                if (i < sidebarMarkers.Length && sidebarMarkers[i] != null) sidebarMarkers[i].SetActive(selected);
            }
        }
        public void _ToggleListPicker()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || listPickerPanel == null) return;
            bool show = !listPickerPanel.activeSelf;
            if (show) listPickerPanel.transform.SetAsLastSibling();
            listPickerPanel.SetActive(show);
        }
        public void _CloseListPicker()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || listPickerPanel == null) return;
            listPickerPanel.SetActive(false);
        }
        public void _AnimateLoading()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (loadingIcon == null || !loadingIcon.activeInHierarchy) { loadingAnimationScheduled = false; return; }
            var icon = loadingIcon.transform;
            var rect = loadingIcon.GetComponent<RectTransform>();
            // Older Compact layouts use a corner pivot. Keep the visual center fixed during rotation.
            Vector3 center = rect == null ? Vector3.zero : rect.TransformPoint(rect.rect.center);
            icon.Rotate(0f, 0f, -30f);
            if (rect != null) rect.position += center - rect.TransformPoint(rect.rect.center);
            SendCustomEventDelayedSeconds(nameof(_AnimateLoading), .1f);
        }
        public void _RefreshHistory()
        {
            int count = adapter == null ? 0 : adapter._HistoryCount();
            if (historyButtonLabel != null) historyButtonLabel.text = "再生履歴";
            if (historyLabels.Length == 0) return;
            int pages = Mathf.Max(1, (count + historyLabels.Length - 1) / historyLabels.Length);
            historyPage = Mathf.Clamp(historyPage, 0, pages - 1);
            if (historyPageLabel != null) historyPageLabel.text = "";
            for (int i = 0; i < historyLabels.Length; i++)
            {
                int index = historyPage * historyLabels.Length + i;
                if (i < historyRows.Length && historyRows[i] != null) historyRows[i].SetActive(index < count);
                SetSingleLine(historyLabels[i], index < count ? adapter._HistoryDisplayTitle(index) : "");
            }
        }
        public bool _EntryVisible(int index) { return hiddenEntries == null || index >= hiddenEntries.Length || !hiddenEntries[index]; }
        public void _RefreshVisibleEntries()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            _RefreshProgress();
            if (videoPoolRows.Length > 0) { RefreshPooledEntries(); return; }
            if (videoTopSpacer != null && videoBottomSpacer != null && videoScroll != null && videoScroll.content != null)
            {
                var layout = videoScroll.content.GetComponent<VerticalLayoutGroup>();
                if (layout != null && layout.enabled)
                {
                    if (windowEntries == null || windowEntries.Length != videoImages.Length)
                    {
                        windowEntries = new int[videoImages.Length];
                        windowOffsets = new float[videoImages.Length];
                        windowHeights = new float[videoImages.Length];
                    }
                    windowCount = 0; windowFirst = -1; windowLast = -1; windowTab = selectedTab;
                    windowSpacing = layout.spacing;
                    float offset = videoWindowPaddingTop;
                    // Build the selected tab once. Scroll callbacks only search these cached offsets.
                    for (int i = 0; i < videoImages.Length; i++)
                    {
                        if (videoImages[i] == null) continue;
                        videoImages[i].gameObject.SetActive(false);
                        if (selectedTab < 0 || i >= videoTabs.Length || videoTabs[i] != selectedTab || !_EntryVisible(i)) continue;
                        var rect = videoImages[i].rectTransform;
                        // LayoutUtility ignores inactive behaviours, but offscreen rows are deliberately inactive.
                        var element = videoImages[i].GetComponent<LayoutElement>();
                        float height = layout.childControlHeight && element != null
                            ? Mathf.Max(element.minHeight, element.preferredHeight) : rect.rect.height;
                        if (height < 0f) height = rect.rect.height;
                        height = Mathf.Max(1f, height);
                        windowEntries[windowCount] = i;
                        windowOffsets[windowCount] = offset;
                        windowHeights[windowCount] = height;
                        offset += height + windowSpacing;
                        windowCount++;
                    }
                    windowRowsEnd = windowCount > 0 ? offset - windowSpacing : offset;
                    _RefreshVideoWindow();
                    return;
                }
            }
            // Older, unmigrated instances remain usable.
            for (int i = 0; i < videoImages.Length; i++) if (videoImages[i] != null)
                videoImages[i].gameObject.SetActive(selectedTab >= 0 && i < videoTabs.Length && videoTabs[i] == selectedTab && _EntryVisible(i));
            ScheduleVisibleTitles();
        }

        private bool visibleTitlesScheduled;
        private void ScheduleVisibleTitles()
        {
            if (!modernPresentation || visibleTitlesScheduled) return;
            visibleTitlesScheduled = true;
            // Inactive rows retain their old width until the layout pass after activation.
            SendCustomEventDelayedFrames(nameof(_RefreshVisibleTitles), 1);
        }
        public void _RefreshVisibleTitles()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            visibleTitlesScheduled = false;
            if (videoPoolRows.Length > 0)
            {
                if (poolEntries == null) return;
                for (int r = 0; r < poolEntries.Length && r < videoPoolLabels.Length; r++)
                {
                    int entry = poolEntries[r];
                    if (entry >= 0 && entry < titles.Length && videoPoolLabels[r] != null && videoPoolLabels[r].gameObject.activeInHierarchy)
                        SetSingleLine(videoPoolLabels[r], titles[entry]);
                }
                return;
            }
            for (int i = 0; i < videoLabels.Length && i < titles.Length && i < videoTabs.Length; i++)
                if (videoLabels[i] != null && videoLabels[i].gameObject.activeInHierarchy && videoTabs[i] == selectedTab)
                    SetSingleLine(videoLabels[i], titles[i]);
        }

        // Wired to ScrollRect.onValueChanged as a local SendCustomEvent, preserving other listeners.
        public void _RefreshVideoWindow()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || windowEntries == null || windowTab != selectedTab || videoTopSpacer == null || videoBottomSpacer == null) return;
            if (videoPoolRows.Length > 0) { RefreshPooledWindow(); return; }
            if (windowCount == 0)
            {
                videoTopSpacer.gameObject.SetActive(false); videoBottomSpacer.gameObject.SetActive(false);
                return;
            }
            float top = Mathf.Max(0f, videoScroll.content.anchoredPosition.y);
            float height = videoScroll.viewport != null ? videoScroll.viewport.rect.height : 0f;
            if (height <= 0f) height = ((RectTransform)videoScroll.transform).rect.height;
            float bottom = top + Mathf.Max(1f, height);
            int lo = 0, hi = windowCount;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (windowOffsets[mid] + windowHeights[mid] < top) lo = mid + 1; else hi = mid;
            }
            int first = Mathf.Max(0, Mathf.Min(windowCount - 1, lo) - 5);
            lo = 0; hi = windowCount;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (windowOffsets[mid] <= bottom) lo = mid + 1; else hi = mid;
            }
            int last = Mathf.Min(windowCount - 1, Mathf.Max(0, lo - 1) + 5);
            if (first == windowFirst && last == windowLast) return;
            for (int i = windowFirst; i >= 0 && i <= windowLast; i++)
                if (i < first || i > last) videoImages[windowEntries[i]].gameObject.SetActive(false);
            for (int i = first; i <= last; i++)
                if (i < windowFirst || i > windowLast) videoImages[windowEntries[i]].gameObject.SetActive(true);
            videoTopSpacer.preferredHeight = first > 0 ? Mathf.Max(0f, windowOffsets[first] - windowOffsets[0] - windowSpacing) : 0f;
            videoBottomSpacer.preferredHeight = last < windowCount - 1 ? Mathf.Max(0f, windowRowsEnd - windowOffsets[last] - windowHeights[last] - windowSpacing) : 0f;
            videoTopSpacer.gameObject.SetActive(first > 0);
            videoBottomSpacer.gameObject.SetActive(last < windowCount - 1);
            windowFirst = first; windowLast = last;
            ScheduleVisibleTitles();
        }

        // Collects the selected tab's entries. Pool rows share one height, so offsets are computed.
        private void RefreshPooledEntries()
        {
            if (videoScroll == null || videoScroll.content == null || videoTopSpacer == null || videoBottomSpacer == null) return;
            var layout = videoScroll.content.GetComponent<VerticalLayoutGroup>();
            windowSpacing = layout != null ? layout.spacing : 0f;
            int rows = videoPoolRows.Length;
            if (poolEntries == null || poolEntries.Length != rows)
            {
                poolEntries = new int[rows];
                poolOrder = new int[rows];
                for (int r = 0; r < rows; r++) { poolEntries[r] = -1; poolOrder[r] = r; }
            }
            if (windowEntries == null || windowEntries.Length != titles.Length) windowEntries = new int[titles.Length];
            windowCount = 0; windowTab = selectedTab;
            if (selectedTab >= 0)
                for (int i = 0; i < titles.Length && i < videoTabs.Length; i++)
                {
                    if (videoTabs[i] != selectedTab || !_EntryVisible(i)) continue;
                    windowEntries[windowCount] = i;
                    windowCount++;
                }
            float height = 0f;
            for (int r = 0; r < rows && height <= 0f; r++)
            {
                if (videoPoolRows[r] == null) continue;
                var element = videoPoolRows[r].GetComponent<LayoutElement>();
                height = layout != null && layout.childControlHeight && element != null
                    ? Mathf.Max(element.minHeight, element.preferredHeight) : videoPoolRows[r].rectTransform.rect.height;
                if (height <= 0f) height = videoPoolRows[r].rectTransform.rect.height;
            }
            poolStride = Mathf.Max(1f, height) + windowSpacing;
            // Rebind every row: titles or hidden entries may have changed for the same window.
            poolFirst = -1;
            _RefreshVideoWindow();
            ScheduleVisibleTitles();
        }

        private void RefreshPooledWindow()
        {
            int rows = videoPoolRows.Length;
            if (poolEntries == null || poolEntries.Length != rows) return;
            int first = 0;
            if (windowCount > rows)
            {
                float top = Mathf.Max(0f, videoScroll.content.anchoredPosition.y) - videoWindowPaddingTop;
                first = Mathf.Clamp(Mathf.FloorToInt(top / poolStride) - VideoPoolMargin, 0, windowCount - rows);
            }
            if (first == poolFirst) return;
            int shift = first - poolFirst;
            if (poolFirst < 0 || shift >= rows || shift <= -rows)
            {
                for (int p = 0; p < rows; p++) BindPoolRow(poolOrder[p], first + p);
            }
            else if (shift > 0)
            {
                // Rows that left the top move below the others; only those are rebound.
                for (int k = 0; k < shift; k++)
                {
                    int row = poolOrder[0];
                    for (int p = 0; p < rows - 1; p++) poolOrder[p] = poolOrder[p + 1];
                    poolOrder[rows - 1] = row;
                    if (videoPoolRows[row] != null) videoPoolRows[row].transform.SetSiblingIndex(videoBottomSpacer.transform.GetSiblingIndex() - 1);
                    BindPoolRow(row, first + rows - shift + k);
                }
            }
            else
            {
                for (int k = 0; k < -shift; k++)
                {
                    int row = poolOrder[rows - 1];
                    for (int p = rows - 1; p > 0; p--) poolOrder[p] = poolOrder[p - 1];
                    poolOrder[0] = row;
                    if (videoPoolRows[row] != null) videoPoolRows[row].transform.SetSiblingIndex(videoTopSpacer.transform.GetSiblingIndex() + 1);
                    BindPoolRow(row, first - shift - 1 - k);
                }
            }
            int after = windowCount - Mathf.Min(windowCount, first + rows);
            videoTopSpacer.preferredHeight = first > 0 ? Mathf.Max(0f, first * poolStride - windowSpacing) : 0f;
            videoBottomSpacer.preferredHeight = after > 0 ? Mathf.Max(0f, after * poolStride - windowSpacing) : 0f;
            videoTopSpacer.gameObject.SetActive(first > 0);
            videoBottomSpacer.gameObject.SetActive(after > 0);
            poolFirst = first;
        }

        private void BindPoolRow(int row, int slot)
        {
            var image = videoPoolRows[row];
            if (image == null) return;
            int entry = slot >= 0 && slot < windowCount ? windowEntries[slot] : -1;
            poolEntries[row] = entry;
            bool visible = entry >= 0;
            if (image.gameObject.activeSelf != visible) image.gameObject.SetActive(visible);
            if (!visible) return;
            image.color = entry == selectedVideo ? selectedColor : normalColor;
            if (row < videoPoolButtons.Length && videoPoolButtons[row] != null) videoPoolButtons[row].index = entry;
            if (row < videoPoolLabels.Length) SetSingleLine(videoPoolLabels[row], entry < titles.Length ? titles[entry] : "");
        }
        private bool progressInitialized;
        public void _RefreshProgress()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (!progressInitialized)
            {
                progressInitialized = true;
                for (int i = 0; i < videoProgress.Length; i++) if (videoProgress[i] != null) videoProgress[i].gameObject.SetActive(false);
                for (int i = 0; i < queueProgress.Length; i++) if (queueProgress[i] != null) queueProgress[i].gameObject.SetActive(false);
            }
            float progress = adapter == null ? -1f : adapter.localProgress;
            bool visible = adapter != null && !VRCUrl.IsNullOrEmpty(adapter.localUrl) &&
                progress >= 0f && !float.IsNaN(progress) && !float.IsInfinity(progress);
            if (nowPlayingProgressTrack != null) nowPlayingProgressTrack.SetActive(visible);
            if (nowPlayingProgress != null) nowPlayingProgress.fillAmount = visible ? Mathf.Clamp01(progress) : 0f;
        }
        public void _ChangeVolume()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || volumeSlider == null) return;
            if (adapter != null) adapter._ChangeLocalVolume(Mathf.Clamp01(volumeSlider.value));
            _RefreshVolume();
        }
        public void _ToggleMute()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (adapter != null) adapter._ChangeLocalMute(!adapter._GetMute());
            _RefreshVolume();
        }
        public void _TogglePlayback()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (adapter != null && adapter._IsPlaybackRunning()) _StopPlayback(); else _StartPlayback();
            _RefreshVolume();
        }
        public void _StopPlayback()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (adapter != null) adapter._ChangeLocalPlayback(true);
        }
        public void _StartPlayback()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (adapter != null) adapter._ChangeLocalPlayback(false);
        }

        public void _SelectTab(int index)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            _CloseListPicker();
            HideUserList();
            if (queuePanel != null) queuePanel.SetActive(false);
            if (historyPanel != null) historyPanel.SetActive(false);
            if (historyTabImage != null) historyTabImage.color = normalColor;
            if (queueAddPanel != null) queueAddPanel.SetActive(false);
            if (videoScroll != null) videoScroll.gameObject.SetActive(true);
            if (queueTabImage != null) queueTabImage.color = normalColor;
            if (tabNames == null || tabNames.Length == 0) return;
            if (index < 0 || index >= tabNames.Length) return;
            selectedTab = index;
            _RefreshPlaybackMode();
            for (int i = 0; i < tabImages.Length; i++)
                if (tabImages[i] != null) tabImages[i].color = i == index ? selectedColor : normalColor;
            if (videoScroll != null) { videoScroll.StopMovement(); videoScroll.verticalNormalizedPosition = 1; }
            _RefreshVisibleEntries();
            // Scroll bounds may not exist until the first Canvas layout completes.
            SendCustomEventDelayedFrames(nameof(_ResetVideoScroll), 1);
            for (int i = 0; i < extensions.Length; i++) if (extensions[i] != null) extensions[i]._OnSelectionChanged(index);
            _RefreshTabInfo();
        }

        public void _ResetVideoScroll()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || videoScroll == null) return;
            videoScroll.StopMovement();
            if (videoScroll.content != null) videoScroll.content.anchoredPosition = new Vector2(videoScroll.content.anchoredPosition.x, 0f);
            videoScroll.verticalNormalizedPosition = 1f;
            _RefreshVideoWindow();
        }

        public void _SelectVideo(int index)
        {
            if (!CanSelectVideo(index)) return;
            string display = resolvedUrls != null && index < resolvedUrls.Length ? resolvedUrls[index] : "";
            OpenDetails(index, urls[index], titles[index], display, false);
        }
        public void _PlayVideoDirect(int index)
        {
            if (!CanSelectVideo(index)) return;
            PlayVideo(index);
        }
        private bool CanSelectVideo(int index)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || index < 0 || index >= urls.Length || index >= titles.Length || !_EntryVisible(index)) return false;
            if (selectedTab >= 0 && loadingTabs != null && selectedTab < loadingTabs.Length && loadingTabs[selectedTab]) return false;
            // Dynamic entries become actionable only after their title and resolved URL arrive.
            return index >= dynamicTitleIndices.Length || dynamicTitleIndices[index] < 0 ||
                (resolvedUrls != null && index < resolvedUrls.Length && !string.IsNullOrEmpty(resolvedUrls[index]));
        }
        private void PlayVideo(int index)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (urls == null || titles == null || index < 0 || index >= urls.Length || index >= titles.Length) return;
            if (VRCUrl.IsNullOrEmpty(urls[index])) return;
            string raw = urls[index].Get();
            if (!PlaylistLimits.IsHttpUrl(raw)) return;
            if (adapter == null || !adapter._Available()) return;
            if (adapter._PlayFrom(this, index) != PlaylistResult.Ok) return;
            _CloseHistoryUrl();
            _ShowSequenceSelection(index);
        }
        public void _ShowSequenceSelection(int index)
        {
            selectedVideo = index;
            for (int i = 0; i < videoImages.Length; i++)
                if (videoImages[i] != null) videoImages[i].color = i == selectedVideo ? selectedColor : normalColor;
            if (poolEntries != null)
                for (int r = 0; r < poolEntries.Length && r < videoPoolRows.Length; r++)
                    if (videoPoolRows[r] != null && poolEntries[r] >= 0) videoPoolRows[r].color = poolEntries[r] == selectedVideo ? selectedColor : normalColor;
            _RefreshProgress();
        }
        // Status messages are not shown (playlist spec). Kept for callers in optional extensions.
        public void _SequenceStatus(string message) { }
        public int _NextVideoInTab(int current)
        {
            if (current < 0 || current >= videoTabs.Length) return -1;
            int tab = videoTabs[current];
            for (int i = current + 1; i < videoTabs.Length; i++)
            {
                if (videoTabs[i] != tab || !_EntryVisible(i)) continue;
                if (i >= urls.Length || i >= titles.Length || VRCUrl.IsNullOrEmpty(urls[i])) continue;
                string raw = urls[i].Get();
                if (PlaylistLimits.IsHttpUrl(raw)) return i;
            }
            return -1;
        }
        public int _SelectedTab() { return selectedTab < 0 ? 0 : selectedTab; }
        public int _StepTab(int direction)
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall || tabNames == null || tabNames.Length == 0) return PlaylistResult.NoTarget;
            // From a special list (queue, history, saved), step into the first or last regular tab.
            int next = selectedTab < 0 ? (direction < 0 ? tabNames.Length - 1 : 0) : (selectedTab + (direction < 0 ? -1 : 1) + tabNames.Length) % tabNames.Length;
            _SelectTab(next);
            return PlaylistResult.Ok;
        }
        public void _RefreshPlaybackMode()
        {
            bool random = adapter != null ? adapter._IsRandomMode(this, selectedTab)
                : randomTabs != null && selectedTab >= 0 && selectedTab < randomTabs.Length && randomTabs[selectedTab];
            bool repeat = adapter != null && adapter._IsRepeatMode();
            if (playbackModeIcon != null) { playbackModeIcon.sprite = repeat ? repeatIcon : random ? randomIcon : orderedIcon; playbackModeIcon.color = repeat || random ? accentColor : iconColor; }
            if (playbackModeLabel != null) playbackModeLabel.text = repeat ? "1動画リピート" : random ? "ランダム再生" : "順番再生";
        }
        public void _TogglePlaybackMode()
        {
            if (VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall) return;
            if (adapter != null) adapter._TogglePlaybackMode(this, selectedTab);
            _RefreshPlaybackMode();
        }
    }
}
