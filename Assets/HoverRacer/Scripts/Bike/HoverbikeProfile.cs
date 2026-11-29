using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Alle Fahr-Werte eines Hoverbikes an einem Ort. Physik und Optik sind getrennt:
    /// Ein neues Bike-Design = neues Modell + (optional) neues Profil.
    /// Tipp: Werte im Play-Mode ändern - ScriptableObjects behalten die Änderung!
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Hoverbike Profil", fileName = "NewHoverbikeProfile")]
    public class HoverbikeProfile : ScriptableObject
    {
        [Header("Schweben")]
        [Tooltip("Ziel-Schwebehöhe über der Strecke (m)")]
        public float hoverHeight = 1.1f;
        [Tooltip("Federhärte: wie stark die Höhe korrigiert wird")]
        public float hoverStiffness = 120f;
        [Tooltip("Dämpfung: verhindert Nachwippen (kritisch gedämpft ca. 2*sqrt(Federhärte))")]
        public float hoverDamping = 16f;
        [Tooltip("Begrenzung der Schwebe-Beschleunigung (m/s²)")]
        public float maxHoverAccel = 150f;
        [Tooltip("Wie weit die Sonden nach unten suchen (m)")]
        public float probeLength = 6f;
        [Tooltip("'Magnetische' Anziehung zur Strecke - hält dich in Röhren und Loopings")]
        public float trackGravity = 25f;
        [Tooltip("Wie schnell sich das Bike an die Streckenneigung anpasst")]
        public float alignSpeed = 10f;

        [Header("In der Luft")]
        public float airGravity = 25f;
        [Tooltip("Wie schnell die Schwerkraft in der Luft wieder nach 'unten' (Welt) dreht")]
        public float airGravityReturn = 0.6f;
        public float airAlignSpeed = 1.5f;
        [Range(0f, 1f)] public float airThrustFactor = 0.3f;
        [Range(0f, 1f)] public float airGripFactor = 0.2f;

        [Header("Antrieb")]
        [Tooltip("Höchstgeschwindigkeit in m/s (x 3.6 = km/h)")]
        public float maxSpeed = 75f;
        [Tooltip("Schub-Beschleunigung (m/s²)")]
        public float thrust = 28f;
        [Tooltip("Ausrollwiderstand ohne Gas")]
        public float coastDrag = 0.15f;
        [Tooltip("Bremsstärke")]
        public float brakeStrength = 1.2f;
        [Tooltip("Zusätzliche Höchstgeschwindigkeit beim Ducken (nach vorne lehnen), 0.08 = +8%")]
        public float tuckSpeedBonus = 0.08f;

        [Header("Lenkung")]
        [Tooltip("Drehrate in Grad/s bei voller Neigung")]
        public float steerRate = 85f;
        [Tooltip("Lenkfaktor bei Höchstgeschwindigkeit (kleiner = ruhiger bei hohem Tempo)")]
        [Range(0.1f, 1f)] public float highSpeedSteerFactor = 0.55f;
        [Tooltip("Bremse + Lenken = engere Kurve (Airbrake-Gefühl)")]
        public float brakeSteerBonus = 0.4f;
        [Tooltip("Seitenhaftung: hoch = schienenartig, tief = driftig")]
        public float grip = 6f;

        [Header("Optik")]
        [Tooltip("Maximale sichtbare Schräglage des Bike-Modells (Grad)")]
        public float visualLeanAngle = 28f;
        public float visualLeanSpeed = 6f;
    }
}
