using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps a UI Image behind a text object so the text stays readable over the 3D scene.
/// The background is a sibling placed before the text in the canvas hierarchy, so it
/// renders behind the text without changing references to the text component.
/// </summary>
public sealed class TextBackground : MonoBehaviour
{
    [SerializeField] private GameObject background;

    private void Awake()
    {
        if (background == null)
            CreateBackground();

        Sync();
    }

    private void OnEnable() => Sync();
    private void OnDisable() => Sync();

    private void Sync()
    {
        if (background != null)
            background.SetActive(isActiveAndEnabled);
    }

    private void CreateBackground()
    {
        if (!(transform is RectTransform textRect) || textRect.parent == null)
            return;

        GameObject bg = new GameObject("TextBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.transform.SetParent(textRect.parent, false);
        bg.transform.SetSiblingIndex(textRect.GetSiblingIndex());

        RectTransform bgRect = (RectTransform)bg.transform;
        bgRect.anchorMin = textRect.anchorMin;
        bgRect.anchorMax = textRect.anchorMax;
        bgRect.pivot = textRect.pivot;
        bgRect.anchoredPosition = textRect.anchoredPosition;
        bgRect.sizeDelta = textRect.sizeDelta;
        bgRect.localScale = textRect.localScale;
        bgRect.localRotation = textRect.localRotation;

        Image image = bg.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.65f);
        image.raycastTarget = false;

        background = bg;
    }
}
