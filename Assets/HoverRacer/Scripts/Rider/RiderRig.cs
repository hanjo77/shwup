using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace HoverRacer
{
    /// <summary>
    /// Moves a rider model on its bike. The model's rest pose already is the riding pose (see prepare_rider.py);
    /// every frame this component starts again from that pose and adds:
    ///  - Opponents: the upper body leans into the turn, hands stay on the grips.
    ///  - Player: the spine bends so the neck sits under the VR camera (your real head), the hands stay on the
    ///    grips (two-bone IK adjusts the arms) and the head is hidden, so it never blocks your view.
    ///    Optionally (Rider Definition "Hands Follow Controllers") the arms follow the VR controllers instead.
    /// Added and set up by <see cref="BikeDefinition"/> when a race starts; the camera itself is never moved (comfort).
    /// </summary>
    public class RiderRig : MonoBehaviour
    {
        RiderDefinition def;
        BikeControls controls;
        HeadPoseTracker head;    // only set for the player's own rider
        Transform bikeSpace;     // the bike's "Visual": grips are given in its space
        Vector3[] grips = new Vector3[2];
        bool useGrips;

        Transform[] spine;
        Transform neck;
        Transform rig;            // the player's CameraRig (seat point); the camera moves inside it with the real head
        Vector3 neckInRig;        // rest position of the neck in rig space = where it belongs when the head is in its neutral pose
        readonly Arm[] arms = new Arm[2];
        readonly List<Transform> posed = new List<Transform>();
        readonly List<Quaternion> restRotations = new List<Quaternion>();
        float lean;

        class Arm
        {
            public Transform upper, lower, hand;
            public XRNode node;
            public float mirror;          // +1 right, -1 left (mirrors the controller offsets)
            public Quaternion handAxes;   // hand's "fingers forward, thumb up" frame, in hand bone space
        }

        public bool IsPlayer => head != null;

        /// <summary>
        /// Connects the rider to its bike. <paramref name="playerHead"/> = the VR camera's tracker for the player's
        /// own rider, null for opponents and the menu turntable. <paramref name="gripLeft"/>/<paramref name="gripRight"/>
        /// are wrist positions in <paramref name="bikeVisual"/> space (null = keep the hands where the model has them).
        /// </summary>
        public void Setup(RiderDefinition definition, Transform bikeVisual, BikeControls bikeControls, HeadPoseTracker playerHead,
                          Vector3? gripLeft, Vector3? gripRight)
        {
            def = definition;
            bikeSpace = bikeVisual;
            controls = bikeControls;
            head = playerHead;
            useGrips = gripLeft.HasValue && gripRight.HasValue;
            if (useGrips) { grips[0] = gripLeft.Value; grips[1] = gripRight.Value; }

            var spineList = new List<Transform>();
            foreach (string bone in def.spineBones)
            {
                Transform t = Find(bone);
                if (t != null) spineList.Add(t);
            }
            spine = spineList.ToArray();
            neck = Find(def.neckBone);
            string[] sides = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                string s = sides[i];
                var arm = new Arm
                {
                    upper = Find(RiderDefinition.Side(def.upperArmBone, s)),
                    lower = Find(RiderDefinition.Side(def.lowerArmBone, s)),
                    hand = Find(RiderDefinition.Side(def.handBone, s)),
                    node = i == 0 ? XRNode.LeftHand : XRNode.RightHand,
                    mirror = i == 0 ? -1f : 1f
                };
                Transform finger = Find(RiderDefinition.Side(def.fingerBone, s));
                Transform thumb = Find(RiderDefinition.Side(def.thumbBone, s));
                if (arm.hand != null && finger != null && thumb != null)
                {
                    // Remember how "fingers forward, thumb up" looks in the hand bone's own axes
                    Vector3 fwd = finger.position - arm.hand.position;
                    Vector3 up = Vector3.ProjectOnPlane(thumb.position - arm.hand.position, fwd);
                    arm.handAxes = Quaternion.Inverse(arm.hand.rotation) * Quaternion.LookRotation(fwd, up);
                }
                else arm.handAxes = Quaternion.identity;
                arms[i] = arm.upper != null && arm.lower != null && arm.hand != null ? arm : null;
            }

            // Every frame starts from the rest (= riding) pose of these bones
            posed.Clear();
            restRotations.Clear();
            foreach (Transform t in spine) Remember(t);
            Remember(neck);
            foreach (Arm a in arms)
                if (a != null) { Remember(a.upper); Remember(a.lower); Remember(a.hand); }

            if (IsPlayer) PlaceCameraAndNeck();

            // The player's own head would sit right in front of the camera
            if (IsPlayer && !string.IsNullOrEmpty(def.headMeshTag))
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                    if (r.name.Contains(def.headMeshTag)) r.enabled = false;
        }

        /// <summary>Shows the head again that <see cref="Setup"/> hid for the player (when a camera looks at the rider from outside).</summary>
        /// <returns>The head renderers that were switched on (empty when nothing was hidden).</returns>
        public System.Collections.Generic.List<Renderer> ShowHead()
        {
            var shown = new System.Collections.Generic.List<Renderer>();
            if (def == null || string.IsNullOrEmpty(def.headMeshTag)) return shown;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.Contains(def.headMeshTag) || r.enabled) continue;
                r.enabled = true;
                shown.Add(r);
            }
            return shown;
        }

        void LateUpdate() // after HoverbikeController.Update has leaned the bike
        {
            if (def == null) return;
            for (int i = 0; i < posed.Count; i++) posed[i].localRotation = restRotations[i];

            float steer = controls != null ? controls.Steer : 0f;
            lean = Mathf.Lerp(lean, steer, 1f - Mathf.Exp(-def.leanSpeed * Time.deltaTime));
            ApplyPose();
        }

        /// <summary>
        /// Poses the rider once, outside of play mode (LateUpdate does not run there), e.g. for icon renders.
        /// <paramref name="leanAmount"/> is like steering: -1 full left, +1 full right.
        /// </summary>
        public void PoseStill(float leanAmount)
        {
            if (def == null) return;
            for (int i = 0; i < posed.Count; i++) posed[i].localRotation = restRotations[i];
            lean = leanAmount;
            ApplyPose();
        }

        void ApplyPose()
        {
            // Player: the neck follows the real head's movement away from its neutral (recentered) pose.
            // The rig does not lean with the bike, so the body also stays upright under the head when the bike tilts.
            if (IsPlayer && rig != null) BendSpineTowards(rig.TransformPoint(neckInRig + head.transform.localPosition));
            else LeanUpperBody(lean);

            foreach (Arm arm in arms)
            {
                if (arm == null) continue;
                if (IsPlayer && def.handsFollowControllers && TryGetController(arm, out Vector3 wrist, out Quaternion handRot))
                {
                    TwoBoneIK.Solve(arm.upper, arm.lower, arm.hand, wrist, arm.lower.position);
                    arm.hand.rotation = handRot * Quaternion.Inverse(arm.handAxes);
                }
                else if (useGrips && bikeSpace != null)
                {
                    TwoBoneIK.Solve(arm.upper, arm.lower, arm.hand, bikeSpace.TransformPoint(grips[arm.mirror < 0f ? 0 : 1]), arm.lower.position);
                }
            }
        }

        /// <summary>
        /// Player: puts the CameraRig (neutral head position) into the rider's eyes once, at race start, before anything
        /// moves - this is a placement like recentering, not a camera motion. Then remembers where the neck sits in rig space.
        /// </summary>
        void PlaceCameraAndNeck()
        {
            rig = head.transform.parent;
            if (rig == null || neck == null) return;
            Transform headBone = Find(def.headBone);
            if (def.moveCameraToEyes && headBone != null && bikeSpace != null)
            {
                // Only local maths (rider -> Visual -> bike), so it does not matter where the bike is in the world right now
                Vector3 eyesInRider = transform.InverseTransformPoint(headBone.position) + def.eyesFromHeadBone;
                Vector3 eyesInVisual = transform.localPosition + transform.localRotation * eyesInRider;
                Vector3 eyesInBike = bikeSpace.parent == rig.parent
                    ? bikeSpace.localPosition + bikeSpace.localRotation * Vector3.Scale(bikeSpace.localScale, eyesInVisual)
                    : rig.parent.InverseTransformPoint(bikeSpace.TransformPoint(eyesInVisual));
                Vector3 shift = eyesInBike - rig.localPosition;
                rig.localPosition = eyesInBike;
                // The cockpit HUD keeps the same place in front of the eyes as before
                if (def.moveHudWithCamera)
                    foreach (BikeHUD hud in rig.parent.GetComponentsInChildren<BikeHUD>(true))
                        hud.transform.localPosition += shift;
            }
            neckInRig = rig.InverseTransformPoint(neck.position);
        }

        /// <summary>Opponents: tilt the spine sideways into the turn (the bike's Visual already leans as a whole).</summary>
        void LeanUpperBody(float amount)
        {
            if (spine.Length == 0) return;
            Vector3 forward = bikeSpace != null ? bikeSpace.forward : transform.forward;
            // Same sign as HoverbikeController's visual lean: steering right tilts to the right
            Quaternion step = Quaternion.AngleAxis(-amount * def.bodyLeanAngle / spine.Length, forward);
            foreach (Transform bone in spine) bone.rotation = step * bone.rotation;
        }

        /// <summary>
        /// Player: bend the spine bone by bone so the neck moves towards <paramref name="target"/>.
        /// Each bone takes its share (the lowest a little, the last one the rest), limited by maxSpineBend.
        /// </summary>
        void BendSpineTowards(Vector3 target)
        {
            if (neck == null) return;
            for (int i = 0; i < spine.Length; i++)
            {
                Vector3 current = neck.position - spine[i].position;
                Vector3 wanted = target - spine[i].position;
                if (current.sqrMagnitude < 1e-8f || wanted.sqrMagnitude < 1e-8f) continue;
                Quaternion full = Quaternion.FromToRotation(current, wanted);
                Quaternion share = Quaternion.Slerp(Quaternion.identity, full, 1f / (spine.Length - i));
                share.ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > 180f) angle -= 360f;
                angle = Mathf.Clamp(angle, -def.maxSpineBend, def.maxSpineBend);
                spine[i].rotation = Quaternion.AngleAxis(angle, axis) * spine[i].rotation;
            }
        }

        /// <summary>Wrist position and hand rotation from a tracked controller (world space).</summary>
        bool TryGetController(Arm arm, out Vector3 wrist, out Quaternion handRot)
        {
            wrist = default;
            handRot = Quaternion.identity;
            InputDevice device = InputDevices.GetDeviceAtXRNode(arm.node);
            if (!device.isValid || !head.IsTracking) return false;
            if (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) return false;
            if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot)) return false;

            // Tracking space -> rig space (same recentering as the head) -> world
            Pose local = head.TrackingToRig(pos, rot);
            Transform rig = head.transform.parent;
            Vector3 ctrlPos = rig != null ? rig.TransformPoint(local.position) : local.position;
            Quaternion ctrlRot = rig != null ? rig.rotation * local.rotation : local.rotation;

            Vector3 offset = def.wristFromController;
            offset.x *= arm.mirror;
            wrist = ctrlPos + ctrlRot * offset;
            Vector3 euler = def.handRotation;
            Quaternion extra = Quaternion.Euler(euler.x, euler.y * arm.mirror, euler.z * arm.mirror);
            handRot = ctrlRot * extra;
            return true;
        }

        void Remember(Transform t)
        {
            if (t == null) return;
            posed.Add(t);
            restRotations.Add(t.localRotation);
        }

        Transform Find(string boneName)
        {
            if (string.IsNullOrEmpty(boneName)) return null;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == boneName) return t;
            Debug.LogWarning($"[HoverRacer] Rider bone '{boneName}' not found in '{name}'. Check the bone names in the Rider Definition.", this);
            return null;
        }
    }
}
