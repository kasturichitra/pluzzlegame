using System.Collections.Generic;
using UnityEngine;

public abstract class Movement : IMovable
{
    protected Vector3[] path;
    protected int currentIndex = 0;
    protected bool isMoving = false;
    protected Vector3 position;
    protected Vector3 forward;

    // New: end-alignment configuration
    // If zero or <= 0, it will hard-snap (legacy behavior).
    public Vector3 DefaultForward { get; set; } = Vector3.forward;
    public float AlignDuration { get; set; } = 0.1f; 

    public Delegate OnSegmentComplete;
    public Delegate OnComplete;
    private bool clearOnExecute = true;

    public void QueueAfterSegment(Delegate del) => OnSegmentComplete += del;
    public void QueueAfterMovement(Delegate del) => OnComplete += del;

    public void SetTransform(Transform trans)
    {
        position = trans.position;
        forward  = trans.forward;
    }

    public bool IsMoving => isMoving;
    public Vector3 Position => position;
    public Vector3 Forward  => forward;

    public abstract void SetPath(Vector3[] newPath, bool rotateAtEnd);
    public abstract void UpdateMovement(float moveSpeed);

    protected virtual void HandleEvent(ref Delegate del)
    {
        if (clearOnExecute)
        {
            var temp = del;
            del = null;
            temp?.Invoke();
        }
        else
        {
            del?.Invoke();
        }
    }

    protected void Reset()
    {
        OnSegmentComplete = null;
        OnComplete = null;
    }

    protected static Vector3 ProjectToXZ(Vector3 v, float y) => new Vector3(v.x, y, v.z);

    public bool ClearOnExecute
    {
        get => clearOnExecute;
        set => clearOnExecute = value;
    }

    protected static Vector3 SafeNormalized(Vector3 v)
    {
        float m2 = v.sqrMagnitude;
        return m2 > 1e-12f ? v / Mathf.Sqrt(m2) : Vector3.forward;
    }
}
