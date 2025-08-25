using UnityEngine;

public interface IMovable
{
    bool IsMoving { get; }
    Vector3 Forward { get; }
    void SetPath(Vector3[] newPath, bool rotateAtEnd = true);
    void UpdateMovement(float moveSpeed);
    void QueueAfterSegment(Delegate del);
    void QueueAfterMovement(Delegate del);
}