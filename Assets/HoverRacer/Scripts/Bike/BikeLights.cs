using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Lights on a bike, so it is not a dark shape on the darker tracks: a headlight (spot) that lights the road ahead,
    /// and a small, short-range light just above the bike that lights its own body and rider.
    /// Real-time lights without shadows. Each one costs extra shading on everything it reaches, which matters on Quest,
    /// so VR has them off by default (<see cref="RaceProfile.bikeLightsInVR"/>). Added at runtime by <see cref="RaceManager"/>.
    /// The lights hang on the bike's body (not the leaning "Visual"), so they never sway.
    /// </summary>
    public class BikeLights : MonoBehaviour
    {
        public Light Headlight { get; private set; }
        public Light BodyLight { get; private set; }

        /// <summary>True when this platform gets bike lights (flat screens, and VR only when switched on).</summary>
        public static bool Allowed(RaceProfile p)
        {
            if (p == null) return false;
            bool vr = UnityEngine.XR.XRSettings.isDeviceActive && !FlatMode.IsActive;
            return vr ? p.bikeLightsInVR : p.bikeLightsFlat;
        }

        /// <summary>Puts the lights on <paramref name="bike"/> (nothing when already there or not allowed here).</summary>
        public static BikeLights AddTo(HoverbikeController bike, RaceProfile p)
        {
            if (bike == null || !Allowed(p) || bike.GetComponentInChildren<BikeLights>() != null) return null;
            var lights = new GameObject("Bike Lights").AddComponent<BikeLights>();
            lights.transform.SetParent(bike.transform, false);
            lights.Build(p);
            return lights;
        }

        void Build(RaceProfile p)
        {
            if (p.headlightIntensity > 0f)
            {
                Headlight = MakeLight("Headlight", LightType.Spot, p.headlightColor, p.headlightIntensity, p.headlightRange);
                Headlight.spotAngle = p.headlightAngle;
                Headlight.innerSpotAngle = p.headlightAngle * 0.5f;
                Headlight.transform.localPosition = p.headlightOffset;
                Headlight.transform.localRotation = Quaternion.Euler(p.headlightTilt, 0f, 0f); // a little down onto the road
            }
            if (p.bodyLightIntensity > 0f)
            {
                BodyLight = MakeLight("Body Light", LightType.Point, p.bodyLightColor, p.bodyLightIntensity, p.bodyLightRange);
                BodyLight.transform.localPosition = p.bodyLightOffset;
            }
        }

        Light MakeLight(string name, LightType type, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
            light.bounceIntensity = 0f;
            return light;
        }
    }
}
