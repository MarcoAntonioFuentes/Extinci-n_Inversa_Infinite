using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ExtincionInversa.Campaign
{
    [DefaultExecutionOrder(600)]
    public sealed class GameOptions:MonoBehaviour
    {
        public static GameOptions Instance {get;private set;}
        public static bool IsOpen=>Instance&&Instance.canvas&&Instance.canvas.activeSelf;
        public bool IsConfirmation {get;private set;}
        GameObject canvas,settings,controls,confirmation,footer,tabs;
        TMP_FontAsset font;AudioSource uiSound;AudioClip uiClick;
        TextMeshProUGUI title,summary,confirmText;
        Slider master,music,effects,sensitivity;
        Toggle inverted,reduced,hints,vsync;
        Button[] qualities=new Button[3],difficulties=new Button[3];
        bool refreshing,ownedPause,padControls;TextMeshProUGUI controlLeft,controlRight,controlSwitch;
        ForestPauseMenu pause;
        GameObject selection;
        Action confirmed;
        public int VisibleLabelCount=>canvas?canvas.GetComponentsInChildren<TextMeshProUGUI>().Length:0;
        void Awake(){Instance=this;SceneManager.activeSceneChanged+=Changed;}
        void Changed(Scene a,Scene b){if(IsOpen)Close(false);}
        void Update(){
            var k=Keyboard.current;if(k==null)return;
            if(IsOpen&&(k.escapeKey.wasPressedThisFrame||(Gamepad.current!=null&&Gamepad.current.startButton.wasPressedThisFrame))){Close();return;}
            if(k.f10Key.wasPressedThisFrame){if(IsOpen)Close();else Open();}
        }
        public static void Open(){if(Instance)Instance.Show(0,null);}
        public static void ShowControls(){if(Instance)Instance.Show(1,null);}
        public static void ConfirmNewRun(Action action){if(Instance)Instance.Show(2,action);}
        void Show(int page,Action action){
            if(!canvas)Build();
            if(!IsOpen){
                pause=UnityEngine.Object.FindFirstObjectByType<ForestPauseMenu>();ownedPause=false;
                bool game=CampaignDirector.Instance!=null;
                if(game&&(!pause||!pause.IsPaused)){
                    if(!pause)return;pause.Open();if(!pause.IsPaused)return;ownedPause=true;
                }
                selection=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            }
            confirmed=action;IsConfirmation=page==2;
            settings.SetActive(page==0);controls.SetActive(page==1);confirmation.SetActive(page==2);
            footer.SetActive(page!=2);tabs.SetActive(page!=2);
            title.text=page==0?"AJUSTES DEL GUARDIÁN":page==1?"CONTROLES DE LA AVENTURA":"¿EMPEZAR DE NUEVO?";
            summary.text=page==0?"Configura la experiencia. Los cambios se guardan automáticamente.":page==1?"Combina movimiento, desvíos, poderes y restauración del mundo.":"El punto de control actual se reemplazará. Tus ajustes se conservan.";
            Refresh();canvas.SetActive(true);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(canvas.GetComponentInChildren<Button>().gameObject);
        }
        public void Close(bool restore=true){
            if(canvas)canvas.SetActive(false);confirmed=null;IsConfirmation=false;GamePreferences.Instance?.Flush();
            if(restore&&ownedPause&&pause)pause.Resume();ownedPause=false;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(selection&&selection.activeInHierarchy?selection:null);
        }
        void Confirm(){var action=confirmed;Close();action?.Invoke();}
        RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){
            var g=new GameObject(name,typeof(RectTransform));var r=(RectTransform)g.transform;r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        Image Paint(RectTransform r,Color color,bool ray=false){var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=ray;return image;}
        TextMeshProUGUI Label(Transform parent,string text,float x,float y,float w,float h,float size=24){
            var r=Rect("Texto",parent,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=new Color(.88f,.95f,.9f);t.alignment=TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;
        }
        Button Button(Transform parent,string text,float x,float y,float w,Action click){
            var r=Rect(text,parent,x,y,w,48);var image=Paint(r,new Color(.12f,.27f,.22f),true);var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.highlightedColor=colors.selectedColor=new Color(.63f,1,.78f);colors.pressedColor=new Color(.4f,.75f,.6f);button.colors=colors;
            var t=Label(r,text,0,0,w-16,45,21);t.alignment=TextAlignmentOptions.Center;button.onClick.AddListener(()=>{if(uiSound&&uiClick)uiSound.PlayOneShot(uiClick,.35f*GamePreferences.Effects);click();});return button;
        }
        Slider SliderRow(string text,float y,float min,float max,Action<float> changed){
            Label(settings.transform,text,-330,y,340,40,23);
            var r=Rect(text,settings.transform,170,y,520,30);var slider=r.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;
            Paint(Rect("Fondo",r,0,0,520,8),new Color(.12f,.2f,.18f),true);
            var area=Rect("Área de relleno",r,0,0,520,8);var fill=Rect("Relleno",area,0,0,0,0);fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;Paint(fill,new Color(.4f,.85f,.6f));slider.fillRect=fill;
            var handle=Rect("Manija",r,0,0,18,30);var handleImage=Paint(handle,new Color(.8f,.97f,.85f),true);slider.handleRect=handle;slider.targetGraphic=handleImage;
            var value=Label(settings.transform,"",490,y,86,38,21);
            slider.onValueChanged.AddListener(v=>{value.text=max>1?v.ToString("0.00")+"×":Mathf.RoundToInt(v*100)+"%";if(!refreshing)changed(v);});
            return slider;
        }
        Toggle ToggleRow(string text,float y,Action<bool> changed){
            var r=Rect(text,settings.transform,-462,y,30,30);var toggle=r.gameObject.AddComponent<Toggle>();var bg=Paint(r,new Color(.12f,.23f,.19f),true);toggle.targetGraphic=bg;
            var check=Rect("Marca",r,0,0,18,18);toggle.graphic=Paint(check,new Color(.5f,.94f,.7f));
            Label(settings.transform,text,90,y,1000,40,23);toggle.onValueChanged.AddListener(v=>{if(!refreshing)changed(v);});return toggle;
        }
        void Change(ActionRef edit){var p=GamePreferences.Instance.Capture();edit(ref p);GamePreferences.Instance.Apply(p);RefreshSummary();}
        delegate void ActionRef(ref GamePreferences.Profile profile);
        void RefreshSummary(){
            var p=GamePreferences.Instance.Capture();
            for(int i=0;i<3;i++){
                qualities[i].GetComponent<Image>().color=i==p.quality?new Color(.25f,.62f,.43f):new Color(.1f,.23f,.19f);
                difficulties[i].GetComponent<Image>().color=i==p.difficulty?new Color(.25f,.62f,.43f):new Color(.1f,.23f,.19f);
            }
        }
        void Refresh(){
            if(!settings)return;refreshing=true;var p=GamePreferences.Instance.Capture();
            master.value=p.master;music.value=p.music;effects.value=p.effects;sensitivity.value=p.sensitivity;
            master.onValueChanged.Invoke(master.value);music.onValueChanged.Invoke(music.value);effects.onValueChanged.Invoke(effects.value);sensitivity.onValueChanged.Invoke(sensitivity.value);
            inverted.isOn=p.invertY;reduced.isOn=p.reduceMotion;hints.isOn=p.hints;vsync.isOn=p.vsync;refreshing=false;RefreshSummary();
        }
        void Build(){
            uiSound=gameObject.AddComponent<AudioSource>();uiSound.playOnAwake=false;uiSound.spatialBlend=0;uiSound.priority=20;uiClick=Resources.Load<AudioClip>("MenuNature/menu_click");
            font=TMP_Settings.defaultFontAsset;
            foreach(var text in UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(text.font){font=text.font;break;}
            if(!EventSystem.current)new GameObject("Interfaz de ajustes",typeof(EventSystem),typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var root=Rect("Ajustes y controles",transform,0,0,1920,1080);canvas=root.gameObject;
            var c=canvas.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=300;
            var scaler=canvas.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            canvas.AddComponent<GraphicRaycaster>();Paint(root,new Color(.005f,.015f,.014f,.94f),true);
            var card=Rect("Panel",root,0,0,1190,950);Paint(card,new Color(.025f,.06f,.05f,.99f));
            Paint(Rect("Acento",card,0,473,1190,3),new Color(.45f,.9f,.62f));
            title=Label(card,"AJUSTES",0,414,1080,58,36);title.alignment=TextAlignmentOptions.Center;
            summary=Label(card,"",0,358,1080,52,20);summary.alignment=TextAlignmentOptions.Center;
            tabs=Rect("Pestañas",card,0,0,1100,900).gameObject;
            Button(tabs.transform,"AJUSTES",-160,302,280,()=>Show(0,null));Button(tabs.transform,"CONTROLES",160,302,280,()=>Show(1,null));
            settings=Rect("Opciones",card,0,0,1100,900).gameObject;
            master=SliderRow("Volumen general",236,0,1,v=>Change((ref GamePreferences.Profile p)=>p.master=v));
            music=SliderRow("Música y ambiente",184,0,1,v=>Change((ref GamePreferences.Profile p)=>p.music=v));
            effects=SliderRow("Efectos y pasos",132,0,1,v=>Change((ref GamePreferences.Profile p)=>p.effects=v));
            sensitivity=SliderRow("Sensibilidad de cámara",80,.4f,2.2f,v=>Change((ref GamePreferences.Profile p)=>p.sensitivity=v));
            inverted=ToggleRow("Invertir eje vertical",22,v=>Change((ref GamePreferences.Profile p)=>p.invertY=v));
            reduced=ToggleRow("Cámara suave: reducir sacudidas y pulsos",-27,v=>Change((ref GamePreferences.Profile p)=>p.reduceMotion=v));
            Button(settings.transform,"CAMBIAR HOMBRO",362,-27,246,()=>Change((ref GamePreferences.Profile p)=>p.shoulder=-p.shoulder));
            hints=ToggleRow("Consejos contextuales",-76,v=>Change((ref GamePreferences.Profile p)=>p.hints=v));
            vsync=ToggleRow("Sincronización vertical (desactivada: límite de 60 FPS)",-125,v=>Change((ref GamePreferences.Profile p)=>p.vsync=v));
            Label(settings.transform,"CALIDAD",-392,-192,210,45,21);Label(settings.transform,"DIFICULTAD",-392,-254,210,45,21);
            string[] q={"LIGERA","EQUILIBRADA","ALTA"},d={"EXPLORACIÓN","GUARDIÁN","DESAFÍO"};
            for(int i=0;i<3;i++){int index=i;qualities[i]=Button(settings.transform,q[i],-125+i*232,-192,218,()=>Change((ref GamePreferences.Profile p)=>p.quality=index));difficulties[i]=Button(settings.transform,d[i],-125+i*232,-254,218,()=>Change((ref GamePreferences.Profile p)=>p.difficulty=index));}
            Label(settings.transform,"Exploración reduce el daño recibido. Desafío exige más precisión.",0,-309,1010,45,19).alignment=TextAlignmentOptions.Center;
            controls=Rect("Guía de controles",card,0,0,1100,900).gameObject;
            string left="MOVIMIENTO\nWASD · Caminar   /   Ctrl · Correr\nRatón · Mirar   /   Espacio · Saltar\nShift · Esquivar y cancelar ataque\nV · Cambiar hombro de cámara\nG · Rastro vital hacia un objetivo\n\nCOMBATE\nClic · Lanzar / recobrar lanza\nClic derecho · Golpes fuertes alternos\nTab · Fijar / soltar objetivo\nRueda · Cambiar objetivo fijado";
            string right="DEFENSA Y PODERES\nC · Mantener guardia\nC justo antes del impacto · Desviar\nTras desvío o esquiva precisa:\nClic derecho · Contraataque\nQ · Furia cargada   /   R · Remate\nF · Rayo vital\n1 · Azhur   /   2 · Barrera de espinas\n3 · Marea   /   4 · Fénix (desbloqueables)\nE · Liberar animal   /   Escape · Pausa\nF10 · Ajustes";
            controlLeft=Label(controls.transform,left,-268,-20,495,580,23);controlRight=Label(controls.transform,right,268,-20,495,580,23);
            var switchButton=Button(controls.transform,"VER MANDO",0,-337,440,()=>{
                padControls=!padControls;
                controlLeft.text=padControls?@"MANDO · MOVIMIENTO
Stick izquierdo · Mover
Pulsar stick izquierdo · Correr
Stick derecho · Cámara
Pulsar stick derecho · Fijar objetivo
Inclinar stick derecho · Cambiar fijación
Botón sur · Saltar
Botón oeste · Lanzar / recobrar
D-pad derecha · Golpe fuerte
D-pad izquierda · Rastro vital":left;
                controlRight.text=padControls?@"MANDO · DEFENSA Y PODERES
VIEW / SELECT · Mantener guardia
Botón superior derecho · Esquiva
D-pad arriba · Furia
D-pad abajo · Remate
Botón norte · Azhur
Botón este · Espinas
Botón superior izquierdo · Liberar animal
Gatillos izquierdo / derecho · Marea / Fénix
START · Pausa / ajustes":right;
                controlSwitch.text=padControls?"VER TECLADO Y RATÓN":"VER MANDO";
            });controlSwitch=switchButton.GetComponentInChildren<TextMeshProUGUI>();
            footer=Rect("Pie",card,0,0,1100,900).gameObject;
            Button(footer.transform,"RESTABLECER",-260,-394,340,()=>{GamePreferences.Instance.ResetDefaults();Refresh();});
            Button(footer.transform,"LISTO",260,-394,340,()=>Close());
            confirmation=Rect("Confirmación",card,0,0,1100,900).gameObject;
            confirmText=Label(confirmation.transform,"Tu aventura guardada se reemplazará por una nueva.\nPuedes cancelar y elegir CONTINUAR en el menú.",0,90,980,160,30);confirmText.alignment=TextAlignmentOptions.Center;
            Button(confirmation.transform,"CANCELAR",-245,-145,390,()=>Close());
            Button(confirmation.transform,"EMPEZAR DE NUEVO",245,-145,390,Confirm);
            canvas.SetActive(false);
        }
        void OnDestroy(){SceneManager.activeSceneChanged-=Changed;if(Instance==this)Instance=null;}
    }
}