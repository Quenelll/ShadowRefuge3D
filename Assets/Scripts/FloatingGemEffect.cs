using UnityEngine;

public class FloatingGemEffect : MonoBehaviour
{
    [Header("Анімація кристала")]
    public float floatAmplitude = 0.08f;
    public float floatSpeed = 2.2f;
    public float rotateSpeed = 55f;

    [Header("Пульсація світіння")]
    public Color emissionColor = new Color(0.1f, 0.95f, 1f, 1f);
    public float minEmissionIntensity = 1.6f;
    public float maxEmissionIntensity = 3.2f;

    private Vector3 startLocalPos;
    private Renderer meshRenderer;
    private Material instanceMat;
    private float phaseOffset;

    void Start()
    {
        startLocalPos = transform.localPosition;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        meshRenderer = GetComponent<Renderer>();
        if (meshRenderer != null)
        {
            instanceMat = meshRenderer.material;
            instanceMat.EnableKeyword("_EMISSION");
        }
    }

    void Update()
    {
        float wave = Mathf.Sin(Time.time * floatSpeed + phaseOffset);
        transform.localPosition = startLocalPos + Vector3.up * (wave * floatAmplitude);
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

        if (instanceMat != null && instanceMat.HasProperty("_EmissionColor"))
        {
            float t = (wave + 1f) * 0.5f;
            float intensity = Mathf.Lerp(minEmissionIntensity, maxEmissionIntensity, t);
            instanceMat.SetColor("_EmissionColor", emissionColor * intensity);
        }
    }
}
