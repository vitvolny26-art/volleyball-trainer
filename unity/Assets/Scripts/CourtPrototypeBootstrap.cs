using UnityEngine;

public sealed class CourtPrototypeBootstrap : MonoBehaviour
{
    [Header("Court dimensions in metres")]
    [SerializeField] private float courtLength = 16f;
    [SerializeField] private float courtWidth = 8f;
    [SerializeField] private float netHeight = 2.43f;

    private void Start()
    {
        BuildCourt();
        BuildCameras();
        BuildBall();
    }

    private void BuildCourt()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "CourtSurface_16x8m";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(courtWidth, 0.08f, courtLength);
        floor.GetComponent<Renderer>().material.color = new Color(0.82f, 0.55f, 0.28f);

        CreateLine("EndLine_A", new Vector3(0, 0.06f, -courtLength / 2f), new Vector3(courtWidth, 0.02f, 0.05f));
        CreateLine("EndLine_B", new Vector3(0, 0.06f, courtLength / 2f), new Vector3(courtWidth, 0.02f, 0.05f));
        CreateLine("SideLine_A", new Vector3(-courtWidth / 2f, 0.06f, 0), new Vector3(0.05f, 0.02f, courtLength));
        CreateLine("SideLine_B", new Vector3(courtWidth / 2f, 0.06f, 0), new Vector3(0.05f, 0.02f, courtLength));

        var net = GameObject.CreatePrimitive(PrimitiveType.Cube);
        net.name = "Net";
        net.transform.position = new Vector3(0, netHeight / 2f, 0);
        net.transform.localScale = new Vector3(courtWidth + 0.3f, netHeight, 0.04f);
        net.GetComponent<Renderer>().material.color = new Color(0.95f, 0.95f, 0.95f, 0.7f);
    }

    private void CreateLine(string name, Vector3 position, Vector3 scale)
    {
        var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = name;
        line.transform.position = position;
        line.transform.localScale = scale;
        line.GetComponent<Renderer>().material.color = Color.white;
    }

    private void BuildCameras()
    {
        CreateCamera("Camera_Side_A", new Vector3(0, 4.5f, -13f), Vector3.zero);
        CreateCamera("Camera_Side_B", new Vector3(0, 4.5f, 13f), Vector3.zero);
    }

    private void CreateCamera(string name, Vector3 position, Vector3 target)
    {
        var cameraObject = new GameObject(name);
        cameraObject.transform.position = position;
        cameraObject.transform.LookAt(target + Vector3.up);
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 58f;
        camera.enabled = name == "Camera_Side_A";
    }

    private void BuildBall()
    {
        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Ball_Test";
        ball.transform.position = new Vector3(0, 2.2f, -5f);
        ball.transform.localScale = Vector3.one * 0.22f;
        var body = ball.AddComponent<Rigidbody>();
        body.mass = 0.27f;
        body.useGravity = true;
    }
}