using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Sends the Studio3 authority result to the ESP32-C3 mechanical eye.
/// The ESP must be running the AuthorityEye sketch and the computer must be
/// connected to its Eye-C3 Wi-Fi hotspot (the default address is 192.168.4.1).
/// </summary>
public sealed class EspAuthorityEyeBridge : MonoBehaviour
{
    [Header("Scene reference")]
    [SerializeField] private AuthorityVisualController authorityVisualController;

    [Header("ESP32-C3")]
    [Tooltip("Use the ESP-C3 access-point address by default. Do not add a trailing slash.")]
    [SerializeField] private string espBaseUrl = "http://192.168.4.1";
    [SerializeField, Min(1)] private int requestTimeoutSeconds = 2;
    [SerializeField] private bool logRequests = true;

    [Header("Diagnostic test")]
    [Tooltip("In Play Mode, press F8 to send High directly and F9 to send Idle. This bypasses voice analysis.")]
    [SerializeField] private bool enableKeyboardDiagnostics = true;
    [SerializeField] private KeyCode testHighKey = KeyCode.F8;
    [SerializeField] private KeyCode testIdleKey = KeyCode.F9;

    private Coroutine requestCoroutine;

    private void Awake()
    {
        if (authorityVisualController == null)
            authorityVisualController = GetComponent<AuthorityVisualController>();

        if (authorityVisualController == null)
            Debug.LogError("EspAuthorityEyeBridge needs an AuthorityVisualController reference.", this);
    }

    private void OnEnable()
    {
        if (authorityVisualController == null) return;
        authorityVisualController.HighStarted += SendHigh;
        authorityVisualController.LowStarted += SendIdle;
        authorityVisualController.TextEffectFinished += SendIdle;
        if (logRequests)
            Debug.Log("Mechanical eye bridge is listening for authority events.", this);
    }

    private void Update()
    {
        if (!enableKeyboardDiagnostics) return;

        if (Input.GetKeyDown(testHighKey))
        {
            Debug.Log("Mechanical eye diagnostic: sending High.", this);
            Send("high");
        }
        else if (Input.GetKeyDown(testIdleKey))
        {
            Debug.Log("Mechanical eye diagnostic: sending Idle.", this);
            Send("idle");
        }
    }

    private void OnDisable()
    {
        if (authorityVisualController != null)
        {
            authorityVisualController.HighStarted -= SendHigh;
            authorityVisualController.LowStarted -= SendIdle;
            authorityVisualController.TextEffectFinished -= SendIdle;
        }

        if (requestCoroutine != null)
            StopCoroutine(requestCoroutine);
    }

    // Called by AuthorityVisualController when the voice classifier returns High.
    private void SendHigh()
    {
        if (logRequests) Debug.Log("Mechanical eye received HighStarted.", this);
        Send("high");
    }

    // Low classification, or the end of a High text effect: stop the eye and close it.
    private void SendIdle()
    {
        if (logRequests) Debug.Log("Mechanical eye received Idle event.", this);
        Send("idle");
    }

    private void Send(string state)
    {
        if (requestCoroutine != null)
            StopCoroutine(requestCoroutine);
        if (logRequests)
            Debug.Log("Mechanical eye request: " + state, this);
        requestCoroutine = StartCoroutine(SendRequest(state));
    }

    private IEnumerator SendRequest(string state)
    {
        string url = espBaseUrl.TrimEnd('/') + "/api/authority/" + state;
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = requestTimeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Mechanical eye did not respond to " + state + ": " + request.error, this);
            }
            else if (logRequests)
            {
                Debug.Log("Mechanical eye: " + state, this);
            }
        }

        requestCoroutine = null;
    }
}
