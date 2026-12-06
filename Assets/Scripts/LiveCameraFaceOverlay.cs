using System.Collections;
using UnityEngine;

/// <summary>Draws the live webcam directly on an oval mesh during High, with no face-detector delay.</summary>
[DisallowMultipleComponent]
public sealed class LiveCameraFaceOverlay : MonoBehaviour
{
    [SerializeField] private AuthorityVisualController visualController;
    [SerializeField, Min(.1f)] private float width = 1.55f;
    [SerializeField, Min(.1f)] private float height = 1.95f;
    [SerializeField] private Vector3 highCenterOffset = new Vector3(.115f, .48f, .06f);
    [SerializeField, Range(12, 96)] private int edgeSegments = 48;
    [SerializeField] private bool mirrorHorizontally = true;
    [SerializeField] private string cameraDevice = "";

    private WebCamTexture webcam;
    private GameObject faceWindow;
    private Material material;
    private bool shouldShow;

    private void OnEnable()
    {
        if (visualController == null) visualController = GetComponent<AuthorityVisualController>();
        if (visualController == null) { enabled = false; return; }
        visualController.HighStarted += Show;
        visualController.LowStarted += Hide;
        visualController.SequenceCancelled += Hide;
        CreateWindow();
        StartCoroutine(StartCamera());
    }

    private IEnumerator StartCamera()
    {
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        if (!isActiveAndEnabled || !Application.HasUserAuthorization(UserAuthorization.WebCam)) yield break;
        if (WebCamTexture.devices.Length == 0) { Debug.LogWarning("Live camera face: no webcam found.", this); yield break; }
        string device = string.IsNullOrEmpty(cameraDevice) ? WebCamTexture.devices[0].name : cameraDevice;
        webcam = new WebCamTexture(device, 640, 480, 30);
        webcam.Play();
        material.mainTexture = webcam;
    }

    private void LateUpdate()
    {
        if (faceWindow == null) return;
        if (visualController.TryGetHighEarMidpoint(out Vector3 midpoint))
            faceWindow.transform.position = midpoint + highCenterOffset;
        Camera camera = Camera.main;
        if (camera != null)
            faceWindow.transform.rotation = Quaternion.LookRotation(faceWindow.transform.position - camera.transform.position, camera.transform.up);
        faceWindow.SetActive(shouldShow && webcam != null && webcam.width > 32);
    }

    private void Show() => shouldShow = true;
    private void Hide() => shouldShow = false;

    private void CreateWindow()
    {
        faceWindow = new GameObject("Live webcam face window");
        faceWindow.transform.SetParent(transform, false);
        int count = Mathf.Max(12, edgeSegments);
        var mesh = new Mesh { name = "Live webcam face oval" };
        var vertices = new Vector3[count + 1]; var uv = new Vector2[count + 1]; var triangles = new int[count * 3];
        uv[0] = new Vector2(.5f, .5f);
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            float x = Mathf.Sin(angle) * width * .5f, y = Mathf.Cos(angle) * height * .5f;
            vertices[i + 1] = new Vector3(x, y, 0);
            float u = .5f + x / width;
            uv[i + 1] = new Vector2(mirrorHorizontally ? 1f - u : u, .5f + y / height);
            triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 1; triangles[i * 3 + 2] = i == count - 1 ? 1 : i + 2;
        }
        mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateBounds(); mesh.RecalculateNormals();
        faceWindow.AddComponent<MeshFilter>().sharedMesh = mesh;
        material = new Material(Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default")) { name = "Live webcam face material" };
        faceWindow.AddComponent<MeshRenderer>().sharedMaterial = material;
        faceWindow.SetActive(false);
    }

    private void OnDisable()
    {
        if (visualController != null) { visualController.HighStarted -= Show; visualController.LowStarted -= Hide; visualController.SequenceCancelled -= Hide; }
        if (webcam != null) { webcam.Stop(); Destroy(webcam); }
        if (material != null) Destroy(material);
        if (faceWindow != null) Destroy(faceWindow);
    }
}
