using UnityEngine;

public class MenuAmbientFX : MonoBehaviour
{
    [Header("Animasi Halus Emblem Chronos")]
    public float rotateSpeed = 6f;
    public float pulseAmplitude = 0.03f;
    public float pulseFrequency = 1.2f;

    private Vector3 baseScale;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, -rotateSpeed * Time.unscaledDeltaTime);
        float s = 1f + Mathf.Sin(Time.unscaledTime * pulseFrequency) * pulseAmplitude;
        transform.localScale = baseScale * s;
    }
}
