using UnityEngine;
using UnityEngine.UI;

namespace ExtincionInversa.UI
{
    public class AbilityIconUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image cooldownFillImage;

        public void SetIcon(Sprite sprite)
        {
            if (sprite == null || iconImage == null) return;
            iconImage.sprite = sprite;
        }

        /// <summary>0 = sin cooldown (icono despejado). 1 = recién usada (overlay completo).</summary>
        public void SetCooldownFraction(float fraction)
        {
            if (cooldownFillImage == null) return;
            cooldownFillImage.fillAmount = Mathf.Clamp01(fraction);
        }
    }
}