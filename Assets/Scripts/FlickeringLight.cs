using UnityEngine;

[RequireComponent(typeof(Light))]
public class FlickeringLight : MonoBehaviour
{
    [Header("Параметри мерехтіння світла")]
    public float minIntensity = 1.8f;
    public float maxIntensity = 3.2f;
    public float flickerSpeed = 6f;

    private Light pointLight;
    private float randomOffset;

    void Start()
    {
        pointLight = GetComponent<Light>();
        randomOffset = Random.Range(0f, 100f);
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, randomOffset);
        pointLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }
}