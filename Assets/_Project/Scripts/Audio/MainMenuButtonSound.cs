using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent,RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class MainMenuButtonSound : MonoBehaviour,IPointerEnterHandler,ISelectHandler
{
    UnityEngine.UI.Button button;
    void Awake(){button=GetComponent<UnityEngine.UI.Button>();}
    void Sound(){if(button&&button.IsActive()&&button.IsInteractable())MainMenuSoundscape.Instance?.Hover();}
    public void OnPointerEnter(PointerEventData data){Sound();}
    public void OnSelect(BaseEventData data){if(!(data is PointerEventData))Sound();}
}
