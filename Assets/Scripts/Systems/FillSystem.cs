using UnityEngine;
using System.Collections.Generic;
using FrameWork;
using System;

public interface IFillable
{
    int Amount { get; set; }
    MatchColor Color { get; }
    MatchTier Tier { get; }
    bool Full { get;}
    void SetCapacity(int cap);
}

public class FillSystem : M3ObjectStateSystem<IFillable>
{
    readonly Dictionary<MatchColor, List<IFillable>> fillables = new Dictionary<MatchColor, List<IFillable>>(8);

    //[SerializeField]
    bool pauseFill = false;
    //[SerializeField]
    bool processFillables = false;

    [SerializeField] FillData fillData;

    // [Space(8)][Header ("Debug")]
    // [SerializeField]
    MatchColor headColor;
    // [SerializeField]
    int counter;

    // Cache capacities by tier to avoid repeated calls
    readonly Dictionary<MatchTier, int> capacityCache = new Dictionary<MatchTier, int>(8);

    // Priority comparer: Tier desc, then SelectOrder asc
    static readonly Comparison<IFillable> FillPriority = (a, b) =>
    {
        var am = (IMatch)a;
        var bm = (IMatch)b;

        int tierCmp = ((int)bm.Tier).CompareTo((int)am.Tier); // higher tier first
        if (tierCmp != 0) return tierCmp;

        return am.SelectOrder.CompareTo(bm.SelectOrder); // lower SelectOrder first
    };

    public override void Init()
    {
        base.Init();

        fillables.Clear();
        capacityCache.Clear();

        pauseFill = false;
        processFillables = false;
        counter = 0;

        if (fillData != null) fillData.DequeueSet += SetProcessFillables;

        objectStateFlags = M3State.MoveToDeck | M3State.InDeck | M3State.Merging | M3State.End;
    }

    public override void DeInit()
    {
        base.DeInit();
        if (fillData != null) fillData.DequeueSet -= SetProcessFillables;
    }

    public override void Reset()
    {
        base.Reset();

        pauseFill = false;
        processFillables = false;

        fillables.Clear();
        capacityCache.Clear();
        counter = 0;
    }

    void QueueTick()
    {
        if (queue.Count == 0) return;

        var workQueue = new Queue<KeyValuePair<M3State, IFillable>>(queue);
        queue.Clear();

        while (workQueue.Count > 0)
        {
            var kvp = workQueue.Dequeue();
            var fillObj = kvp.Value;

            switch (kvp.Key)
            {
                case M3State.MoveToDeck:
                    {
                        // Temporarily pause while movement is happening
                        pauseFill = true;
                        break;
                    }
                case M3State.InDeck:
                    {
                        if (!fillables.TryGetValue(fillObj.Color, out var list))
                        {
                            list = new List<IFillable>(8);
                            fillables[fillObj.Color] = list;
                        }

                        // Add once, then sort by priority (Tier desc, SelectOrder asc)
                        if (!ListContainsRef(list, fillObj))
                        {
                            list.Add(fillObj);
                            fillObj.SetCapacity(fillData.GetCapacity(fillObj.Tier));
                            list.Sort(FillPriority);
                        }

                        // Resume filling
                        pauseFill = false;
                        break;
                    }
                case M3State.Merging:
                    {
                        // Pause during merging and remove source container
                        pauseFill = true;
                        RemoveFillable(fillObj);
                        break;
                    }
                case M3State.End:
                    {
                        RemoveFillable(fillObj);
                        break;
                    }
            }
        }
    }

    public override void UpdateSystem()
    {
        QueueTick();

        // Only try to process when allowed and there are items enqueued
        if (!pauseFill && processFillables && fillData != null && fillData.ItemQueue.Count > 0)
        {
            if (CheckFillable(out var item, out var fillObj))
            {
                ProcessFillable(item, fillObj);
            }
        }
    }

    void ProcessFillable(IFillItem item, IFillable fillObj)
    {
        // Consume one item, then let the FillMoveState drive the next dequeue attempt
        processFillables = false;

        var obj = ((MonoBehaviour)item).gameObject;
        var containerObj = ((MonoBehaviour)fillObj).gameObject;

        fillObj.Amount += item.Amount;
        counter += 1;

        int capacity = GetCapacityCached(fillObj.Tier);
        if (fillObj.Full)
        {
            RemoveFillable(fillObj);
            M3Animation.Instance.AnimateFillFollow(obj, containerObj,
                () => SetForProcessing(M3State.Full, fillObj));
        }
        else
        {
            M3Animation.Instance.AnimateFillFollow(obj, containerObj);
        }

        StateSystem<FillMoveState>.SetForProcessing(FillMoveState.Dequeue);
    }

    // Picks the first container (by priority) that can accept the item
    bool CheckFillable(out IFillItem item, out IFillable fillObj)
    {
        item = null;
        fillObj = null;

        if (pauseFill) return false;
        if (!processFillables) return false;
        if (fillData == null) return false;

        var q = fillData.ItemQueue;
        if (q == null || q.Count == 0) return false;

        item = q[0].GetComponent<IFillItem>();
        if (item == null) return false;

        headColor = item.Color;

        if (!fillables.TryGetValue(item.Color, out var containers) || containers.Count == 0)
            return false;

        // containers is already sorted by priority
        for (int i = 0; i < containers.Count; i++)
        {
            var c = containers[i];
            int capacity = GetCapacityCached(c.Tier);
            if (c.Amount + item.Amount <= capacity)
            {
                fillObj = c;
                return true;
            }
        }

        return false;
    }

    void RemoveFillable(IFillable container)
    {
        if (fillables.TryGetValue(container.Color, out var list))
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], container))
                {
                    list.RemoveAt(i);
                    break;
                }
            }
            if (list.Count == 0)
                fillables.Remove(container.Color);
        }
    }

    // Only used when SelectOrder (or Tier) of a container changes at runtime
    void ResortContainer(IFillable container)
    {
        if (fillables.TryGetValue(container.Color, out var list) && list.Count > 1)
            list.Sort(FillPriority);
    }

    // Reference equality scan (avoids overheads associated with Collections.Generic.Contains)
    static bool ListContainsRef(List<IFillable> list, IFillable item)
    {
        for (int i = 0; i < list.Count; i++)
            if (ReferenceEquals(list[i], item)) return true;
        return false;
    }

    // Caching of capacity fetches from scriptable object, Cannot be used if capacity of tiers changes during runtime
    int GetCapacityCached(MatchTier tier)
    {
        if (!capacityCache.TryGetValue(tier, out int cap))
        {
            cap = fillData.GetCapacity(tier);
            capacityCache[tier] = cap;
        }
        return cap;
    }

    void SetProcessFillables() => processFillables = true;
}
