using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class CourtPlayer : MonoBehaviour
{
    [SerializeField] Transform eyes;
    [SerializeField] float speed = 3.5f;
    [SerializeField] float mouseSensitivity = .12f;
    CharacterController controller;
    float pitch, vertical;
    bool farSide;
    public bool LessonActive{get;set;}
    public bool LessonUiCursor{get;set;}
    public bool FarSide=>farSide;
    public bool ConsumedCursorClick{get;private set;}
    public void SetLessonStation(bool far,float distance){SetSide(far);controller.enabled=false;transform.position=new Vector3(0,.02f,far?distance:-distance);controller.enabled=true;}

    void Awake() { controller = GetComponent<CharacterController>(); }
    void Start() { SetSide(false); }
    public void SetSide(bool far)
    {
        farSide = far;
        controller.enabled = false;
        transform.SetPositionAndRotation(new Vector3(0, .02f, far ? 9f : -9f), Quaternion.Euler(0, far ? 180 : 0, 0));
        controller.enabled = true;
        vertical = pitch = 0;
        eyes.localRotation = Quaternion.identity;
    }
    void Update()
    {
        ConsumedCursorClick=false;
        var keyboard = Keyboard.current; var mouse = Mouse.current;
        if (keyboard == null || LessonUiCursor) return;
        if (keyboard.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (keyboard.fKey.wasPressedThisFrame&&!LessonActive) SetSide(!farSide);
        if (!LessonUiCursor && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState!=CursorLockMode.Locked && Application.isFocused) { ConsumedCursorClick=true;Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (!LessonUiCursor && mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            var look = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -75f, 75f);
            eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
        if(Application.platform==RuntimePlatform.WebGLPlayer&&Cursor.lockState!=CursorLockMode.Locked)return;
        float x = ((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) ? 1 : 0) - ((keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) ? 1 : 0);
        float z = ((keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) ? 1 : 0) - ((keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) ? 1 : 0);
        Vector3 movement = transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(x,0,z), 1)) * speed;
        if (controller.isGrounded && vertical < 0) vertical = -1;
        vertical += Physics.gravity.y * Time.deltaTime;
        movement.y = vertical;
        controller.Move(movement * Time.deltaTime);
        var p = transform.position;
        // The small prototype has a safe free zone outside the regulation court.
        if (Mathf.Abs(p.x) > 10 || Mathf.Abs(p.z) > 14 || p.y < -1)
        {
            controller.enabled = false;
            transform.position = new Vector3(Mathf.Clamp(p.x, -10, 10), Mathf.Max(.02f,p.y), Mathf.Clamp(p.z,-14,14));
            controller.enabled = true;
        }
    }
    public void SetEyes(Transform value) { eyes = value; }
    void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
}

