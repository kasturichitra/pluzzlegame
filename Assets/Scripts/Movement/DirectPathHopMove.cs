using UnityEngine;
using System.Collections.Generic;

public class DirectPathHopMove : Movement
{
    float defaultHopHeight = 1.5f;

    public override void SetPath(Vector3[] newPath, bool rotateAtEnd)
    {
        if (newPath == null || newPath.Length == 0)
            return;

        Reset();

        float groundY = GridData.heightOffset; // or gridData.GetHeightAt(position)

        // Copy and ensure last is grounded
        List<Vector3> raw = new List<Vector3>(newPath);
        Vector3 groundedEnd = ProjectToXZ(raw[^1], groundY);

        var padded = new List<Vector3>(raw.Count + 2);
        padded.Add(position);

        for (int i = 0; i < raw.Count; i++)
        {
            Vector3 groundAtNode = ProjectToXZ(raw[i], groundY);
            Vector3 hopApex = groundAtNode + Vector3.up * defaultHopHeight;
            //padded.Add(hopApex);
            padded.Add(groundAtNode);
        }

        // Ensure final exact end is grounded
        padded.Add(groundedEnd);

        path = padded.ToArray();
        currentIndex = 0;
        isMoving = true;
    }

    public override void UpdateMovement(float moveSpeed)
    {
        if (!isMoving || path == null || currentIndex >= path.Length)
            return;

        Vector3 pathPos = path[currentIndex];
        //Vector3 targetPos = ProjectToXZ(pathPos, pathPos.y + GridData.heightOffset);

        position = Vector3.MoveTowards(position, pathPos, moveSpeed * Time.deltaTime);

        if (Vector3.Distance(position, pathPos) < 0.01f)
        {
            currentIndex++;
            HandleEvent(ref OnSegmentComplete);

            if (currentIndex >= path.Length)
            {
                isMoving = false;
                HandleEvent(ref OnComplete);
                return;
            }
        }
    }
}
