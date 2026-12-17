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

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (roomVideo == null)
                roomVideo = FindFirstObjectByType<VideoPlayer>();

            if (roomVideo != null)
            {
                if (roomVideo.isPlaying)
                    roomVideo.Pause();
                else
                    roomVideo.Play();
            }
        }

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
            Input.GetKeyDown(KeyCode.J))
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
