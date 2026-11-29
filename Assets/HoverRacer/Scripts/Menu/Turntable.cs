using UnityEngine;

namespace HoverRacer
{
    /// <summary>Slowly spins an object around the world up axis (the bike on the title screen).</summary>
    public class Turntable : MonoBehaviour
    {
        public float degreesPerSecond = 12f;

        void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
    }
}
