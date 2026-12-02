using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour, IPointerEnterHandler
{
    public bool isBackButton;

    private Button button;

    private void Awake() => button = GetComponent<Button>();

    private void OnEnable() => button.onClick.AddListener(OnClick);
    private void OnDisable() => button.onClick.RemoveListener(OnClick);

    private void OnClick()
    {
        if (UIAudioManager.Instance == null) return;

        if (isBackButton) UIAudioManager.Instance.PlayBack();
        else UIAudioManager.Instance.PlayClick();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.interactable)
            UIAudioManager.Instance?.PlayHover();
    }
}