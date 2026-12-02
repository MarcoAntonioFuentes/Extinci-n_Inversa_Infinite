using UnityEngine;
using ExtincionInversa.Enemies;

namespace ExtincionInversa.Visuals
{
    // Solo anima hijos visuales. No controla navegación, daño ni colisiones.
    [DisallowMultipleComponent]
    public sealed class ExcavadoraMovimientoVisual : MonoBehaviour
    {
        [Header("Movimiento existente")]
        public Transform movementRoot;
        public bool animar = true;
        [Range(0f, 1f)] public float vibracion = 0.35f;
        [Range(0f, 1f)] public float movimientoBrazo = 0.45f;

        [Header("Referencias creadas automáticamente")]
        public Transform torreta;
        public Transform brazo;
        public Transform antebrazo;
        public Transform pala;
        public Transform baliza;
        public Transform pistonBase;
        public Transform pistonExtremo;
        public Transform camisaPiston;
        public Transform varillaPiston;
        public Transform[] orugaIzquierda;
        public Transform[] orugaDerecha;
        public Transform[] ruedasIzquierdas;
        public Transform[] ruedasDerechas;

        private EnemyController enemy;
        private ExtincionInversa.Campaign.RegionalEnemy regional;
        private Vector3 lastPosition;
        private Vector3 lastForward;
        private Vector3 turretPosition;
        private float leftTravel;
        private float rightTravel;
        private float smoothedSpeed;
        private float phase;
        private bool stopped;

        public const float TrackHalfLength = 0.9f;
        public const float TrackRadius = 0.34f;
        public const float TrackHeight = 0.42f;
        public const float TrackX = 0.94f;
        public const float WheelRadius = 0.28f;
        public static float TrackLength => 4f * TrackHalfLength + 2f * Mathf.PI * TrackRadius;

        private void Awake()
        {
            if (movementRoot == null)
                movementRoot = transform.parent != null ? transform.parent : transform;
            enemy = movementRoot.GetComponentInParent<EnemyController>();
            if (torreta != null) turretPosition = torreta.localPosition;
            ResetSample();
        }

        private void OnEnable() { ResetSample(); }

        private void ResetSample()
        {
            Transform sample = movementRoot != null ? movementRoot : transform;
            lastPosition = sample.position;
            lastForward = sample.forward;
        }

        private void LateUpdate()
        {
            if (movementRoot == null) return;
            Vector3 delta = movementRoot.position - lastPosition;
            float turn = Vector3.SignedAngle(lastForward, movementRoot.forward, Vector3.up) * Mathf.Deg2Rad;
            lastPosition = movementRoot.position;
            lastForward = movementRoot.forward;

            // No modifica materiales: permite que el sistema de purificación los cambie.
            if (enemy != null && enemy.CurrentState == EnemyController.EnemyState.Purified)
                StopMachinery();
            if (!animar || stopped || Time.deltaTime <= 0f) return;
            if(!regional)regional=movementRoot.GetComponentInParent<ExtincionInversa.Campaign.RegionalEnemy>();
            if(regional&&(regional.IsStunned||regional.GetComponent<EnemyAI>()&&regional.GetComponent<EnemyAI>().IsBlocked))return;

            // Ignorar teletransportes para que las orugas no den saltos visuales.
            if (delta.sqrMagnitude > 16f) delta = Vector3.zero;
            float scale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.z));
            float distance = Vector3.Dot(delta, movementRoot.forward) / scale;
            leftTravel += distance + turn * TrackX;
            rightTravel += distance - turn * TrackX;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, delta.magnitude / Time.deltaTime,
                1f - Mathf.Exp(-6f * Time.deltaTime));
            phase += Time.deltaTime;

            PlaceTrack(orugaIzquierda, -TrackX, leftTravel);
            PlaceTrack(orugaDerecha, TrackX, rightTravel);
            SpinWheels(ruedasIzquierdas, leftTravel);
            SpinWheels(ruedasDerechas, rightTravel);

            float intensity = Mathf.Clamp01(smoothedSpeed / 3f);
            if (torreta != null)
            {
                torreta.localPosition = turretPosition + Vector3.up *
                    (Mathf.Sin(phase * 28f) * 0.012f * vibracion * (0.3f + intensity));
                torreta.localRotation = Quaternion.Euler(
                    Mathf.Sin(phase * 2.3f) * 0.7f * intensity,
                    Mathf.Sin(phase * 0.65f) * 3f * movimientoBrazo,
                    Mathf.Sin(phase * 2.8f) * 0.6f * intensity);
            }
            if (brazo != null) brazo.localRotation = Quaternion.Euler(
                -43f + Mathf.Sin(phase * 0.85f) * 4f * movimientoBrazo, 0f, 0f);
            if (antebrazo != null) antebrazo.localRotation = Quaternion.Euler(
                93f + Mathf.Sin(phase * 0.85f + 0.8f) * 7f * movimientoBrazo, 0f, 0f);
            if (pala != null) pala.localRotation = Quaternion.Euler(
                -35f + Mathf.Sin(phase * 0.85f + 1.3f) * 8f * movimientoBrazo, 0f, 0f);
            if (baliza != null) baliza.Rotate(0f, 130f * Time.deltaTime, 0f, Space.Self);
            if(regional&&regional.IsMachine&&regional.AttackMotionActive){
                float load=regional.WindupProgress;float release=regional.IsPreparing?0:Mathf.Clamp01((regional.AttackMotionProgress-.69f)/.2f);
                float weight=regional.IsPreparing?Mathf.SmoothStep(0,1,load):1-Mathf.Clamp01((regional.AttackMotionProgress-.88f)/.12f);
                if(brazo)brazo.localRotation=Quaternion.Euler(Mathf.Lerp(-43,Mathf.Lerp(-82,-12,release),weight),0,0);
                if(antebrazo)antebrazo.localRotation=Quaternion.Euler(Mathf.Lerp(93,Mathf.Lerp(120,57,release),weight),0,0);
                if(pala)pala.localRotation=Quaternion.Euler(Mathf.Lerp(-35,-62,weight),0,0);
            }
            UpdatePiston();
        }

        public void StopMachinery() { stopped = true; }

        private static void SpinWheels(Transform[] wheels, float travel)
        {
            if (wheels == null) return;
            foreach (Transform wheel in wheels)
                if (wheel != null) wheel.localRotation =
                    Quaternion.Euler(travel / WheelRadius * Mathf.Rad2Deg, 0f, 0f);
        }

        public static void PlaceTrack(Transform[] links, float x, float travel)
        {
            if (links == null || links.Length == 0) return;
            for (int i = 0; i < links.Length; i++)
            {
                if (links[i] == null) continue;
                TrackPoint(i * TrackLength / links.Length - travel, out Vector3 point, out Vector3 tangent);
                point.x = x;
                links[i].localPosition = point;
                links[i].localRotation = Quaternion.LookRotation(tangent, Vector3.Cross(tangent, Vector3.right));
            }
        }

        public static void TrackPoint(float distance, out Vector3 point, out Vector3 tangent)
        {
            float s = Mathf.Repeat(distance, TrackLength);
            float line = 2f * TrackHalfLength;
            float arc = Mathf.PI * TrackRadius;
            if (s < line)
            {
                point = new Vector3(0f, TrackHeight + TrackRadius, -TrackHalfLength + s);
                tangent = Vector3.forward;
            }
            else if (s < line + arc)
            {
                float a = (s - line) / TrackRadius;
                point = new Vector3(0f, TrackHeight + TrackRadius * Mathf.Cos(a),
                    TrackHalfLength + TrackRadius * Mathf.Sin(a));
                tangent = new Vector3(0f, -Mathf.Sin(a), Mathf.Cos(a));
            }
            else if (s < line * 2f + arc)
            {
                point = new Vector3(0f, TrackHeight - TrackRadius,
                    TrackHalfLength - (s - line - arc));
                tangent = Vector3.back;
            }
            else
            {
                float a = (s - line * 2f - arc) / TrackRadius;
                point = new Vector3(0f, TrackHeight - TrackRadius * Mathf.Cos(a),
                    -TrackHalfLength - TrackRadius * Mathf.Sin(a));
                tangent = new Vector3(0f, Mathf.Sin(a), -Mathf.Cos(a));
            }
        }

        public void UpdatePiston()
        {
            if (pistonBase == null || pistonExtremo == null || camisaPiston == null || varillaPiston == null) return;
            Transform parent = camisaPiston.parent;
            Vector3 a = parent.InverseTransformPoint(pistonBase.position);
            Vector3 b = parent.InverseTransformPoint(pistonExtremo.position);
            Vector3 mid = Vector3.Lerp(a, b, 0.58f);
            FitCylinder(camisaPiston, a, mid, 0.115f);
            FitCylinder(varillaPiston, mid, b, 0.065f);
        }

        private static void FitCylinder(Transform part, Vector3 a, Vector3 b, float diameter)
        {
            Vector3 d = b - a;
            part.localPosition = (a + b) * 0.5f;
            if (d.sqrMagnitude > 0.00001f)
                part.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            part.localScale = new Vector3(diameter, d.magnitude * 0.5f, diameter);
        }
    }
}
