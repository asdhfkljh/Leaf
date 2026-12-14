using UnityEngine;

/// <summary>A camera-aligned field of animated binary digits.</summary>
[DisallowMultipleComponent]
public sealed class DigitalDataBackdrop : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float opacity = 0.75f;

    [SerializeField] private Color digitColor = new Color(0.025f, 0.95f, 0.06f, 1f);

    private Camera targetCamera;
    private GameObject backdrop;
    private Material material;
    private FaceSafeAnalogGrainEffect grain;
    private bool restoreGrain;

    private void OnEnable()
    {
        targetCamera = Camera.main;
        Shader shader = Resources.Load<Shader>("MatrixBinaryBackdrop");
        if (targetCamera == null || shader == null)
        {
            Debug.LogWarning("Digital data backdrop needs a Main Camera and its binary shader.", this);
            enabled = false;
            return;
        }

        grain = targetCamera.GetComponent<FaceSafeAnalogGrainEffect>();
        restoreGrain = grain != null && grain.enabled;
        if (grain != null) grain.enabled = false;

        backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "Binary data backdrop";
        backdrop.transform.SetParent(targetCamera.transform, false);
        Destroy(backdrop.GetComponent<Collider>());
        material = new Material(shader);
        material.SetColor("_DigitColor", digitColor);
        material.SetFloat("_Opacity", opacity);
        backdrop.GetComponent<MeshRenderer>().sharedMaterial = material;
        ResizeBackdrop();
    }

    private void LateUpdate()
    {
        if (targetCamera == null || backdrop == null) return;
        // Another component can create the grain effect after this backdrop starts.
        var effect = targetCamera.GetComponent<FaceSafeAnalogGrainEffect>();
        if (effect != null && effect.enabled)
        {
            grain = effect;
            restoreGrain = true;
            effect.enabled = false;
        }
        material.SetFloat("_Opacity", opacity);
        material.SetColor("_DigitColor", digitColor);
        ResizeBackdrop();
    }

    private void ResizeBackdrop()
    {
        float distance = Mathf.Min(targetCamera.farClipPlane * .9f, Mathf.Max(targetCamera.nearClipPlane + .1f, 10f));
        float height = targetCamera.orthographic ? targetCamera.orthographicSize * 2f :
            2f * distance * Mathf.Tan(targetCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        backdrop.transform.localPosition = new Vector3(0f, 0f, distance);
        backdrop.transform.localScale = new Vector3(height * targetCamera.aspect, height, 1f);
    }

    private void OnDisable()
    {
        if (grain != null && restoreGrain) grain.enabled = true;
        if (backdrop != null) Destroy(backdrop);
        if (material != null) Destroy(material);
        grain = null;
        restoreGrain = false;
    }
}
