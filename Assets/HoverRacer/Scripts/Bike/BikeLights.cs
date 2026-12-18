using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Lights in the bike's lamps, so bikes show up on the darker tracks: a white spot in each headlight that lights the
    /// road ahead, and a short red light in each tail light. Real-time lights without shadows. They sit on the bike model
    /// ("Visual", so they lean with it); where the lamps are comes from the <see cref="BikeDefinition"/> of the model.
    /// The player switches them in the options (<see cref="LightSettings"/>), live; colours, brightness and reach are in
    /// the <see cref="RaceProfile"/> ("Bike lights"). Added at runtime by <see cref="RaceManager"/>.
    /// Each light costs extra shading on everything it reaches (notably on Quest), hence the options.
    /// </summary>
    public class BikeLights : MonoBehaviour
    {
        readonly List<Light> headlights = new List<Light>();
        readonly List<Light> taillights = new List<Light>();

        /// <summary>
        /// Puts the lights on <paramref name="bike"/> at the lamps of <paramref name="model"/> (null = the default
        /// Airbolt positions). Nothing when the bike already has them.
        /// </summary>
        public static BikeLights AddTo(HoverbikeController bike, BikeDefinition model, RaceProfile p)
        {
            if (bike == null || p == null || bike.GetComponentInChildren<BikeLights>(true) != null) return null;
            Transform parent = bike.visual != null ? bike.visual : bike.transform;
            var lights = new GameObject("Bike Lights").AddComponent<BikeLights>();
            lights.transform.SetParent(parent, false);
            lights.Build(model != null ? model.lamps : BikeLamps.Airbolt, p);
            lights.Update();
            return lights;
        }

        void Build(BikeLamps lamps, RaceProfile p)
        {
            foreach (Vector3 at in new[] { lamps.headlightLeft, lamps.headlightRight })
            {
                Light l = MakeLight("Headlight", LightType.Spot, p.headlightColor, p.headlightIntensity, p.headlightRange, at);
                l.spotAngle = p.headlightAngle;
                l.innerSpotAngle = p.headlightAngle * 0.5f;
                l.transform.localRotation = Quaternion.Euler(p.headlightTilt, 0f, 0f); // a little down onto the road
                headlights.Add(l);
            }
            foreach (Vector3 at in new[] { lamps.taillightLeft, lamps.taillightRight })
                taillights.Add(MakeLight("Tail Light", LightType.Point, p.taillightColor, p.taillightIntensity, p.taillightRange, at));
        }

        Light MakeLight(string name, LightType type, Color color, float intensity, float range, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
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

        // The options can be changed during the race (pause menu): follow them
        void Update()
        {
            bool head = LightSettings.Headlights, tail = LightSettings.Taillights;
            foreach (Light l in headlights) if (l != null && l.enabled != head) l.enabled = head;
            foreach (Light l in taillights) if (l != null && l.enabled != tail) l.enabled = tail;
        }
    }

    /// <summary>Where a bike model's lamps are (m, model space: x right, y up, z forward).</summary>
    [System.Serializable]
    public struct BikeLamps
    {
        public Vector3 headlightLeft;
        public Vector3 headlightRight;
        public Vector3 taillightLeft;
        public Vector3 taillightRight;

        /// <summary>The Airbolt's lamps, measured on its mesh (centres of the 'Airbolt_Lights' material areas).</summary>
        public static BikeLamps Airbolt => new BikeLamps
        {
            headlightLeft = new Vector3(-0.19f, 0f, 0.6f),
            headlightRight = new Vector3(0.19f, 0f, 0.6f),
            taillightLeft = new Vector3(-0.25f, -0.02f, -2.0f),
            taillightRight = new Vector3(0.25f, -0.02f, -2.0f),
        };
    }

    /// <summary>The player's light options (Options > General). Stored in PlayerPrefs.</summary>
    public static class LightSettings
    {
        const string PrefHeadlights = "HoverRacer.Lights.Head";
        const string PrefTaillights = "HoverRacer.Lights.Tail";

        /// <summary>Until the player decides: on for flat screens, off in VR (real-time lights cost GPU time on Quest).</summary>
        static int Default => UnityEngine.XR.XRSettings.isDeviceActive && !FlatMode.IsActive ? 0 : 1;

        public static bool Headlights
        {
            get => PlayerPrefs.GetInt(PrefHeadlights, Default) != 0;
            set { PlayerPrefs.SetInt(PrefHeadlights, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Taillights
        {
            get => PlayerPrefs.GetInt(PrefTaillights, Default) != 0;
            set { PlayerPrefs.SetInt(PrefTaillights, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
