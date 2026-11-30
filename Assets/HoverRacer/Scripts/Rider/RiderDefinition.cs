using UnityEngine;

namespace HoverRacer
{
    /// <summary>Which colour the rider's suit (the paint areas of the rider texture) gets.</summary>
    public enum RiderPaint
    {
        [Tooltip("Same ZX Spectrum colour as the bike")] SameAsBike,
        [Tooltip("Always the colour set below")] Fixed,
        [Tooltip("Keep the grey of the texture")] None
    }

    /// <summary>
    /// A rider who sits on a hoverbike: the model plus everything the <see cref="RiderRig"/> needs to move it.
    /// The model is prepared with Tools/Blender/prepare_rider.py, so its rest pose already is the riding pose.
    /// Bike Definitions point to a Rider Definition (field "Rider"), so one rider can ride many bikes.
    /// Create one with Assets > Create > HoverRacer > Rider Definition.
    /// </summary>
    [CreateAssetMenu(menuName = "HoverRacer/Rider Definition", fileName = "NewRider")]
    public class RiderDefinition : ScriptableObject
    {
        [Tooltip("Rigged model in riding pose (bike space: +Z forward, origin = bike centre)")]
        public GameObject modelPrefab;

        [Header("Paint (models with the 'HoverRacer/Bike Paint' shader)")]
        public RiderPaint paint = RiderPaint.SameAsBike;
        [Tooltip("Colour for 'Fixed'")]
        public SpectrumColor fixedColor = SpectrumColor.White;
        public bool fixedBright = true;

        [Header("Bones ({side} is replaced by 'L' or 'R')")]
        [Tooltip("Spine bones from the hips upwards; they bend the upper body")]
        public string[] spineBones = { "Abdomen", "Torso", "Chest" };
        [Tooltip("Bone at the base of the neck; for the player it is moved under the VR camera")]
        public string neckBone = "Neck";
        public string upperArmBone = "UpperArm.{side}";
        public string lowerArmBone = "LowerArm.{side}";
        public string handBone = "Wrist.{side}";
        [Tooltip("A finger bone: wrist -> this bone = direction the hand points to")]
        public string fingerBone = "Middle2.{side}";
        [Tooltip("A thumb bone: tells which way the hand is turned")]
        public string thumbBone = "Thumb2.{side}";
        [Tooltip("Meshes whose name contains this are hidden on the player's own rider (the head would block the camera)")]
        public string headMeshTag = "_Head";

        [Header("Opponents")]
        [Tooltip("Extra sideways lean of the upper body at full steering (degrees), on top of the bike's own lean")]
        [Range(0f, 40f)] public float bodyLeanAngle = 12f;
        [Tooltip("How quickly the upper body follows the steering")]
        public float leanSpeed = 6f;

        [Header("Player (VR)")]
        [Tooltip("At race start, move the VR camera (CameraRig) into the rider's eyes, so your real head and the body match. " +
                 "Off = keep the CameraRig where the scene has it (the body may then end up around the camera)")]
        public bool moveCameraToEyes = true;
        [Tooltip("The rider's eyes relative to the head bone (m, bike space: x right, y up, z forward)")]
        public Vector3 eyesFromHeadBone = new Vector3(0f, 0.1f, 0.085f);
        [Tooltip("Move the cockpit HUD by the same amount as the camera, so it stays where it was in front of the eyes")]
        public bool moveHudWithCamera = true;
        [Tooltip("Name of the head bone (used to find the eyes)")]
        public string headBone = "Head";
        [Tooltip("Maximum bend per spine bone (degrees), so extreme head movements don't fold the body")]
        [Range(0f, 90f)] public float maxSpineBend = 35f;
        [Tooltip("Off (default) = the player's hands stay on the grips, only the head is followed (you steer by leaning). " +
                 "On = the arms follow the VR controllers")]
        public bool handsFollowControllers = false;
        [Tooltip("Wrist relative to the RIGHT controller (controller space, m); the left hand is mirrored")]
        public Vector3 wristFromController = new Vector3(0f, -0.01f, -0.07f);
        [Tooltip("Extra rotation of the RIGHT hand relative to the controller (degrees); the left hand is mirrored")]
        public Vector3 handRotation = new Vector3(20f, 0f, 0f);

        /// <summary>Bone name for one side ("L" or "R").</summary>
        public static string Side(string pattern, string side) => pattern != null ? pattern.Replace("{side}", side) : null;

        /// <summary>Suit colour for a bike of the given paint colour, or null to keep the texture.</summary>
        public Color? SuitColor(Color bikePaint) => paint switch
        {
            RiderPaint.SameAsBike => bikePaint,
            RiderPaint.Fixed => SpectrumPalette.ToColor(fixedColor, fixedBright),
            _ => null
        };
    }
}
