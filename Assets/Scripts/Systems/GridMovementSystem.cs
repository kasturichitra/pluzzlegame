using UnityEngine;
using System;
using System.Collections.Generic;

public enum MoveType
{
    Ready,
    Deck,
    Hop
}

[System.Serializable]
public class GridMovementSystem : M3ObjectStateSystem<IGridMovable>
{
    const int readyDiff = 1;

    // [SerializeField]
    int pathCount;

    readonly List<IGridMovable> pathingList = new List<IGridMovable>(64);
    readonly HashSet<IGridMovable> pathingSet = new HashSet<IGridMovable>(); // O(1) membership

    [SerializeField] GridData gridData;

    public override void Init()
    {
        base.Init();
        pathingList.Clear();
        pathingSet.Clear();
        objectStateFlags = M3State.MoveToReady | M3State.MoveToDeck | M3State.MoveWithinDeck | M3State.MoveOut;
    }

    public override void Reset()
    {
        base.Reset();
        pathingList.Clear();
        pathingSet.Clear();
    }

    void QueueTick()
    {
        if (queue.Count == 0) return;

        var workQueue = new Queue<KeyValuePair<M3State, IGridMovable>>(queue);
        queue.Clear();

        while (workQueue.Count > 0)
        {
            var kvp = workQueue.Dequeue();
            var moveObj = kvp.Value;

            switch (kvp.Key)
            {
                case M3State.MoveToReady:
                    Move(moveObj, MoveType.Ready, () => SetForProcessing(M3State.Ready, moveObj));
                    break;

                case M3State.MoveToDeck:
                    Move(moveObj, MoveType.Deck, () => SetForProcessing(M3State.InDeck, moveObj));
                    break;

                case M3State.MoveWithinDeck:
                    Move(moveObj, MoveType.Deck, () => SetForProcessing(M3State.InDeck, moveObj));
                    break;

                case M3State.MoveOut:
                    ExitBoard(moveObj, MoveType.Deck);
                    break;
            }
        }
    }

    public override void UpdateSystem()
    {
        QueueTick();
        ProcessMovement();
    }

    void TrackMovable(IGridMovable movable)
    {
        if (pathingSet.Add(movable))
            pathingList.Add(movable);
    }

    void Move(IGridMovable movable, MoveType moveType, Delegate onArrive = null)
    {
        TrackMovable(movable);

        if (movable.IsMoving)
        {
            movable.QueueAfterSegment(() => MoveFunction(movable, moveType, onArrive));
            return;
        }

        MoveFunction(movable, moveType, onArrive);
    }

    void ExitBoard(IGridMovable movable, MoveType moveType)
    {
        TrackMovable(movable);

        if (movable.IsMoving)
        {
            movable.QueueAfterSegment(() => ExitFunction(movable, moveType));
            return;
        }

        ExitFunction(movable, moveType);
    }

    void MoveFunction(IGridMovable movable, MoveType moveType, Delegate onArrive)
    {
        Node startNode = PathFindingUtil.FindClosestNode(gridData.Grid, movable.Forward);
        Vector2Int target = movable.GridTarget;

        Node endNode = gridData.Grid[target.x, target.y];

        if (ReferenceEquals(startNode, endNode))
        {
            onArrive?.Invoke();
            return;
        }
        Vector3[] path = PathFindingUtil.FindVectorPath(gridData.Grid, startNode, endNode, PathFindingUtil.Bias.XBias);

        if (path == null || path.Length == 0)
        {
            ReEnqueueMovement(movable, moveType);
            return;
        }

        bool endRotate = true;
        // For GridReady, trim final segment(s) by readyDiff if available, without copying when no change
        if (moveType == MoveType.Ready)
        {
            endRotate = false;
            int newLen = path.Length - readyDiff;
            if (newLen <= 0) // No steps to move; consider arrived
            {
                onArrive?.Invoke();
                return;
            }
            if (newLen < path.Length) // Copy only when needed
            {
                var newPath = new Vector3[newLen];
                Array.Copy(path, 0, newPath, 0, newLen);
                path = newPath;
            }
        }

        if (movable is IMoveSwitch<MoveType> moveSwitch)
            moveSwitch.SetMovement(moveType);

        movable.SetPath(path, endRotate);
        if (onArrive != null)
            movable.QueueAfterMovement(onArrive);
    }

    void ExitFunction(IGridMovable movable, MoveType moveType)
    {
        Node startNode = PathFindingUtil.FindClosestNode(gridData.Grid, movable.Forward);
        Node endNode = gridData.ExitNode;

        if (ReferenceEquals(startNode, endNode))
        {
            SetForProcessing(M3State.End, movable);
            return;
        }

        // Prefer Y-biased exit to avoid congested horizontal paths
        Vector3[] path = PathFindingUtil.FindVectorPath(gridData.Grid, startNode, endNode, PathFindingUtil.Bias.YBias);
        if (path == null || path.Length == 0)
        {
            // Re-Queue for attempting again next frame
            Debug.Log("Re-queuing exit");
            SetForProcessing(M3State.MoveOut, movable);
            return;
        }

        if (movable is IMoveSwitch<MoveType> moveSwitch)
            moveSwitch.SetMovement(moveType);

        movable.SetPath(path);
        movable.QueueAfterMovement(() => SetForProcessing(M3State.End, movable));
    }

    void ReEnqueueMovement(IGridMovable movable, MoveType type)
    {
        switch (type)
        {
            case MoveType.Ready:
                SetForProcessing(M3State.MoveToReady, movable);
                break;
            case MoveType.Deck:
                SetForProcessing(M3State.MoveToDeck, movable);
                break;
            case MoveType.Hop:
                SetForProcessing(M3State.MoveWithinDeck, movable);
                break;
        }
    }

    void ProcessMovement()
    {
        pathCount = pathingList.Count;

        // Iterate backwards for O(1) removals
        for (int i = pathingList.Count - 1; i >= 0; i--)
        {
            var follower = pathingList[i];
            follower.UpdateMovement(gridData.MoveSpeed);

            // if (!follower.IsMoving)
            // {
            //     // Completed movement – remove from both Lists
            //     pathingSet.Remove(follower);
            //     pathingList.RemoveAt(i);
            // }
        }
    }
}
