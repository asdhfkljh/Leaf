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
    [Tooltip("ESP32-C3 自建热点模式使用 http://192.168.4.1；不要添加结尾斜杠。")]
    [SerializeField] private string[] espBaseUrls =
    {
        "http://192.168.4.1"
    };
    [SerializeField, Min(1)] private int requestTimeoutSeconds = 2;
    [SerializeField] private bool logRequests = true;

    [Header("Mechanical Eye Timing")]
    [Tooltip("High 触发后机械眼同步运动的时间，结束后停止并回到闭眼 Idle。")]
    [SerializeField, Min(0.1f)] private float highMotionDurationSeconds = 10f;

    [Header("Diagnostic test")]
    [Tooltip("In Play Mode: F8 sends High, F7 tests ignored Low, F9 sends Idle. This bypasses voice analysis.")]
    [SerializeField] private bool enableKeyboardDiagnostics = true;
    [SerializeField] private KeyCode testHighKey = KeyCode.F8;
    [SerializeField] private KeyCode testLowKey = KeyCode.F7;
    [SerializeField] private KeyCode testIdleKey = KeyCode.F9;

    private readonly List<Coroutine> requestCoroutines = new List<Coroutine>();
    private Coroutine stopMotionCoroutine;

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
        // Start both eyes in the requested resting pose: eyelids closed and no motion.
        SendIdle();
        if (logRequests)
            Debug.Log("Mechanical eye bridge is listening for authority events.", this);
    }

    private void Update()
    {
        if (!enableKeyboardDiagnostics) return;

        if (Input.GetKeyDown(testHighKey))
        {
            Debug.Log("Mechanical eye diagnostic: sending High.", this);
            SendHigh();
        }
        else if (Input.GetKeyDown(testLowKey))
        {
            Debug.Log("Mechanical eye diagnostic: Low ignored.", this);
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
        }

        if (stopMotionCoroutine != null)
        {
            StopCoroutine(stopMotionCoroutine);
            stopMotionCoroutine = null;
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
        if (stopMotionCoroutine != null) StopCoroutine(stopMotionCoroutine);
        stopMotionCoroutine = StartCoroutine(StopMechanicalEyeAfterDelay());
    }

    private void SendLow()
    {
        // Low 不触发机械眼，也不改变当前姿态。
        if (logRequests) Debug.Log("Mechanical eye ignored LowStarted.", this);
    }

    // The end of a High or Low visual effect returns the eye to autonomous idle.
    private void SendIdle()
    {
        if (logRequests) Debug.Log("Mechanical eye received Idle event.", this);
        Send("idle");
    }

    private IEnumerator StopMechanicalEyeAfterDelay()
    {
        yield return new WaitForSeconds(highMotionDurationSeconds);
        if (logRequests) Debug.Log("Mechanical eye High duration finished; stopping motion.", this);
        SendAction("stop");
        // Return both eyes to the closed-lid Idle pose after stopping motion.
        yield return new WaitForSeconds(0.1f);
        SendIdle();
        stopMotionCoroutine = null;
    }

    private void SendAction(string action)
    {
        if (espBaseUrls == null) return;
        foreach (string baseUrl in espBaseUrls)
        {
            if (string.IsNullOrWhiteSpace(baseUrl)) continue;
            requestCoroutines.Add(StartCoroutine(SendActionRequest(baseUrl, action)));
        }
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

    private IEnumerator SendActionRequest(string baseUrl, string action)
    {
        string url = baseUrl.TrimEnd('/') + "/api/action?name=" + UnityWebRequest.EscapeURL(action);
        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, string.Empty))
        {
            request.timeout = requestTimeoutSeconds;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
                Debug.LogWarning("Mechanical eye at " + baseUrl + " did not respond to action " + action + ": " + request.error, this);
            else if (logRequests)
                Debug.Log("Mechanical eye action: " + action, this);
        }
    }
}
