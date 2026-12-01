using UnityEngine;

public class ArenaHealer : MonoBehaviour
{
    [Header("Ground")]
    public Renderer[] groundRenderers;
    public Color desertColor = new Color(0.76f, 0.64f, 0.42f);
    public Color greenColor = new Color(0.35f, 0.66f, 0.27f);
    public float blendSpeed = 0.6f;

    [Header("Greenery")]
    public GameObject[] greenery;

    [Header("Lighting")]
    public Light sun;
    public Color desertSunColor = new Color(1f, 0.93f, 0.78f);
    public Color greenSunColor = new Color(0.85f, 1f, 0.8f);

    private MaterialPropertyBlock propertyBlock;
    private float currentProgress;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        float target = 0f;

        if (WaveManager.Instance != null)
            target = Mathf.Clamp01(WaveManager.Instance.ArenaProgress);

        currentProgress = Mathf.MoveTowards(currentProgress, target, blendSpeed * Time.deltaTime);

        ApplyGround();
        ApplyGreenery();
        ApplyLight();
    }

    private void ApplyGround()
    {
        if (groundRenderers == null)
            return;

        Color color = Color.Lerp(desertColor, greenColor, currentProgress);

        foreach (Renderer renderer in groundRenderers)
        {
            if (renderer == null)
                continue;

            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void ApplyGreenery()
    {
        if (greenery == null || greenery.Length == 0)
            return;

        int visibleCount = Mathf.FloorToInt(currentProgress * greenery.Length + 0.001f);

        for (int i = 0; i < greenery.Length; i++)
        {
            GameObject prop = greenery[i];
            if (prop == null)
                continue;

            bool shouldShow = i < visibleCount;
            if (prop.activeSelf != shouldShow)
                prop.SetActive(shouldShow);
        }
    }

    private void ApplyLight()
    {
        if (sun == null)
            return;

        sun.color = Color.Lerp(desertSunColor, greenSunColor, currentProgress);
    }
}
