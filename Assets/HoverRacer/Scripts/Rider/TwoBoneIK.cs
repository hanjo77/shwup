using UnityEngine;

namespace HoverRacer
{
    /// <summary>
    /// Two-bone inverse kinematics (IK) for arms or legs: given where the hand should be, find how the
    /// shoulder and elbow must turn. With two bones of fixed length there is an exact answer from the
    /// law of cosines (triangle shoulder - elbow - hand); the "pole" picks on which side the elbow bends.
    /// Works on any rig, because it only looks at world positions of the three joints.
    /// </summary>
    public static class TwoBoneIK
    {
        /// <summary>
        /// Turns <paramref name="root"/> (shoulder) and <paramref name="mid"/> (elbow) so that <paramref name="end"/> (wrist)
        /// reaches <paramref name="target"/>, or points at it as far as the arm reaches. The elbow ends up on the side of
        /// <paramref name="pole"/> (a point, e.g. the elbow's current position to keep the bend direction).
        /// </summary>
        public static void Solve(Transform root, Transform mid, Transform end, Vector3 target, Vector3 pole)
        {
            Vector3 a = root.position, b = mid.position, c = end.position;
            float ab = (b - a).magnitude, bc = (c - b).magnitude;
            Vector3 toTarget = target - a;
            if (ab < 1e-5f || bc < 1e-5f || toTarget.sqrMagnitude < 1e-10f) return;

            Vector3 newB = ElbowPosition(a, ab, bc, target, pole, b);
            root.rotation = Quaternion.FromToRotation(b - a, newB - a) * root.rotation;

            // After turning the upper bone, turn the lower bone so the wrist lands on the (clamped) target
            b = mid.position;
            c = end.position;
            float reach = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(ab - bc) + 1e-4f, ab + bc - 1e-4f);
            Vector3 newC = a + toTarget.normalized * reach;
            mid.rotation = Quaternion.FromToRotation(c - b, newC - b) * mid.rotation;
        }

        /// <summary>
        /// Where the elbow has to be (pure maths, used by <see cref="Solve"/> and the tests).
        /// <paramref name="fallbackBend"/> is used when the pole lies exactly on the shoulder-target line.
        /// </summary>
        public static Vector3 ElbowPosition(Vector3 shoulder, float upperLength, float lowerLength, Vector3 target, Vector3 pole, Vector3 fallbackBend)
        {
            Vector3 toTarget = target - shoulder;
            Vector3 dir = toTarget.normalized;
            float reach = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 1e-4f, upperLength + lowerLength - 1e-4f);
            // Law of cosines: angle at the shoulder between "towards the target" and the upper bone
            float cos = Mathf.Clamp((upperLength * upperLength + reach * reach - lowerLength * lowerLength) / (2f * upperLength * reach), -1f, 1f);
            float sin = Mathf.Sqrt(1f - cos * cos);
            Vector3 bend = Vector3.ProjectOnPlane(pole - shoulder, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(fallbackBend - shoulder, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(Vector3.down, dir);
            return shoulder + (dir * cos + bend.normalized * sin) * upperLength;
        }
    }
}
