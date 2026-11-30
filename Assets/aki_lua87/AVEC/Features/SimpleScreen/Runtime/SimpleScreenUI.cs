using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using aki_lua87.CommonVideoPlaylist;

namespace aki_lua87.AVEC.SimpleScreen
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class SimpleScreenUI : UdonSharpBehaviour
    {
        public SimpleScreenPlayer player;
        public CanvasGroup panel;
        public Slider seek;
        public Slider volume;
        public VRCUrlInputField urlInput;
        public Text timeLabel;
        public Text volumeLabel;
        public Text statusLabel;
        public Image muteIcon;
        public Sprite soundSprite;
        public Sprite mutedSprite;
        public Text titleLabel;
        public Text durationLabel;
        public Image transportIcon;
        public Sprite playSprite;
        public Sprite pauseSprite;
        public Button syncButton;
        public Text loadingLabel;
        public CanvasGroup playlistPanel;
        public BoxCollider playlistCollider;
        [Min(0)] public float hideDelay = .5f;
        [Min(0)] public float fadeDuration = .5f;
        private bool hovered;
        private bool playlistHovered;
        private float exitedAt = -1f;
        private bool seeking;
        private bool refreshing;
        private float lastSubmit = -100f;
        private string feedback = "";
        private float feedbackUntil;
        private void Start()
        {
            SetPlaylistVisible(false);
            _Refresh(); SetVisible(false);
            SendCustomEventDelayedSeconds(nameof(_Poll), .2f);
        }
        public void _PointerEnter()
        {
            if (NetworkCalling.InNetworkCall) return;
            hovered = true;
            ShowControls();
        }
        public void _PointerExit()
        {
            if (NetworkCalling.InNetworkCall) return;
            hovered = false;
            if (!playlistHovered) BeginHide();
        }
        public void _PlaylistPointerEnter()
        {
            if (NetworkCalling.InNetworkCall || !PlaylistOpen()) return;
            playlistHovered = true;
            ShowControls();
        }
        public void _PlaylistPointerExit()
        {
            if (NetworkCalling.InNetworkCall) return;
            playlistHovered = false;
            if (!hovered) BeginHide();
        }
        private void ShowControls()
        {
            exitedAt = -1f;
            _Refresh();
            SetVisible(true);
            if (PlaylistOpen()) playlistPanel.alpha = 1f;
        }
        private void BeginHide()
        {
            exitedAt = Time.unscaledTime;
            if (panel != null && !PlaylistOpen()) { panel.interactable = false; panel.blocksRaycasts = false; }
        }
        private void OnDisable() { hovered = false; exitedAt = -1f; SetPlaylistVisible(false); SetVisible(false); }
        private bool PlaylistOpen() { return playlistPanel != null && playlistPanel.interactable; }
        private void SetPlaylistVisible(bool visible)
        {
            if (playlistPanel == null) return;
            if (!visible) playlistHovered = false;
            playlistPanel.alpha = visible ? 1f : 0f;
            playlistPanel.interactable = visible;
            playlistPanel.blocksRaycasts = visible;
            if (playlistCollider != null) playlistCollider.enabled = visible;
        }
        public void _TogglePlaylist()
        {
            if (NetworkCalling.InNetworkCall || playlistPanel == null) return;
            if (PlaylistOpen()) { _ClosePlaylist(); return; }
            SetPlaylistVisible(true);
            ShowControls();
        }
        public void _ClosePlaylist()
        {
            if (NetworkCalling.InNetworkCall || !PlaylistOpen()) return;
            SetPlaylistVisible(false);
            if (!hovered) BeginHide();
        }
        private void Update()
        {
            if (hovered || playlistHovered || exitedAt < 0f || panel == null) return;
            float elapsed = Time.unscaledTime - exitedAt - Mathf.Max(0f, hideDelay);
            if (elapsed < 0f) return;
            float alpha = fadeDuration <= 0f ? 0f : Mathf.Clamp01(1f - elapsed / fadeDuration);
            panel.alpha = alpha;
            if (PlaylistOpen()) playlistPanel.alpha = alpha;
            if (alpha > 0f) return;
            SetPlaylistVisible(false);
            SetVisible(false);
            exitedAt = -1f;
        }
        public void _BeginDrag() { if (!NetworkCalling.InNetworkCall) _Refresh(); }
        public void _EndDrag() { if (!NetworkCalling.InNetworkCall) _Refresh(); }
        public void _BeginSeek() { if (NetworkCalling.InNetworkCall) return; seeking = true; _BeginDrag(); }
        public void _EndSeek()
        {
            if (NetworkCalling.InNetworkCall) return;
            if (seeking && player != null && seek != null) Feedback(player._Seek(seek.value));
            seeking = false; _EndDrag();
        }
        public void _SeekChanged()
        {
            if (NetworkCalling.InNetworkCall || refreshing || seeking || player == null || seek == null) return;
            Feedback(player._Seek(seek.value));
        }
        public void _VolumeChanged()
        {
            if (NetworkCalling.InNetworkCall || refreshing || player == null || volume == null) return;
            player._SetVolume(volume.value);
        }
        public void _ToggleMute()
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            player._SetMute(!player._Muted());
        }
        public void _BeginInput() { if (!NetworkCalling.InNetworkCall) { feedback = ""; _Refresh(); } }
        public void _TogglePlayback()
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            Feedback(player._Pause(player._Playing()));
        }
        public void _Stop()
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            Feedback(player._Stop());
        }
        public void _Resync()
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            int result = player._Resync();
            Feedback(result);
            if (result == PlaylistResult.Ok) { feedback = "Synced to owner"; feedbackUntil = Time.realtimeSinceStartup + 2f; _Refresh(); }
        }
        public void _SubmitUrl()
        {
            if (NetworkCalling.InNetworkCall || player == null || urlInput == null || player._Loading()) return;
            if (urlInput.wasCanceled || Time.realtimeSinceStartup - lastSubmit < .5f) return;
            var url = urlInput.GetUrl();
            if (VRC.SDKBase.VRCUrl.IsNullOrEmpty(url)) return;
            lastSubmit = Time.realtimeSinceStartup;
            urlInput.SetUrl(VRC.SDKBase.VRCUrl.Empty);
            // Use the adapter entrypoint to cancel the previous playlist sequence and record history.
            Feedback(player.adapter != null ? player.adapter._PlayUserUrl(url, url.Get()) : player._Load(url));
        }
        private void Feedback(int result)
        {
            feedback = result == PlaylistResult.Ok ? "" : result == PlaylistResult.Denied ? "Playback is locked" : result == PlaylistResult.Busy ? "Please wait before loading another URL" : result == PlaylistResult.Invalid ? "Check URL" : result == PlaylistResult.NoTarget ? "Not available for this video" : "Player unavailable";
            feedbackUntil = Time.realtimeSinceStartup + 4f; _Refresh();
        }
        private string Clock(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return total >= 3600 ? (total / 3600) + ":" + ((total / 60) % 60).ToString("D2") + ":" + (total % 60).ToString("D2") : (total / 60) + ":" + (total % 60).ToString("D2");
        }
        public void _Refresh()
        {
            if (NetworkCalling.InNetworkCall || player == null) return;
            refreshing = true;
            bool loading = player._Loading();
            if (urlInput != null)
            {
                urlInput.interactable = !loading;
                if (loadingLabel != null)
                {
                    loadingLabel.gameObject.SetActive(loading);
                    if (urlInput.textComponent != null) urlInput.textComponent.enabled = !loading;
                    if (urlInput.placeholder != null) urlInput.placeholder.enabled = !loading;
                }
            }
            if (volume != null) volume.SetValueWithoutNotify(player._Volume());
            if (volumeLabel != null) volumeLabel.text = Mathf.RoundToInt(player._Volume() * 100f) + "%";
            if (muteIcon != null) muteIcon.sprite = player._Muted() ? mutedSprite : soundSprite;
            bool canSeek = player._Seekable();
            if (seek != null) { seek.interactable = canSeek && player._CanControl(); if (!seeking) seek.SetValueWithoutNotify(canSeek ? player._Progress() : 0f); }
            string position = canSeek ? Clock(seeking && seek != null ? seek.value * player._Duration() : player._Position()) : player._Ready() ? "LIVE" : "--:--";
            string duration = canSeek ? Clock(player._Duration()) : "--:--";
            if (timeLabel != null) timeLabel.text = durationLabel != null ? position : position + " / " + duration;
            if (durationLabel != null) durationLabel.text = duration;
            if (transportIcon != null) transportIcon.sprite = player._Playing() ? pauseSprite : playSprite;
            if (syncButton != null) syncButton.interactable = canSeek;
            if (titleLabel != null)
            {
                var url = player._Url();
                string title = VRC.SDKBase.VRCUrl.IsNullOrEmpty(url) ? "AVEC-PLAYER" : url.Get();
                var adapter = player.adapter;
                if (adapter != null && !VRC.SDKBase.VRCUrl.IsNullOrEmpty(adapter.localUrl) &&
                    !VRC.SDKBase.VRCUrl.IsNullOrEmpty(url) && adapter.localUrl.Get() == url.Get() && !string.IsNullOrEmpty(adapter.localTitle))
                    title = adapter.localTitle;
                titleLabel.text = title.Replace("\r", " ").Replace("\n", " ").TrimEnd();
            }
            if (statusLabel != null) statusLabel.text = Time.realtimeSinceStartup < feedbackUntil && feedback != "" ? feedback :
                titleLabel == null || player._Failed() ? player._Status() : "";
            refreshing = false;
        }
        private void SetVisible(bool value)
        {
            if (panel == null) return;
            panel.alpha = value ? 1f : 0f; panel.interactable = value; panel.blocksRaycasts = value;
        }
        public void _Poll()
        {
            if (NetworkCalling.InNetworkCall) return;
            if (hovered || playlistHovered) _Refresh();
            SendCustomEventDelayedSeconds(nameof(_Poll), .2f);
        }
    }
}
