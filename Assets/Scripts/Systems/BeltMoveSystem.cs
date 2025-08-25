using UnityEngine;
using FrameWork;
using System.Collections.Generic;

public enum FillMoveState
{
    Move,
    Dequeue,
    Stop,
    Finished
}

public class BeltMoveSystem : StateSystem<FillMoveState>
{
    // [SerializeField]
    FillMoveState state;
    [SerializeField] FillData fillData;
    [SerializeReference, SerializeReferenceDropdown] IQueueMovable queueMove;

    public override void Init()
    {
        base.Init();

        state = FillMoveState.Move;
        queueMove.SetUnits(fillData.ItemQueue);
        queueMove.SetPath(fillData.Path);
        AssignStopMoveDelegate(queueMove);
    }

    public override void Reset()
    {
        state = FillMoveState.Move;
        queueMove.SetUnits(fillData.ItemQueue);
        queueMove.SetPath(fillData.Path);
        AssignStopMoveDelegate(queueMove);
    }

    public override void ProcessState(FillMoveState _state)
    {
        if (state == _state)
            return;

        switch (_state)
        {
            case FillMoveState.Dequeue:
                {
                    if (queueMove.Count == 0)
                    {
                        state = FillMoveState.Finished;
                        break;
                    }

                    queueMove.RemoveHead();
                    fillData.ItemQueue.RemoveAt(0);

                    if (queueMove.Count == 0)
                    {
                        state = FillMoveState.Finished;
                        break;
                    }

                    AssignStopMoveDelegate(queueMove);
                    state = FillMoveState.Move;
                    break;
                }
        }
    }

    public override void UpdateSystem()
    {
        if (state == FillMoveState.Stop || state == FillMoveState.Finished)
            return;

        queueMove.UpdateMovement(fillData.MoveSpeed);
    }

    void AssignStopMoveDelegate(IMovable movable)
    {
        movable.QueueAfterMovement(() =>
        {
            state = FillMoveState.Stop;
            fillData.DequeueSet?.Invoke();
        });
    }
}
