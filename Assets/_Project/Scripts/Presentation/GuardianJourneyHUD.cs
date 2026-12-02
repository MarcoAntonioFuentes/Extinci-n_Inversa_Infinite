using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using ExtincionInversa.Player;
using ExtincionInversa.Abilities;
using ExtincionInversa.Ecosystem;

// Presentation only: progress, health and cooldowns remain owned by gameplay.
[DisallowMultipleComponent]
public sealed class GuardianJourneyHUD : MonoBehaviour
{
    public TextMeshProUGUI objectiveProgress, objectiveHint, wolfStatus, barrierStatus;
    public TextMeshProUGUI wolfKey, barrierKey, rescuePrompt, healthCaption;
    public UnityEngine.UI.Image objectiveFill, wolfAccent, barrierAccent;
    public PlayerAbilities abilities;
    public PlayerHealth health;
    public EcosystemManager ecosystem;
    readonly Color readyColor = new Color(.55f, .94f, .68f);
    readonly Color waitingColor = new Color(.82f, .83f, .77f);
    float refreshAt;
    bool gamepad;

    void Awake() { if (!GetComponent<ForestPauseMenu>()) gameObject.AddComponent<ForestPauseMenu>(); if (!GetComponent<EnemyFocusHUD>()) gameObject.AddComponent<EnemyFocusHUD>(); if (!GetComponent<RescueCelebrationHUD>()) gameObject.AddComponent<RescueCelebrationHUD>(); }
    void OnEnable()
    {
        InputSystem.onActionChange += OnActionChange;
        refreshAt = 0f;
    }
    void Start() { Refresh(); }
    void OnDisable() { InputSystem.onActionChange -= OnActionChange; }
    void OnActionChange(object source, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed || !(source is InputAction action)) return;
        if (action.activeControl == null) return;
        bool usingPad = action.activeControl.device is Gamepad;
        if (!usingPad && !(action.activeControl.device is Keyboard) && !(action.activeControl.device is Mouse)) return;
        if (gamepad == usingPad) return;
        gamepad = usingPad;
        refreshAt = 0f;
    }
    void Update()
    {
        if (Time.unscaledTime < refreshAt) return;
        refreshAt = Time.unscaledTime + .1f;
        Refresh();
    }
    static void Label(TextMeshProUGUI text, string value)
    {
        if (text && text.text != value) text.text = value;
    }
    void Refresh()
    {
        float progress = ecosystem ? ecosystem.RestorationLevel : 0f;
        float goal = ecosystem ? ecosystem.VictoryThreshold : 1f;
        if (objectiveFill) objectiveFill.fillAmount = Mathf.Clamp01(progress / Mathf.Max(.001f, goal));
        Label(objectiveProgress, ecosystem
            ? $"RESTAURACIÓN  {Mathf.RoundToInt(progress * 100)}%  /  META {Mathf.RoundToInt(goal * 100)}%"
            : "EXPLORA EL BOSQUE");
        Label(objectiveHint, ExtincionInversa.Campaign.CampaignDirector.Instance?ExtincionInversa.Campaign.CampaignDirector.Instance.CurrentObjective:progress >= goal ? "El bosque vuelve a respirar."
            : "Purifica amenazas y libera animales.\nLas espinas inmovilizan la maquinaria.");
        bool alive = !health || !health.IsDead;
        PaintAbility(wolfStatus, wolfAccent, abilities ? abilities.SpectralWolfCooldownRemaining : 0f,
            alive && abilities && abilities.HasSpectralWolf);
        PaintAbility(barrierStatus, barrierAccent, abilities ? abilities.ThornBarrierCooldownRemaining : 0f,
            alive && abilities && abilities.HasThornBarrier);
        var pad = Gamepad.current;
        Label(wolfKey, gamepad && pad != null ? pad.buttonNorth.displayName : "1");
        Label(barrierKey, gamepad && pad != null ? pad.buttonEast.displayName : "2");
        string key = gamepad && pad != null ? pad.leftShoulder.displayName : "E";
        Label(rescuePrompt, $"[ {key} ]  LIBERAR ANIMAL");
        if (health)
        {
            bool low = !health.IsDead && health.CurrentHealth <= health.MaxHealth * .3f;
            Label(healthCaption, health.IsDead ? "EL GUARDIÁN HA CAÍDO" : low ? "VIDA BAJA · EVITA LOS GOLPES" : "VIDA DEL GUARDIÁN");
            if (healthCaption) healthCaption.color = low ? new Color(1f,.52f,.42f) : waitingColor;
        }
    }
    void PaintAbility(TextMeshProUGUI label, UnityEngine.UI.Image accent, float seconds, bool available)
    {
        bool ready = available && seconds <= 0f;
        Label(label, !available ? "INACTIVA" : ready ? "LISTA" : $"{Mathf.CeilToInt(seconds)} s");
        Color color = ready ? readyColor : waitingColor;
        if (label) label.color = color;
        if (accent) accent.color = color;
    }
}
