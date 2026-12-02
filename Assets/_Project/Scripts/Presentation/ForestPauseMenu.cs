using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using ExtincionInversa.Core;
using ExtincionInversa.Player;
using ExtincionInversa.Animals;

[DisallowMultipleComponent]
public sealed class ForestPauseMenu : MonoBehaviour
{
    GuardianJourneyHUD hud;
    GameObject overlay;
    TextMeshProUGUI progress, leftControls, rightControls, exitLabel, note;
    UnityEngine.UI.Button continueButton, exitButton,settingsButton;TextMeshProUGUI heading;
    PlayerController controller;
    bool paused, confirmExit;
    float previousScale;
    CursorLockMode previousLock;
    bool previousCursor;
    GameObject previousSelection;
    public bool IsPaused => paused;
    void Start()
    {
        hud=GetComponent<GuardianJourneyHUD>();
        if(!hud || !hud.health || !hud.objectiveHint || !hud.objectiveHint.font){enabled=false;return;}
        controller=hud.health.GetComponent<PlayerController>();
        Build();
    }
    bool CanPause => hud && hud.health && !hud.health.IsDead &&
        (!GameManager.Instance || GameManager.Instance.CurrentState==GameManager.GameState.Playing);
    void Update()
    {
        if(ExtincionInversa.Campaign.GameOptions.IsOpen)return;
        if(paused&&!CanPause){Close(GameManager.Instance==null||GameManager.Instance.CurrentState!=GameManager.GameState.Victory);return;}
        bool keyboard=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pad=Gamepad.current!=null&&Gamepad.current.startButton.wasPressedThisFrame;
        if(keyboard||pad){if(paused)Resume();else Open(pad);}
    }
    public void Open(bool useGamepad=false)
    {
        if(paused||!overlay||!CanPause||Time.timeScale<=0f)return;
        previousScale=Time.timeScale;previousLock=Cursor.lockState;previousCursor=Cursor.visible;
        var events=UnityEngine.EventSystems.EventSystem.current;
        previousSelection=events?events.currentSelectedGameObject:null;
        paused=true;confirmExit=false;Time.timeScale=0f;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        heading.text=ExtincionInversa.Campaign.CampaignDirector.Instance?ExtincionInversa.Campaign.CampaignProgress.Names[ExtincionInversa.Campaign.CampaignProgress.Chapter]+" · PAUSA":"EL BOSQUE TE ESPERA";
        progress.text=$"RESTAURACIÓN {Mathf.RoundToInt(hud.ecosystem?hud.ecosystem.RestorationLevel*100:0)}%";
        var animals=AnimalRescue.Instance;if(animals)progress.text+=$"   ·   ANIMALES {animals.RescuedCount}/{animals.TotalRegistered}";
        var gamepad=Gamepad.current;
        if(useGamepad&&gamepad!=null)
        {
            leftControls.text=$"STICK IZQ.   Mover / pulsar correr\nSTICK DER.   Mirar / pulsar fijar\n{gamepad.buttonSouth.displayName}   Saltar / {gamepad.buttonWest.displayName}   Lanza\nD-PAD DER.   Golpe fuerte\nD-PAD IZQ.   Rastro vital";
            rightControls.text=$"{gamepad.selectButton.displayName}   Guardia / desvío\n{gamepad.rightShoulder.displayName}   Esquiva\n{gamepad.buttonNorth.displayName} / {gamepad.buttonEast.displayName}   Azhur / Espinas\n{gamepad.leftShoulder.displayName}   Liberar animal\nD-PAD ARRIBA / ABAJO   Furia / remate";
        }
        else
        {
            leftControls.text="WASD   Mover / CTRL   Correr\nRATÓN   Mirar / V   Hombro\nCLIC   Lanza / recobrar\nCLIC DER.   Fuerte / contraataque\nTAB / RUEDA   Objetivo";
            rightControls.text="C   Guardia / desvío\nSHIFT   Esquiva precisa\nQ   Furia / R   Remate\n1 / 2   Azhur / Espinas\nG   Rastro / F10   Ajustes";
        }
        exitLabel.text="VOLVER AL MENÚ";note.text="Tras un desvío o una esquiva precisa, contraataca con clic derecho.\nLas espinas y la Marea abren la defensa de la maquinaria.";
        overlay.SetActive(true);if(events)events.SetSelectedGameObject(continueButton.gameObject);
    }
    public void Resume(){Close(true);}
    void Close(bool restoreTime)
    {
        if(!paused)return;
        paused=false;confirmExit=false;
        if(restoreTime)Time.timeScale=previousScale;
        Cursor.lockState=previousLock;Cursor.visible=previousCursor;
        if(controller)controller.ResetLookAfterPause();
        if(overlay)overlay.SetActive(false);
        var events=UnityEngine.EventSystems.EventSystem.current;
        if(events)events.SetSelectedGameObject(previousSelection&&previousSelection.activeInHierarchy?previousSelection:null);
    }
    void RequestExit()
    {
        if(!paused)return;
        if(!confirmExit){confirmExit=true;exitLabel.text="CONFIRMAR SALIDA";note.text="Se conserva el punto de control al inicio del capítulo.\nEl avance posterior se perderá. Pulsa otra vez para salir.";return;}
        if(!Application.CanStreamedLevelBeLoaded("MainMenu")){note.text="El menú principal no está disponible en esta compilación.";return;}
        Close(true);Time.timeScale=1f;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        SceneManager.LoadScene("MainMenu");
    }
    void OnDisable(){Close(!GameManager.Instance||GameManager.Instance.CurrentState!=GameManager.GameState.Victory);}
    void OnDestroy(){if(overlay)Destroy(overlay);}
    RectTransform Box(string name,Transform parent,float x,float y,float w,float h)
    {
        var g=new GameObject(name,typeof(RectTransform));var r=(RectTransform)g.transform;r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
    }
    UnityEngine.UI.Image Paint(RectTransform rect,Color color)
    {
        var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;return image;
    }
    TextMeshProUGUI Label(string name,Transform parent,string value,float x,float y,float w,float h,float size)
    {
        var r=Box(name,parent,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=hud.objectiveHint.font;t.text=value;
        t.fontSize=size;t.color=new Color(.9f,.94f,.87f);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;
        t.textWrappingMode=TextWrappingModes.Normal;return t;
    }
    UnityEngine.UI.Button Button(Transform parent,string title,float x,out TextMeshProUGUI label)
    {
        var r=Box(title,parent,x,-203,220,58);var image=Paint(r,new Color(.13f,.29f,.23f));image.raycastTarget=true;
        var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
        var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.7f,1f,.8f);colors.selectedColor=new Color(.7f,1f,.8f);colors.pressedColor=new Color(.48f,.8f,.6f);button.colors=colors;
        label=Label("Texto",r,title,0,0,210,50,20);return button;
    }
    void Build()
    {
        var root=Box("Pausa_Bosque",transform,0,0,0,0);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        overlay=root.gameObject;var shade=Paint(root,new Color(.01f,.025f,.024f,.8f));shade.raycastTarget=true;
        var canvas=overlay.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=100;
        overlay.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var card=Box("Panel",root,0,0,900,640);Paint(card,new Color(.025f,.065f,.055f,.98f));
        Paint(Box("Acento",card,0,318,900,4),new Color(.45f,.9f,.62f));
        heading=Label("Titulo",card,"EL BOSQUE TE ESPERA",0,250,820,58,32);
        progress=Label("Progreso",card,"",0,190,800,34,20);
        Paint(Box("Separador",card,0,153,790,2),new Color(.23f,.4f,.31f));
        leftControls=Label("Controles_1",card,"",-208,30,370,240,20);leftControls.alignment=TextAlignmentOptions.MidlineLeft;leftControls.lineSpacing=8;
        rightControls=Label("Controles_2",card,"",208,30,370,240,20);rightControls.alignment=TextAlignmentOptions.MidlineLeft;rightControls.lineSpacing=8;
        Label("Ayuda",card,"F: rayo · ESPACIO: salto · E: rescate · 3: Marea · 4: Fénix",0,-111,800,46,18);
        TextMeshProUGUI label;continueButton=Button(card,"CONTINUAR",-238,out label);settingsButton=Button(card,"AJUSTES",0,out label);exitButton=Button(card,"VOLVER AL MENÚ",238,out exitLabel);
        settingsButton.onClick.AddListener(ExtincionInversa.Campaign.GameOptions.Open);continueButton.onClick.AddListener(Resume);exitButton.onClick.AddListener(RequestExit);
        var nav=continueButton.navigation;nav.mode=UnityEngine.UI.Navigation.Mode.Explicit;nav.selectOnRight=settingsButton;continueButton.navigation=nav;
        nav=settingsButton.navigation;nav.mode=UnityEngine.UI.Navigation.Mode.Explicit;nav.selectOnLeft=continueButton;nav.selectOnRight=exitButton;settingsButton.navigation=nav;
        nav=exitButton.navigation;nav.mode=UnityEngine.UI.Navigation.Mode.Explicit;nav.selectOnLeft=settingsButton;exitButton.navigation=nav;
        note=Label("Nota",card,"",0,-280,800,50,17);overlay.SetActive(false);
    }
}
