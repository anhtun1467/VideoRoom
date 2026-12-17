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

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void HandleVideoControls()
    {
        if (roomVideo == null)
            roomVideo = FindFirstObjectByType<VideoPlayer>();

        if (roomVideo == null)
            return;

        if (Input.GetKeyDown(KeyCode.K))
        {
            if (roomVideo.isPlaying)
                roomVideo.Pause();
            else
                roomVideo.Play();
        }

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

    private void SeekVideo(double seconds)
    {
        if (!roomVideo.isPrepared || !roomVideo.canSetTime)
            return;

        double end = roomVideo.length;
        if (roomVideo.frameRate > 0)
            end -= 1.0 / roomVideo.frameRate;

        double target = System.Math.Max(0.0, roomVideo.time + seconds);
        roomVideo.time = System.Math.Min(System.Math.Max(0.0, end), target);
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
