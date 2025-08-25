using UnityEngine;
using System.Collections.Generic;

public class CheckSystem : M3ObjectStateSystem<IInteractable>
{
    List<IInteractable> interactables;
    bool processMovables;

    [SerializeField] GridData gridData;

    public override void Init()
    {
        base.Init();

        interactables = new List<IInteractable>();
        processMovables = false;
        
        objectStateFlags = M3State.CheckMovable | M3State.MoveToReady | M3State.End;
    }

    public override void Reset()
    {
        base.Reset();
        interactables.Clear();
        processMovables = false;
    }

    void QueueTick()
    {
        if (!(queue.Count > 0))
            return;

        var workQueue = new Queue<KeyValuePair<M3State, IInteractable>>(queue);
        queue.Clear();

        while (workQueue.Count > 0)
        {
            var kvp = workQueue.Dequeue();
            IInteractable interactObj = kvp.Value;
            IMovable moveObj = (IMovable)interactObj;

            switch (kvp.Key)
            {
                case M3State.CheckMovable:
                    {
                        if (!interactables.Contains(interactObj))
                            interactables.Add(interactObj);
                        processMovables = true;
                        break;
                    }
                case M3State.MoveToReady:
                    {
                        MarkNodeUnoccupied(moveObj);
                        processMovables = true;
                        break;
                    }
                case M3State.End:
                    {
                        interactables.Remove(interactObj);
                        break;
                    }
            }
        }
    }

    public override void UpdateSystem()
    {
        QueueTick();

        if (processMovables) { processMovables = false; AdjustAllMovables(); }
    }

    bool CheckMovable(IMovable movable)
    {
        Node startNode = PathFindingUtil.FindClosestNode(gridData.Grid, movable.Forward);
        Node endNode = gridData.GetMoveCheckNode();

        return PathFindingUtil.CheckMovable(gridData.Grid, startNode, endNode);
    }

    void MarkNodeUnoccupied(IMovable movable)
    {
        Node startNode = PathFindingUtil.FindClosestNode(gridData.Grid, movable.Forward);
        if (startNode != null)
            startNode.occupied = false;
    }

    void AdjustAllMovables()
    {
        foreach (var interactObj in interactables)
        {
            if (interactObj is not IMovable moveObj)
                continue;

            interactObj.Interactable = CheckMovable(moveObj);
        }
    }
}