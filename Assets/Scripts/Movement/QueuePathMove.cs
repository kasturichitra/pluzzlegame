using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class QueuePathMove : Movement, IQueueMovable
{
    [Serializable]
    public class Unit
    {
        public Transform transform;
        public float followDistance = 0.5f;
    }

    // [SerializeField]
    List<Unit> units = new List<Unit>(); // index 0 is head
    [SerializeField] bool rotateUnits = true;
    [SerializeField] float rotationLerp = 0.4f;
    [SerializeField] float defaultFollowDistance = 0.5f;

    // internal state
    private int headPathIndex = 0;       // progress along path for head
    private bool headFinished = false;   // when head reaches end, queue halts

    // Path distance parametrization
    private float[] pathCumulative;      // length prefix-sum
    private float totalLength;

    // Per-unit arc-length parameters
    private float[] unitS;               // current s for each unit (0..totalLength)

    int IQueueMovable.Count => units.Count;

    public override void SetPath(Vector3[] newPath, bool rotateAtEnd)
    {
        if (newPath == null || newPath.Length < 2) return;

        Reset();

        path = newPath;
        currentIndex = 0;
        headPathIndex = 0;
        headFinished = false;

        BuildPathCumulative();

        EnsureUnitArrays();

        // Initialize unit arc-lengths to nearest-on-path s, spaced by follow distances behind head
        float headStartS = GetNearestS(units.Count > 0 && units[0] != null && units[0].transform != null
            ? units[0].transform.position
            : (path[0]));
        if (float.IsNaN(headStartS)) headStartS = 0f;

        for (int i = 0; i < units.Count; i++)
        {
            float back = 0f;
            for (int j = 1; j <= i; j++) back += units[j].followDistance;
            unitS[i] = Mathf.Max(0f, headStartS - back);
            // snap initial positions to path
            if (units[i]?.transform != null)
            {
                Vector3 p = GetPointAtS(unitS[i], units[i].transform.position.y);
                units[i].transform.position = p;
                if (rotateUnits && i == 0)
                {
                    Vector3 dir = GetTangentAtS(unitS[i]);
                    if (dir.sqrMagnitude > 1e-6f) units[i].transform.forward = dir;
                }
            }
        }

        position = units.Count > 0 && units[0] != null && units[0].transform != null
            ? units[0].transform.position
            : path[0];

        isMoving = units.Count > 0;
    }

    public override void UpdateMovement(float moveSpeed)
    {
        if (!isMoving || units == null || units.Count == 0 || path == null || path.Length < 2) return;

        // advance head along path by speed
        if (!headFinished)
        {
            float headS = unitS[0];
            float dt = Time.deltaTime;
            float step = moveSpeed * dt;

            float newS = Mathf.Min(totalLength, headS + step);

            Vector3 oldPos = GetPointAtS(headS, units[0].transform.position.y);
            Vector3 newPos = GetPointAtS(newS, units[0].transform.position.y);

            // Move head
            units[0].transform.position = newPos;
            position = newPos;

            if (rotateUnits)
            {
                Vector3 dir = (newPos - oldPos);
                if (dir.sqrMagnitude > 1e-10f)
                    units[0].transform.forward = Vector3.Lerp(units[0].transform.forward, dir.normalized, rotationLerp);
                else
                {
                    Vector3 tan = GetTangentAtS(newS);
                    if (tan.sqrMagnitude > 1e-6f)
                        units[0].transform.forward = Vector3.Lerp(units[0].transform.forward, tan, rotationLerp);
                }
            }

            // segment completion bookkeeping (pointThreshold mapped to s-threshold)
            float prevSegmentEndS = SegmentEndSFromS(headS);
            float newSegmentEndS = SegmentEndSFromS(newS);
            if (!Mathf.Approximately(prevSegmentEndS, newSegmentEndS))
            {
                currentIndex++;
                HandleEvent(ref OnSegmentComplete);
            }

            unitS[0] = newS;

            if (Mathf.Approximately(newS, totalLength) || (totalLength - newS) <= 0.0001f)
            {
                headFinished = true;
                isMoving = false;
                HandleEvent(ref OnComplete);
            }
        }

        // followers: exact path following by arc-length spacing
        for (int i = 1; i < units.Count; i++)
        {
            var u = units[i];
            if (u == null || u.transform == null) continue;

            float targetS = Mathf.Max(0f, unitS[i - 1] - u.followDistance);
            // Smoothly move follower s toward target s (speed-limited)
            float currentS = unitS[i];
            float dir = Mathf.Sign(targetS - currentS);
            float maxStep = moveSpeed * Time.deltaTime;
            float delta = Mathf.Min(Mathf.Abs(targetS - currentS), maxStep);
            float newS = currentS + dir * delta;

            Vector3 oldP = GetPointAtS(currentS, u.transform.position.y);
            Vector3 newP = GetPointAtS(newS, u.transform.position.y);
            u.transform.position = newP;

            if (rotateUnits)
            {
                Vector3 forward = (newP - oldP);
                if (forward.sqrMagnitude > 1e-10f)
                    u.transform.forward = Vector3.Lerp(u.transform.forward, forward.normalized, rotationLerp);
                else
                {
                    Vector3 tan = GetTangentAtS(newS);
                    if (tan.sqrMagnitude > 1e-6f)
                        u.transform.forward = Vector3.Lerp(u.transform.forward, tan, rotationLerp);
                }
            }

            unitS[i] = newS;
        }
    }

    void IQueueMovable.SetUnits(List<GameObject> objects)
    {
        units = new List<Unit>();
        foreach (var o in objects)
        {
            if (o == null) continue;
            units.Add(new Unit { transform = o.transform, followDistance = defaultFollowDistance });
        }
        EnsureUnitArrays();
        // Recompute s positions if path already set
        if (path != null && path.Length >= 2)
        {
            float headStartS = GetNearestS(units[0].transform.position);
            for (int i = 0; i < units.Count; i++)
            {
                float back = 0f;
                for (int j = 1; j <= i; j++) back += units[j].followDistance;
                unitS[i] = Mathf.Max(0f, headStartS - back);
            }
        }
    }

    GameObject IQueueMovable.RemoveHead()
    {
        if (units == null || units.Count == 0) return null;

        Transform head = units[0].transform;
        units.RemoveAt(0);
        EnsureUnitArrays();

        if (units.Count == 0)
        {
            isMoving = false;
            headFinished = true;
            return head != null ? head.gameObject : null;
        }

        // Re-anchor s array: keep spacing relative to new head's nearest s
        float newHeadS = GetNearestS(units[0].transform.position);
        unitS[0] = newHeadS;
        for (int i = 1; i < units.Count; i++)
        {
            unitS[i] = Mathf.Max(0f, unitS[i - 1] - units[i].followDistance);
            if (units[i]?.transform != null)
                units[i].transform.position = GetPointAtS(unitS[i], units[i].transform.position.y);
        }

        position = units[0].transform.position;
        headPathIndex = SToSegmentIndex(unitS[0]);
        currentIndex = headPathIndex;
        headFinished = Mathf.Approximately(unitS[0], totalLength);
        isMoving = !headFinished;

        return head != null ? head.gameObject : null;
    }

    GameObject IQueueMovable.RemoveAt(int index)
    {
        if (units == null || index < 0 || index >= units.Count) return null;

        bool removingHead = index == 0;
        Transform removed = units[index].transform;
        units.RemoveAt(index);
        EnsureUnitArrays();

        if (units.Count == 0)
        {
            isMoving = false;
            headFinished = true;
            return removed != null ? removed.gameObject : null;
        }

        if (removingHead)
        {
            float newHeadS = GetNearestS(units[0].transform.position);
            unitS[0] = newHeadS;
            for (int i = 1; i < units.Count; i++)
            {
                unitS[i] = Mathf.Max(0f, unitS[i - 1] - units[i].followDistance);
                if (units[i]?.transform != null)
                    units[i].transform.position = GetPointAtS(unitS[i], units[i].transform.position.y);
            }

            position = units[0].transform.position;
            headPathIndex = SToSegmentIndex(unitS[0]);
            currentIndex = headPathIndex;
            headFinished = Mathf.Approximately(unitS[0], totalLength);
            isMoving = !headFinished;
        }

        return removed != null ? removed.gameObject : null;
    }

    void IQueueMovable.AddToTail(GameObject obj)
    {
        if (obj == null) return;
        if (units == null) units = new List<Unit>();
        units.Add(new Unit { transform = obj.transform, followDistance = defaultFollowDistance });
        EnsureUnitArrays();

        // Place at tail respecting spacing
        int i = units.Count - 1;
        float s = (i == 0) ? GetNearestS(obj.transform.position) : Mathf.Max(0f, unitS[i - 1] - units[i].followDistance);
        unitS[i] = s;
        obj.transform.position = GetPointAtS(s, obj.transform.position.y);
    }

    private void EnsureUnitArrays()
    {
        if (units == null) { unitS = Array.Empty<float>(); return; }
        if (unitS == null || unitS.Length != units.Count)
        {
            var newS = new float[units.Count];
            int copy = unitS == null ? 0 : Mathf.Min(unitS.Length, newS.Length);
            for (int i = 0; i < copy; i++) newS[i] = unitS[i];
            // initialize new entries to 0
            for (int i = copy; i < newS.Length; i++) newS[i] = 0f;
            unitS = newS;
        }
    }

    // Build cumulative distances along path (projected onto XZ for ground motion)
    private void BuildPathCumulative()
    {
        int n = path.Length;
        pathCumulative = new float[n];
        pathCumulative[0] = 0f;
        float acc = 0f;
        for (int i = 1; i < n; i++)
        {
            Vector3 a = path[i - 1];
            Vector3 b = path[i];
            Vector3 ab = new Vector3(b.x - a.x, 0f, b.z - a.z);
            acc += ab.magnitude;
            pathCumulative[i] = acc;
        }
        totalLength = acc;
    }

    // Convert s (arc length) to segment index
    private int SToSegmentIndex(float s)
    {
        s = Mathf.Clamp(s, 0f, totalLength);
        int lo = 0, hi = pathCumulative.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (pathCumulative[mid] < s) lo = mid + 1;
            else hi = mid;
        }
        return Mathf.Clamp(lo - (lo > 0 && pathCumulative[lo] > s ? 1 : 0), 0, pathCumulative.Length - 2);
    }

    // Get point on path at arc length s (keeping provided y)
    private Vector3 GetPointAtS(float s, float y)
    {
        s = Mathf.Clamp(s, 0f, totalLength);
        if (s <= 0f) return new Vector3(path[0].x, y, path[0].z);
        if (s >= totalLength) return new Vector3(path[^1].x, y, path[^1].z);

        int i = SToSegmentIndex(s);
        float s0 = pathCumulative[i];
        float s1 = pathCumulative[i + 1];
        float segLen = Mathf.Max(s1 - s0, 1e-6f);
        float t = (s - s0) / segLen;

        Vector3 a = path[i];
        Vector3 b = path[i + 1];
        Vector3 p = Vector3.Lerp(new Vector3(a.x, y, a.z), new Vector3(b.x, y, b.z), t);
        return p;
    }

    // Get tangent (direction) at arc length s on XZ
    private Vector3 GetTangentAtS(float s)
    {
        s = Mathf.Clamp(s, 0f, totalLength);
        if (s >= totalLength) s = Mathf.Max(0f, totalLength - 1e-4f);

        int i = SToSegmentIndex(s);
        Vector3 a = path[i];
        Vector3 b = path[i + 1];
        Vector3 dir = new Vector3(b.x - a.x, 0f, b.z - a.z).normalized;
        return dir;
    }

    // Find nearest point on polyline to world position and return its arc length s
    private float GetNearestS(Vector3 pos)
    {
        if (path == null || path.Length < 2) return 0f;
        float bestS = 0f;
        float bestD2 = float.PositiveInfinity;

        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 a = path[i];
            Vector3 b = path[i + 1];

            Vector3 ap = new Vector3(pos.x - a.x, 0f, pos.z - a.z);
            Vector3 ab = new Vector3(b.x - a.x, 0f, b.z - a.z);
            float ab2 = Mathf.Max(Vector3.SqrMagnitude(ab), 1e-8f);
            float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / ab2);
            Vector3 proj = new Vector3(a.x, 0f, a.z) + t * ab;
            Vector3 posXZ = new Vector3(pos.x, 0f, pos.z);
            float d2 = (proj - posXZ).sqrMagnitude;

            if (d2 < bestD2)
            {
                bestD2 = d2;
                float s = pathCumulative[i] + t * Mathf.Sqrt(ab2);
                bestS = s;
            }
        }
        return bestS;
    }// Add these helpers inside QueuePathMove class (private section)

    private float SegmentEndSFromS(float s)
    {
        // Returns the arc-length (s) at the end of the segment containing s
        // If s is exactly on a segment end, returns that end.
        if (path == null || path.Length < 2) return 0f;
        s = Mathf.Clamp(s, 0f, totalLength);
        // Find segment index that contains s
        int seg = SToSegmentIndex(s);
        // End-of-segment s is cumulative at seg+1
        float endS = pathCumulative[Mathf.Clamp(seg + 1, 0, pathCumulative.Length - 1)];
        return endS;
    }

    private bool CrossedSegmentBoundary(float prevS, float newS)
    {
        // True if moving from prevS to newS crosses any segment end boundary
        if (path == null || path.Length < 2) return false;
        prevS = Mathf.Clamp(prevS, 0f, totalLength);
        newS = Mathf.Clamp(newS, 0f, totalLength);
        if (Mathf.Approximately(prevS, newS)) return false;

        int prevSeg = SToSegmentIndex(prevS);
        int newSeg = SToSegmentIndex(newS);
        return newSeg != prevSeg;
    }
}
