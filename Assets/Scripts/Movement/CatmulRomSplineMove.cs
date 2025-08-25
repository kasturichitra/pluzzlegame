using UnityEngine;
using System.Collections.Generic;

public class CatmulRomSplineMove : Movement
{
    // Param along current segment [0..1]
    float t = 0f;

    // Smooth end alignment
    bool   aligningEnd = false;
    float  alignTimer  = 0f;
    Vector3 alignStartForward;

    // Whether to rotate to DefaultForward at the end for this run
    bool endRotate;

    // Smooth rotation toward tangent during movement
    // Higher = snappier; Lower = smoother/laggier. Good starting range 8–14 for moveSpeed ~ 12.
    public float RotationLerpSpeed = 20f;

    // Overload to pass "rotateAtEnd" for this path
    public override void SetPath(Vector3[] newPath, bool rotateAtEnd)
    {
        if (newPath == null || newPath.Length < 1)
            return;

        Reset();
        aligningEnd = false;
        alignTimer  = 0f;
        endRotate   = rotateAtEnd;

        // Build padded path: duplicate current position twice at start, and last point once at end
        Vector3 lift = Vector3.up * GridData.heightOffset;

        List<Vector3> padded = new List<Vector3>(newPath.Length + 3);
        Vector3 liftedCurrent = position + lift;
        padded.Add(liftedCurrent);
        padded.Add(liftedCurrent);

        for (int i = 0; i < newPath.Length; i++)
            padded.Add(newPath[i] + lift);

        // Duplicate last once more
        padded.Add(newPath[newPath.Length - 1] + lift);

        path = padded.ToArray();

        // First traversable segment is p1 -> p2
        currentIndex = 1;
        t = 0f;
        isMoving = true;

        // Initialize forward toward the first segment
        // if (path.Length >= 3)
        // {
        //     Vector3 dir = path[2] - path[1];
        //     if (dir.sqrMagnitude > 1e-8f) forward = dir.normalized;
        // }
    }

    public override void UpdateMovement(float moveSpeed)
    {
        // End alignment phase (position no longer changes)
        if (aligningEnd)
        {
            AlignEndForward();
            return;
        }

        if (!isMoving || path == null || currentIndex >= path.Length - 2)
            return;

        // Control points for current segment
        Vector3 p0 = path[currentIndex - 1];
        Vector3 p1 = path[currentIndex];
        Vector3 p2 = path[currentIndex + 1];
        Vector3 p3 = path[currentIndex + 2];

        // Advance t based on segment length between p1 and p2 (keeps pace stable)
        float segLen = Mathf.Max(1e-4f, Vector3.Distance(p1, p2));
        t += (moveSpeed / segLen) * Time.deltaTime;
        if (t > 1f) t = 1f;

        // Position on spline
        position = CatmullRom(p0, p1, p2, p3, t);

        // Smooth rotation toward the spline tangent
        Vector3 tangent = CatmullRomTangent(p0, p1, p2, p3, t);
        if (tangent.sqrMagnitude > 1e-8f)
        {
            Vector3 desired = tangent.normalized;

            // Build orientations from current/desired directions
            Quaternion qFrom = Quaternion.LookRotation(SafeNormalized(forward), Vector3.up);
            Quaternion qTo   = Quaternion.LookRotation(desired, Vector3.up);

            // Exponential smoothing factor (frame-rate independent)
            float s = 1f - Mathf.Exp(-Mathf.Max(0f, RotationLerpSpeed) * Time.deltaTime);

            Quaternion qSmoothed = Quaternion.Slerp(qFrom, qTo, s);
            forward = (qSmoothed * Vector3.forward).normalized;
        }

        // End of segment
        if (t >= 1f)
        {
            currentIndex++;
            t = 0f;

            HandleEvent(ref OnSegmentComplete);

            // No more full segments remaining
            if (currentIndex >= path.Length - 2)
            {
                HandleEvent(ref OnComplete);
                isMoving = false;

                float dur = Mathf.Max(0f, AlignDuration);
                if (dur > 0f && endRotate)
                {
                    aligningEnd = true;
                    alignTimer = 0f;
                    alignStartForward = SafeNormalized(forward);

                    if (DefaultForward.sqrMagnitude < 1e-12f)
                        DefaultForward = Vector3.forward;
                }
                else
                {
                    forward = SafeNormalized(endRotate ? DefaultForward : forward);
                }
            }
        }
    }

    void AlignEndForward()
    {
        float dur = Mathf.Max(1e-6f, AlignDuration);
        alignTimer += Time.deltaTime;
        float u = Mathf.Clamp01(alignTimer / dur);
        // Smoothstep easing for nicer finish
        float s = u * u * (3f - 2f * u);

        Quaternion q0 = Quaternion.LookRotation(alignStartForward, Vector3.up);
        Quaternion q1 = Quaternion.LookRotation(SafeNormalized(DefaultForward), Vector3.up);
        Quaternion q  = Quaternion.Slerp(q0, q1, s);

        forward = (q * Vector3.forward).normalized;

        if (u >= 1f)
        {
            aligningEnd = false;
            forward = SafeNormalized(DefaultForward);
            //HandleEvent(ref OnComplete);
            //isMoving = false;
        }
    }

    // Catmull–Rom spline (uniform) position
    Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            2f * p1 +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    // First derivative for tangent (forward)
    Vector3 CatmullRomTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        return 0.5f * (
            (-p0 + p2) +
            2f * (2f * p0 - 5f * p1 + 4f * p2 - p3) * t +
            3f * (-p0 + 3f * p1 - 3f * p2 + p3) * t2
        );
    }
}
