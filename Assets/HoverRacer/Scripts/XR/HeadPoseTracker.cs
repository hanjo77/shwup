using UnityEngine;
using UnityEngine.XR;

namespace HoverRacer
{
    /// <summary>
    /// Liest die Kopfposition des Headsets und bewegt die Kamera relativ zum Sitzplatz auf dem Bike.
    /// "Zentrieren" merkt sich deine neutrale Sitzhaltung - jede Abweichung davon ist deine Neigung.
    /// Ohne Headset passiert nichts (Desktop-Test mit Tastatur).
    /// Hängt an der Kamera, die ein Kind des "CameraRig" (= Sitzpunkt) auf dem Bike ist.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class HeadPoseTracker : MonoBehaviour
    {
        [Tooltip("Nach dem Aufsetzen automatisch neu zentrieren (einmal kurz still sitzen)")]
        public bool autoRecenter = true;
        public float autoRecenterDelay = 1.5f;

        public bool IsTracking { get; private set; }
        public bool IsCalibrated { get; private set; }

        /// <summary>Kopfversatz gegenüber der neutralen Haltung, im Bike-Koordinatensystem (m).</summary>
        public Vector3 LocalOffset => IsTracking ? transform.localPosition : Vector3.zero;

        /// <summary>Kopfneigung seitlich in Grad (positiv = nach links gekippt).</summary>
        public float RollDegrees => IsTracking ? Mathf.DeltaAngle(0f, transform.localEulerAngles.z) : 0f;

        public event System.Action Recentered;

        Vector3 rawPos;
        Quaternion rawRot = Quaternion.identity;
        Vector3 neutralPos;
        Quaternion neutralInv = Quaternion.identity;
        float trackingTime;
        bool delayedRecenterDone;

        void OnEnable() => Application.onBeforeRender += OnBeforeRender;
        void OnDisable() => Application.onBeforeRender -= OnBeforeRender;

        void Update()
        {
            Poll();
            if (IsTracking)
            {
                if (!IsCalibrated) Recenter(); // sofort grob zentrieren
                trackingTime += Time.deltaTime;
                if (autoRecenter && !delayedRecenterDone && trackingTime > autoRecenterDelay)
                {
                    delayedRecenterDone = true;
                    Recenter(); // nochmals, wenn der Spieler sitzt
                }
            }
            Apply();
        }

        // Kurz vor dem Rendern nochmals lesen = weniger Latenz
        void OnBeforeRender()
        {
            Poll();
            Apply();
        }

        void Poll()
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!device.isValid) device = InputDevices.GetDeviceAtXRNode(XRNode.Head);

            IsTracking = device.isValid &&
                         (device.TryGetFeatureValue(CommonUsages.centerEyePosition, out rawPos) ||
                          device.TryGetFeatureValue(CommonUsages.devicePosition, out rawPos));

            if (IsTracking &&
                !device.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rawRot) &&
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out rawRot))
            {
                rawRot = Quaternion.identity;
            }
        }

        void Apply()
        {
            if (!IsTracking) return;
            transform.localPosition = neutralInv * (rawPos - neutralPos);
            transform.localRotation = neutralInv * rawRot;
        }

        /// <summary>Aktuelle Kopfhaltung als neutral übernehmen (nur Blickrichtung, nicht Kopfneigung).</summary>
        public void Recenter()
        {
            if (!IsTracking) return;
            neutralPos = rawPos;
            neutralInv = Quaternion.Inverse(Quaternion.Euler(0f, rawRot.eulerAngles.y, 0f));
            IsCalibrated = true;
            Recentered?.Invoke();
        }
    }
}
