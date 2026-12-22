using UnityEngine;

public sealed class CourtPrototypeControls : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    private Camera[] cameras;
    private int activeCamera;

    private void Start()
    {
        cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        System.Array.Sort(cameras, (a, b) => string.CompareOrdinal(a.name, b.name));
        activeCamera = 0;
        ActivateCamera();
    }

    private void Update()
    {
        var horizontal = Input.GetAxisRaw("Horizontal");
        var vertical = Input.GetAxisRaw("Vertical");
        var direction = new Vector3(horizontal, 0f, vertical).normalized;

        if (direction.sqrMagnitude > 0f && cameras.Length > 0)
        {
            var active = cameras[activeCamera];
            var forward = active.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            var right = active.transform.right;
            right.y = 0f;
            right.Normalize();
            active.transform.position += (right * direction.x + forward * direction.z) * moveSpeed * Time.deltaTime;
            active.transform.LookAt(Vector3.up);
        }

        if (Input.GetKeyDown(KeyCode.Tab) && cameras.Length > 0)
        {
            activeCamera = (activeCamera + 1) % cameras.Length;
            ActivateCamera();
        }
    }

    private void ActivateCamera()
    {
        for (var i = 0; i < cameras.Length; i++)
        {
            cameras[i].enabled = i == activeCamera;
        }
    }
}