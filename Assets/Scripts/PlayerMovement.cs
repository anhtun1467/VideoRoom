using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float runSpeed = 9f;
    public float mouseSensitivity = 2f;
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;

    public Transform playerCamera;

    private CharacterController controller;
    private VideoPlayer roomVideo;
    private float xRotation;
    private float verticalVelocity;
    private bool draggingTimeline;
    private float timelinePreview;
    private const float ControlHeight = 126f;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        roomVideo = FindFirstObjectByType<VideoPlayer>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        MovePlayer();
        RotateCamera();

        HandleVideoControls();

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
            SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
        else if (Cursor.lockState != CursorLockMode.Locked &&
                 Input.GetMouseButtonDown(0) && !IsPointerOverControls())
            SetCursorLocked(true);
    }

    private void HandleVideoControls()
    {
        if (roomVideo == null)
            roomVideo = FindFirstObjectByType<VideoPlayer>();

        if (roomVideo == null)
            return;

        if (Input.GetKeyDown(KeyCode.K))
            TogglePlayback();

        if (Input.GetKeyDown(KeyCode.R))
            ReplayVideo();

        if (Input.GetKeyDown(KeyCode.M))
            ToggleVideoMute();

        if (Input.GetKeyDown(KeyCode.J))
            SeekVideo(-10.0);

        if (Input.GetKeyDown(KeyCode.L))
            SeekVideo(10.0);
    }

    private void ToggleVideoMute()
    {
        if (roomVideo.controlledAudioTrackCount == 0)
            return;

        if (roomVideo.audioOutputMode == VideoAudioOutputMode.AudioSource)
        {
            AudioSource audioSource = roomVideo.GetTargetAudioSource(0);
            if (audioSource != null)
                audioSource.mute = !audioSource.mute;
        }
        else if (roomVideo.audioOutputMode == VideoAudioOutputMode.Direct)
        {
            roomVideo.SetDirectAudioMute(0, !roomVideo.GetDirectAudioMute(0));
        }
    }

    private void TogglePlayback()
    {
        if (roomVideo == null)
            return;

        if (roomVideo.isPlaying)
            roomVideo.Pause();
        else
            roomVideo.Play();
    }

    private void ReplayVideo()
    {
        if (roomVideo == null)
            return;

        if (roomVideo.isPrepared && roomVideo.canSetTime)
            SeekTo(0.0);
        else
            roomVideo.Stop();

        roomVideo.Play();
    }

    private void SeekVideo(double seconds)
    {
        if (roomVideo != null)
            SeekTo(roomVideo.time + seconds);
    }

    private void SeekTo(double target)
    {
        if (roomVideo == null || !roomVideo.isPrepared || !roomVideo.canSetTime)
            return;

        double end = roomVideo.length;
        if (roomVideo.frameRate > 0)
            end -= 1.0 / roomVideo.frameRate;

        roomVideo.time = System.Math.Min(System.Math.Max(0.0, end),
            System.Math.Max(0.0, target));
    }

    private AudioSource GetVideoAudioSource()
    {
        if (roomVideo == null || roomVideo.controlledAudioTrackCount == 0 ||
            roomVideo.audioOutputMode != VideoAudioOutputMode.AudioSource)
            return null;

        return roomVideo.GetTargetAudioSource(0);
    }

    private bool HasVideoAudio()
    {
        return GetVideoAudioSource() != null ||
            (roomVideo != null && roomVideo.controlledAudioTrackCount > 0 &&
             roomVideo.audioOutputMode == VideoAudioOutputMode.Direct);
    }

    private float GetVideoVolume()
    {
        AudioSource source = GetVideoAudioSource();
        if (source != null)
            return source.volume;

        if (HasVideoAudio())
            return roomVideo.GetDirectAudioVolume(0);

        return 0f;
    }

    private void SetVideoVolume(float value)
    {
        value = Mathf.Clamp01(value);
        AudioSource source = GetVideoAudioSource();
        if (source != null)
            source.volume = value;
        else if (HasVideoAudio())
            roomVideo.SetDirectAudioVolume(0, value);
    }

    private bool IsVideoMuted()
    {
        AudioSource source = GetVideoAudioSource();
        if (source != null)
            return source.mute;
        return HasVideoAudio() && roomVideo.GetDirectAudioMute(0);
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        if (locked)
            draggingTimeline = false;
    }

    private float ControlScale()
    {
        return Mathf.Min(1.5f, Screen.width / 780f, Screen.height / 360f);
    }

    private Rect ControlBounds(float scale)
    {
        float w = Mathf.Min(940f, Screen.width / scale - 20f);
        return new Rect((Screen.width / scale - w) / 2f,
            Screen.height / scale - ControlHeight - 10f, w, ControlHeight);
    }

    private bool IsPointerOverControls()
    {
        float scale = ControlScale();
        if (scale <= 0f || roomVideo == null)
            return false;
        Vector3 p = Input.mousePosition;
        return ControlBounds(scale).Contains(
            new Vector2(p.x / scale, (Screen.height - p.y) / scale));
    }

    private static string FormatTime(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds))
            return "00:00";

        int t = (int)System.Math.Max(0.0, seconds);
        return t >= 3600
            ? string.Format("{0:00}:{1:00}:{2:00}", t / 3600, (t / 60) % 60, t % 60)
            : string.Format("{0:00}:{1:00}", t / 60, t % 60);
    }

    private static void FillRect(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void OnGUI()
    {
        if (roomVideo == null)
            return;

        float scale = ControlScale();
        if (scale <= 0f)
            return;

        Matrix4x4 oldMatrix = GUI.matrix;
        bool oldEnabled = GUI.enabled;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        Rect panel = ControlBounds(scale);
        float w = panel.width;

        GUI.BeginGroup(panel);
        FillRect(new Rect(0, 0, w, ControlHeight), new Color(0.065f, 0.085f, 0.12f, 0.95f));
        FillRect(new Rect(0, 0, w, 2), new Color(0.20f, 0.67f, 0.98f, 1f));

        bool unlocked = Cursor.lockState != CursorLockMode.Locked;
        GUIStyle textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 13;
        textStyle.normal.textColor = Color.white;
        GUIStyle rightStyle = new GUIStyle(textStyle);
        rightStyle.alignment = TextAnchor.MiddleRight;
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 14;

        GUI.Label(new Rect(16, 5, w - 32, 22),
            unlocked ? "ESC / TAB: quay lại điều khiển góc nhìn" :
                       "ESC / TAB: mở chuột để điều khiển video", textStyle);

        bool ready = roomVideo.isPrepared && roomVideo.length > 0;
        double duration = ready ? roomVideo.length : 0.0;
        Rect timeline = new Rect(86, 32, w - 172, 24);
        bool canSeek = unlocked && ready && roomVideo.canSetTime;
        Event e = Event.current;

        if (!canSeek)
            draggingTimeline = false;

        if (canSeek && e.type == EventType.MouseDown && e.button == 0 &&
            timeline.Contains(e.mousePosition))
        {
            draggingTimeline = true;
            timelinePreview = Mathf.Clamp01((e.mousePosition.x - timeline.x) / timeline.width);
            e.Use();
        }
        else if (draggingTimeline && e.rawType == EventType.MouseDrag)
        {
            timelinePreview = Mathf.Clamp01((e.mousePosition.x - timeline.x) / timeline.width);
            if (e.type != EventType.Used)
                e.Use();
        }
        else if (draggingTimeline && e.rawType == EventType.MouseUp)
        {
            timelinePreview = Mathf.Clamp01((e.mousePosition.x - timeline.x) / timeline.width);
            SeekTo(timelinePreview * duration);
            draggingTimeline = false;
            if (e.type != EventType.Used)
                e.Use();
        }

        float progress = draggingTimeline ? timelinePreview :
            (ready ? Mathf.Clamp01((float)(roomVideo.time / duration)) : 0f);
        GUI.Label(new Rect(16, 32, 68, 24), FormatTime(draggingTimeline ?
            timelinePreview * duration : roomVideo.time), textStyle);
        GUI.Label(new Rect(w - 84, 32, 68, 24), FormatTime(duration), rightStyle);
        Rect rail = new Rect(timeline.x, timeline.y + 9, timeline.width, 6);
        FillRect(rail, new Color(0.30f, 0.34f, 0.40f, 1f));
        FillRect(new Rect(rail.x, rail.y, rail.width * progress, rail.height),
            new Color(0.20f, 0.67f, 0.98f, 1f));
        FillRect(new Rect(rail.x + rail.width * progress - 5f, rail.y - 4f, 10f, 14f),
            Color.white);

        GUI.enabled = oldEnabled && unlocked;
        float y = 70f;
        if (GUI.Button(new Rect(16, y, 96, 34), "R  Phát lại", buttonStyle))
            ReplayVideo();
        if (GUI.Button(new Rect(120, y, 76, 34), "J  -10s", buttonStyle))
            SeekVideo(-10.0);
        if (GUI.Button(new Rect(204, y, 112, 34), roomVideo.isPlaying ?
            "K  Tạm dừng" : "K  Phát tiếp", buttonStyle))
            TogglePlayback();
        if (GUI.Button(new Rect(324, y, 76, 34), "L  +10s", buttonStyle))
            SeekVideo(10.0);

        GUI.enabled = oldEnabled && unlocked && HasVideoAudio();
        if (GUI.Button(new Rect(408, y, 102, 34), IsVideoMuted() ?
            "M  Bật tiếng" : "M  Tắt tiếng", buttonStyle))
            ToggleVideoMute();

        float volume = GetVideoVolume();
        GUI.Label(new Rect(520, 63, w - 536, 22), "Âm lượng", textStyle);
        float updated = GUI.HorizontalSlider(new Rect(522, 91, w - 580, 20), volume, 0f, 1f);
        if (Mathf.Abs(updated - volume) > 0.001f)
            SetVideoVolume(updated);
        GUI.Label(new Rect(w - 54, 82, 38, 30),
            Mathf.RoundToInt(GetVideoVolume() * 100f) + "%", rightStyle);

        GUI.EndGroup();
        GUI.enabled = oldEnabled;
        GUI.matrix = oldMatrix;
    }

    private void MovePlayer()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        float speed = Input.GetKey(KeyCode.LeftShift)
            ? runSpeed
            : moveSpeed;

        Vector3 move = transform.right * x
                     + transform.forward * z;

        move = Vector3.ClampMagnitude(move, 1f);

        if (controller.isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }

        if (controller.isGrounded &&
            Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        move = move * speed
             + Vector3.up * verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    private void RotateCamera()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        float mouseX = Input.GetAxis("Mouse X")
                     * mouseSensitivity;

        float mouseY = Input.GetAxis("Mouse Y")
                     * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -85f, 85f);

        playerCamera.localRotation =
            Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }
}
