using UnityEngine;

namespace ExtincionInversa.Abilities
{
    [CreateAssetMenu(fileName = "AbilityData_", menuName = "ExtincionInversa/Ability Data")]
    public class AbilityData : ScriptableObject
    {
        [Header("Identidad")]
        public string abilityName = "Nueva Habilidad";

        [Header("Cooldown")]
        public float cooldown = 5f;

        [Header("Icono (para UI futura)")]
        public Sprite icon;
    }
}