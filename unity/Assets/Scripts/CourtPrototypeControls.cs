using UnityEngine;

public sealed class CourtPrototypeControls : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    private Camera[] cameras;
    private int activeCamera;

    private void Start()
    {
        cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        activeCamera = 0;
        ActivateCamera();
    }

    private void Update()
    {
        var horizontal = Input.GetAxisRaw("Horizontal");
        var vertical = Input.GetAxisRaw("Vertical");
        transform.Translate(new Vector3(horizontal, 0f, vertical).normalized * moveSpeed * Time.deltaTime, Space.World);

        if (Input.GetKeyDown(KeyCode.Tab))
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