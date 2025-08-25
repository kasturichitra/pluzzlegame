using UnityEngine;
using FrameWork;
using System.Collections.Generic;

public abstract class M3ObjectStateSystem<T> : StateObjectSystem<M3State>
{
    protected Queue<KeyValuePair<M3State, T>> queue = new Queue<KeyValuePair<M3State, T>>();
    public override void Init() => ProcessDelegate += ProcessStateObject;
    public override void DeInit() => ProcessDelegate -= ProcessStateObject;
    public override void Reset() => queue.Clear();

    protected virtual void ProcessStateObject(M3State state, object obj)
    {
        if ((objectStateFlags & state) == 0)
            return;

        if (obj is not T type)
            return;

        queue.Enqueue(new KeyValuePair<M3State, T>(state, type));
    }
}

[System.Flags]
public enum M3State : ushort
{
    CheckMovable                = 1 << 0,
    Movable                     = 1 << 1,
    MoveToReady                 = 1 << 2,
    Ready                       = 1 << 3,
    MoveToDeck                  = 1 << 4,
    MoveWithinDeck              = 1 << 5,
    InDeck                      = 1 << 6,
    Merging                     = 1 << 7,
    Full                        = 1 << 8,
    MoveOut                     = 1 << 9,
    End                         = 1 << 10,
}