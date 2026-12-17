using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class VideoControls : MonoBehaviour
{
    [Header("Video & audio")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private AudioSource audioSource;

    [Header("Inspector UI")]
    [SerializeField] private Slider timeline;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Text currentTime;
    [SerializeField] private Text totalTime;
    [SerializeField] private Text volumeText;
    [SerializeField] private Text playLabel;
    [SerializeField] private Text muteLabel;
    [SerializeField] private Text loopLabel;
    [SerializeField] private Text cursorHint;

    [Header("Playback settings")]
    [SerializeField] private float seekSeconds = 10f;

    [SerializeField, HideInInspector] private int layoutVersion;

    private bool pendingSeek;
    private float preview;
    private float seekDeadline;
    private float protectTimelineUntil;

    private void Start()
    {
        if (videoPlayer == null)
            videoPlayer = FindFirstObjectByType<VideoPlayer>();
        if (audioSource == null && videoPlayer != null)
            audioSource = videoPlayer.GetComponent<AudioSource>();

        if (volumeSlider != null)
            volumeSlider.SetValueWithoutNotify(GetVolume());
    }

    private void Update()
    {
        if (videoPlayer == null)
            return;

        if (Input.GetKeyDown(KeyCode.K)) TogglePlayback();
        if (Input.GetKeyDown(KeyCode.M)) ToggleMute();
        if (Input.GetKeyDown(KeyCode.J)) SeekBackward();
        if (Input.GetKeyDown(KeyCode.L)) SeekForward();
        if (Input.GetKeyDown(KeyCode.R)) Replay();
        if (Input.GetKeyDown(KeyCode.O)) ToggleLoop();

        bool canSeek = videoPlayer.isPrepared && videoPlayer.canSetTime &&
            videoPlayer.length > 0;
        if (timeline != null)
            timeline.interactable = canSeek;

        double duration = videoPlayer.isPrepared ? videoPlayer.length : 0.0;
        if (pendingSeek && Time.unscaledTime >= seekDeadline &&
            !Input.GetMouseButton(0))
        {
            pendingSeek = false;
            SeekTo(preview * duration);
        }

        if (timeline != null && !pendingSeek && Time.unscaledTime >= protectTimelineUntil)
            timeline.SetValueWithoutNotify(duration > 0 ?
                Mathf.Clamp01((float)(videoPlayer.time / duration)) : 0f);

        if (currentTime != null)
            currentTime.text = FormatTime(pendingSeek ? preview * duration : videoPlayer.time);
        if (totalTime != null)
            totalTime.text = FormatTime(duration);
        if (playLabel != null)
            playLabel.text = videoPlayer.isPlaying ? "K  Tạm dừng" : "K  Phát tiếp";
        if (muteLabel != null)
            muteLabel.text = IsMuted() ? "M  Bật tiếng" : "M  Tắt tiếng";
        if (loopLabel != null)
            loopLabel.text = videoPlayer.isLooping ? "O  Lặp: Bật" : "O  Lặp: Tắt";
        if (volumeSlider != null)
            volumeSlider.SetValueWithoutNotify(GetVolume());
        if (volumeText != null)
            volumeText.text = Mathf.RoundToInt(GetVolume() * 100f) + "%";
        if (cursorHint != null)
            cursorHint.text = Cursor.lockState == CursorLockMode.Locked ?
                "ESC / TAB: mở chuột" : "ESC / TAB: quay lại góc nhìn";
    }

    // The following methods are wired to real Button and Slider events in the scene.
    public void TogglePlayback()
    {
        if (videoPlayer == null) return;
        if (videoPlayer.isPlaying) videoPlayer.Pause();
        else videoPlayer.Play();
    }

    public void ToggleLoop()
    {
        if (videoPlayer == null) return;
        videoPlayer.isLooping = !videoPlayer.isLooping;
        if (loopLabel != null)
            loopLabel.text = videoPlayer.isLooping ? "O  Lặp: Bật" : "O  Lặp: Tắt";
    }

    public void Replay()
    {
        if (videoPlayer == null) return;
        pendingSeek = false;
        if (videoPlayer.isPrepared && videoPlayer.canSetTime)
            SeekTo(0);
        else
            videoPlayer.Stop();
        videoPlayer.Play();
    }

    public void SeekBackward() { SeekRelative(-seekSeconds); }
    public void SeekForward() { SeekRelative(seekSeconds); }

    private void SeekRelative(double offset)
    {
        if (videoPlayer == null) return;
        pendingSeek = false;
        SeekTo(videoPlayer.time + offset);
    }

    public void OnTimelineChanged(float value)
    {
        if (videoPlayer == null || !videoPlayer.isPrepared || !videoPlayer.canSetTime)
            return;
        preview = Mathf.Clamp01(value);
        pendingSeek = true;
        seekDeadline = Time.unscaledTime + 0.12f;
    }

    private void SeekTo(double target)
    {
        if (videoPlayer == null || !videoPlayer.isPrepared || !videoPlayer.canSetTime)
            return;
        double end = videoPlayer.length;
        if (videoPlayer.frameRate > 0) end -= 1.0 / videoPlayer.frameRate;
        videoPlayer.time = System.Math.Min(System.Math.Max(0.0, end),
            System.Math.Max(0.0, target));
        protectTimelineUntil = Time.unscaledTime + 0.5f;
        if (timeline != null && videoPlayer.length > 0)
            timeline.SetValueWithoutNotify(Mathf.Clamp01((float)(target / videoPlayer.length)));
    }

    private bool HasDirectAudio()
    {
        return videoPlayer != null && videoPlayer.controlledAudioTrackCount > 0 &&
            videoPlayer.audioOutputMode == VideoAudioOutputMode.Direct;
    }

    private bool IsMuted()
    {
        if (audioSource != null) return audioSource.mute;
        return HasDirectAudio() && videoPlayer.GetDirectAudioMute(0);
    }

    public void ToggleMute()
    {
        if (audioSource != null) audioSource.mute = !audioSource.mute;
        else if (HasDirectAudio())
            videoPlayer.SetDirectAudioMute(0, !videoPlayer.GetDirectAudioMute(0));
    }

    private float GetVolume()
    {
        if (audioSource != null) return audioSource.volume;
        return HasDirectAudio() ? videoPlayer.GetDirectAudioVolume(0) : 0f;
    }

    public void OnVolumeChanged(float value)
    {
        value = Mathf.Clamp01(value);
        if (audioSource != null) audioSource.volume = value;
        else if (HasDirectAudio()) videoPlayer.SetDirectAudioVolume(0, value);
    }

    public void VolumeDown() { OnVolumeChanged(GetVolume() - 0.1f); }
    public void VolumeUp() { OnVolumeChanged(GetVolume() + 0.1f); }

    private static string FormatTime(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds)) return "00:00";
        int t = (int)System.Math.Max(0, seconds);
        return t >= 3600 ? string.Format("{0:00}:{1:00}:{2:00}", t / 3600, (t / 60) % 60, t % 60)
            : string.Format("{0:00}:{1:00}", t / 60, t % 60);
    }
}
