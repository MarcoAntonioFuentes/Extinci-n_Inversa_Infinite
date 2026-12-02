using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Optional desktop test controls. Omit if your game already handles attacks.
[DisallowMultipleComponent]
[RequireComponent(typeof(AlerionMotion))]
public class AlerionAttackInput : MonoBehaviour
{
    public bool enableTestInput = true;
    public bool leftMouseButton = true;
    public bool keyboardF = true;
    AlerionMotion motion;
    void Awake() { motion = GetComponent<AlerionMotion>(); }
    void Update()
    {
        if (!enableTestInput || Time.timeScale <= 0) return;
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        pressed = (leftMouseButton && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (keyboardF && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
        pressed = (leftMouseButton && Input.GetMouseButtonDown(0)) || (keyboardF && Input.GetKeyDown(KeyCode.F));
#endif
        if (pressed && motion) motion.Attack();
    }
}
