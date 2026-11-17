using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Sends the Studio3 authority result to the ESP32-C3 mechanical eye.
/// Each ESP must be running the AuthorityEye sketch and share the computer's
/// Wi-Fi network. Assign each board a distinct address below.
/// </summary>
public sealed class EspAuthorityEyeBridge : MonoBehaviour
{
    [Header("Scene reference")]
    [SerializeField] private AuthorityVisualController authorityVisualController;

    [Header("ESP32-C3")]
    [Tooltip("One HTTP address per eye, for example http://192.168.1.61. Do not add trailing slashes.")]
    [SerializeField] private string[] espBaseUrls =
    {
        "http://192.168.1.61",
        "http://192.168.1.62"
    };
    [SerializeField, Min(1)] private int requestTimeoutSeconds = 2;
    [SerializeField] private bool logRequests = true;

    [Header("Diagnostic test")]
    [Tooltip("In Play Mode: F8 sends High, F7 sends Low, F9 sends Idle. This bypasses voice analysis.")]
    [SerializeField] private bool enableKeyboardDiagnostics = true;
    [SerializeField] private KeyCode testHighKey = KeyCode.F8;
    [SerializeField] private KeyCode testLowKey = KeyCode.F7;
    [SerializeField] private KeyCode testIdleKey = KeyCode.F9;

    private readonly List<Coroutine> requestCoroutines = new List<Coroutine>();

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
        authorityVisualController.LowStarted += SendLow;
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
        else if (Input.GetKeyDown(testLowKey))
        {
            Debug.Log("Mechanical eye diagnostic: sending Low.", this);
            Send("low");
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
            authorityVisualController.LowStarted -= SendLow;
            authorityVisualController.TextEffectFinished -= SendIdle;
        }

        foreach (Coroutine coroutine in requestCoroutines)
            if (coroutine != null) StopCoroutine(coroutine);
        requestCoroutines.Clear();
    }

    // Called by AuthorityVisualController when the voice classifier returns High.
    private void SendHigh()
    {
        if (logRequests) Debug.Log("Mechanical eye received HighStarted.", this);
        Send("high");
    }

    private void SendLow()
    {
        if (logRequests) Debug.Log("Mechanical eye received LowStarted.", this);
        Send("low");
    }

    // The end of a High or Low visual effect returns the eye to autonomous idle.
    private void SendIdle()
    {
        if (logRequests) Debug.Log("Mechanical eye received Idle event.", this);
        Send("idle");
    }

    private void Send(string state)
    {
        foreach (Coroutine coroutine in requestCoroutines)
            if (coroutine != null) StopCoroutine(coroutine);
        if (logRequests)
            Debug.Log("Mechanical eye request: " + state, this);

        requestCoroutines.Clear();
        if (espBaseUrls == null) return;
        foreach (string baseUrl in espBaseUrls)
        {
            if (string.IsNullOrWhiteSpace(baseUrl)) continue;
            requestCoroutines.Add(StartCoroutine(SendRequest(baseUrl, state)));
        }
    }

    private IEnumerator SendRequest(string baseUrl, string state)
    {
        string url = baseUrl.TrimEnd('/') + "/api/authority/" + state;
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = requestTimeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("Mechanical eye at " + baseUrl + " did not respond to " + state + ": " + request.error, this);
            }
            else if (logRequests)
            {
                Debug.Log("Mechanical eye: " + state, this);
            }
        }

    }
}
