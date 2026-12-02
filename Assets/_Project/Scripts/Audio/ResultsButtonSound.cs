using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class ResultsButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    UnityEngine.UI.Button button;
    void Awake() { button = GetComponent<UnityEngine.UI.Button>(); }
    void Sound() { if (button && button.IsActive() && button.IsInteractable()) ResultsSoundscape.Instance?.Hover(); }
    public void OnPointerEnter(PointerEventData data) { Sound(); }
    public void OnSelect(BaseEventData data) { if (!(data is PointerEventData)) Sound(); }
}
