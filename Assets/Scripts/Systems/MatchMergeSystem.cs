using System.Collections.Generic;
using UnityEngine;
using System;

[System.Serializable]
public class MatchMergeSystem : M3ObjectStateSystem<IMatch>
{
    const float _ExitTime = 0.15f;
    const int _Diff = 2;

    // [SerializeField]
    int deckSpace = 7;
    [SerializeField]
    int deckCount;
    [SerializeField]
    int readyCount;
    [SerializeField]
    List<MergeHolder> mergeDeck = new List<MergeHolder>(16);

    readonly List<IMatch> inDeck = new List<IMatch>(16);
    readonly List<IMatch> readyDeck = new List<IMatch>(16);
    readonly Queue<(M3State state, IMatch matchObj)> moveQueue = new Queue<(M3State , IMatch)>(16);

    // Color bucketing (reused)
    readonly Dictionary<MatchColor, List<IMatch>> colorBuckets = new Dictionary<MatchColor, List<IMatch>>(8);

    // Color orders derived from first-occurrence in the respective source lists
    readonly List<MatchColor> colorOrderDeck = new List<MatchColor>(8);
    readonly List<MatchColor> colorOrderReady = new List<MatchColor>(8);
    readonly HashSet<MatchColor> colorOrderSeen = new HashSet<MatchColor>();

    // Sets to accelerate membership checks
    readonly HashSet<IMatch> inDeckSet = new HashSet<IMatch>();
    readonly HashSet<IMatch> readySet = new HashSet<IMatch>();

    // For merge detection
    readonly HashSet<IMatch> mergeSeen = new HashSet<IMatch>();

    Transform mergeParent;

    bool processOrder;
    bool processMergeCheck;

    [SerializeField] MergeData mergeData;
    float exitTimer;
    bool exit;
    int selectCounter;

    static readonly Comparison<IMatch> TierDescThenSelectAsc = (a, b) =>
    {
        int tierCompare = ((int)b.Tier).CompareTo((int)a.Tier);
        if (tierCompare != 0) return tierCompare;
        return a.SelectOrder.CompareTo(b.SelectOrder);
    };

    static readonly Comparison<IMatch> TierDesc = (a, b) => b.Tier.CompareTo(a.Tier);

    public override void Init()
    {
        base.Init();

        processOrder = true;
        processMergeCheck = false;
        exitTimer = 0f;
        exit = false;
        selectCounter = 0;

        if (mergeParent != null) GameObject.Destroy(mergeParent.gameObject);
        mergeParent = new GameObject("New Merges").transform;

        objectStateFlags = M3State.Movable | M3State.Ready | M3State.MoveToDeck | M3State.InDeck | M3State.Full;
    }

    public override void Reset()
    {
        base.Reset();

        inDeck.Clear();
        readyDeck.Clear();
        mergeDeck.Clear();
        colorBuckets.Clear();

        colorOrderDeck.Clear();
        colorOrderReady.Clear();
        colorOrderSeen.Clear();

        mergeSeen.Clear();
        inDeckSet.Clear();
        readySet.Clear();
        moveQueue.Clear();

        processOrder = true;
        processMergeCheck = false;
        exitTimer = 0f;
        exit = false;
        selectCounter = 0;

        if (mergeParent != null) GameObject.Destroy(mergeParent.gameObject);
        mergeParent = new GameObject("New Merges").transform;
    }

    void QueueTick()
    {
        if (queue.Count == 0) return;

        var workQueue = new Queue<KeyValuePair<M3State, IMatch>>(queue);
        queue.Clear();

        while (workQueue.Count > 0)
        {
            var kvp = workQueue.Dequeue();
            var matchObj = kvp.Value;

            switch (kvp.Key)
            {
                case M3State.Movable:
                    {
                        if (!readySet.Contains(matchObj))
                        {
                            if (readyDeck.Count < deckSpace)
                            {
                                readyDeck.Add(matchObj);
                                readySet.Add(matchObj);
                                matchObj.SelectOrder = NextSelectOrder();
                                processOrder = true;
                            }
                        }
                        break;
                    }
                case M3State.Ready:
                    {
                        if (readySet.Contains(matchObj) && !inDeckSet.Contains(matchObj))
                        {
                            if (matchObj is IDeckItem deckObj)
                                deckObj.Index = -1;
                            inDeck.Add(matchObj);
                            inDeckSet.Add(matchObj);
                            processOrder = true;
                        }
                        break;
                    }
                case M3State.InDeck:
                    {
                        if (matchObj is IDeckItem deckObj)
                            deckObj.InDeck = true;
                        processOrder = true;
                        processMergeCheck = true;
                        break;
                    }
                case M3State.Full:
                    {
                        ResetExit();
                        RemoveFromDeck(matchObj);
                        SetForProcessing(M3State.MoveOut, matchObj);
                        processOrder = true;

                        // if (exit)
                        // {
                        //     ResetExit();
                        //     RemoveFromDeck(matchObj);
                        //     SetForProcessing(M3State.MoveOut, matchObj);
                        //     processOrder = true;
                        // }
                        // else
                        // {
                        //     SetForProcessing(M3State.Full, matchObj);
                        // }
                        break;
                    }
                case M3State.End:
                    {
                        RemoveFromDeck(matchObj);
                        processOrder = true;
                        break;
                    }
            }
        }
    }

    public override void UpdateSystem()
    {
        QueueTick();
        ExitTimer();

        if (processOrder)
        {
            processOrder = false;
            // Order ready first (visual intent), then deck
            OrderReady();
            OrderDeck();
        }

        if (processMergeCheck || mergeDeck.Count > 0)
        {
            processMergeCheck = false;
            CheckMerge();
            MergeMergables();
        }
    }

    void ExitTimer()
    {
        if (exit) return;

        exitTimer += Time.deltaTime;
        if (exitTimer >= _ExitTime)
            exit = true;
    }

    void ResetExit()
    {
        exit = false;
        exitTimer = 0f;
    }

    void RemoveFromDeck(IMatch matchObj)
    {
        if (inDeckSet.Remove(matchObj))
        {
            int idx = inDeck.IndexOf(matchObj);
            if (idx >= 0) inDeck.RemoveAt(idx);
        }
        if (readySet.Remove(matchObj))
        {
            int rIdx = readyDeck.IndexOf(matchObj);
            if (rIdx >= 0) readyDeck.RemoveAt(rIdx);
        }
    }

    // Fill colorBuckets with items from 'source' list, reusing lists
    void BucketByColor(List<IMatch> source)
    {
        // Clear existing lists
        foreach (var kv in colorBuckets)
            kv.Value.Clear();

        // Fill
        for (int i = 0; i < source.Count; i++)
        {
            var obj = source[i];
            if (!colorBuckets.TryGetValue(obj.Color, out var list))
            {
                list = new List<IMatch>(8);
                colorBuckets[obj.Color] = list;
            }
            list.Add(obj);
        }
    }

    // Build color order by first-appearance scan on source
    void BuildColorOrderFromSequence(List<IMatch> source, List<MatchColor> colorOrder)
    {
        colorOrder.Clear();
        colorOrderSeen.Clear();

        for (int i = 0; i < source.Count; i++)
        {
            var c = source[i].Color;
            if (colorOrderSeen.Add(c))
                colorOrder.Add(c);
        }

        // Append any bucketed colors not seen in sequence (should be rare when bucket source == sequence)
        foreach (var kv in colorBuckets)
        {
            if (!colorOrderSeen.Contains(kv.Key) && kv.Value.Count > 0)
                colorOrder.Add(kv.Key);
        }
    }

    void OrderDeck()
    {
        // Bucket using current inDeck content
        BucketByColor(inDeck);

        // Build color ordering from first appearance in current inDeck
        BuildColorOrderFromSequence(inDeck, colorOrderDeck);

        // Rebuild ordered deck by iterating colors in first-appearance order
        inDeck.Clear();
        for (int i = 0; i < colorOrderDeck.Count; i++)
        {
            var color = colorOrderDeck[i];
            if (!colorBuckets.TryGetValue(color, out var list) || list.Count == 0)
                continue;

            // Within color: Tier desc, then SelectOrder asc
            list.Sort(TierDescThenSelectAsc);
            inDeck.AddRange(list);
        }

        // Set grid targets and process movement
        for (int i = 0; i < inDeck.Count; i++)
        {
            var obj = inDeck[i];

            if (obj is not IGridMovable gridTargetObj) continue;
            if (obj is not IDeckItem deckObj) continue;
            if (obj is IFillable fillObj && fillObj.Full) continue;

            gridTargetObj.GridTarget = new Vector2Int(i + _Diff, GridData.deckIndex);

            if (deckObj.Index != i)
            {
                bool wasInDeck = deckObj.InDeck;
                deckObj.Index = i;
                if (wasInDeck)
                    SetForProcessing(M3State.MoveWithinDeck, obj);
                else
                    SetForProcessing(M3State.MoveToDeck, obj);
            }
        }

        deckCount = inDeck.Count;
    }

    void OrderReady()
    {
        // Bucket using current readyDeck content
        BucketByColor(readyDeck);

        // Build color ordering from first appearance in current readyDeck
        BuildColorOrderFromSequence(readyDeck, colorOrderReady);

        // Rebuild readyDeck by iterating colors in first-appearance order
        readyDeck.Clear();
        for (int i = 0; i < colorOrderReady.Count; i++)
        {
            var color = colorOrderReady[i];
            if (!colorBuckets.TryGetValue(color, out var list) || list.Count == 0)
                continue;

            // Within color: Tier desc (as per original)
            list.Sort(TierDescThenSelectAsc);
            readyDeck.AddRange(list);
        }

        // Place ready items that are not yet in the deck
        for (int i = 0; i < readyDeck.Count; i++)
        {
            var obj = readyDeck[i];
            if (inDeckSet.Contains(obj)) continue;

            if (obj is not IGridMovable gridTargetObj) continue;
            if (obj is not IDeckItem deckObj) continue;

            gridTargetObj.GridTarget = new Vector2Int(i + _Diff, GridData.deckIndex);

            if (deckObj.Index != i)
            {
                deckObj.Index = i;
                SetForProcessing(M3State.MoveToReady, obj);
            }
        }

        readyCount = readyDeck.Count;
    }

    void CheckMerge()
    {
        // Build set of objects already part of any MergeHolder
        mergeSeen.Clear();
        for (int m = 0; m < mergeDeck.Count; m++)
        {
            var objs = mergeDeck[m].MergeObjects;
            for (int k = 0; k < objs.Length; k++)
                mergeSeen.Add(objs[k]);
        }

        // Bucket current inDeck and build color order from it
        BucketByColor(inDeck);
        BuildColorOrderFromSequence(inDeck, colorOrderDeck);

        // For each color in first-appearance order, scan contiguous mergable runs by Match()
        for (int ci = 0; ci < colorOrderDeck.Count; ci++)
        {
            var color = colorOrderDeck[ci];
            if (!colorBuckets.TryGetValue(color, out var list) || list.Count == 0)
                continue;

            int count = list.Count;
            IMatch primary = list[0];
            int counter = 1;
            int toMerge = mergeData.GetToMerge(primary.Tier);
            IMatch current;

            void ResetCounter()
            {
                primary = current;
                counter = 1;
                toMerge = mergeData.GetToMerge(primary.Tier);
            }

            for (int i = 1; i < count; i++)
            {
                current = list[i];

                if (!primary.Mergable)
                {
                    ResetCounter();
                    continue;
                }
                else if (current is IFillable fillObj && fillObj.Full)
                {
                    ResetCounter();
                    continue;
                }
                else if (primary.Match(current) && current.Mergable && !mergeSeen.Contains(current))
                {
                    counter++;
                }
                else
                {
                    ResetCounter();
                    continue;
                }

                if (counter == toMerge)
                {
                    int startIndex = i - toMerge + 1;

                    var mergeObjs = new IMatch[toMerge];
                    for (int t = 0; t < toMerge; t++)
                        mergeObjs[t] = list[startIndex + t];

                    var holder = new MergeHolder(toMerge, mergeObjs);
                    mergeDeck.Add(holder);

                    int insertIndex = IndexInDeckFast(mergeObjs[0]);
                    if (insertIndex < 0) insertIndex = 0;

                    if (insertIndex <= readyDeck.Count)
                        readyDeck.Insert(insertIndex, holder);
                    else
                        readyDeck.Add(holder);

                    for (int t = 0; t < toMerge; t++)
                    {
                        var obj = mergeObjs[t];
                        obj.Mergable = false;
                        mergeSeen.Add(obj);
                        if (readySet.Remove(obj))
                        {
                            int rIdx = readyDeck.IndexOf(obj);
                            if (rIdx >= 0) readyDeck.RemoveAt(rIdx);
                        }
                    }

                    processOrder = true;
                }
            }
        }
    }

    void MergeMergables()
    {
        for (int i = mergeDeck.Count - 1; i >= 0; i--)
        {
            var mergable = mergeDeck[i];

            if (!GetMergeReady(mergable)) continue;

            int insertIndex = IndexInDeckFast(mergable.MergeObjects[0]);
            if (insertIndex < 0)
            {
                mergeDeck.RemoveAt(i);
                continue;
            }

            var objs = mergable.MergeObjects;
            var gameObjects = new GameObject[objs.Length];
            for (int j = 0; j < objs.Length; j++)
                gameObjects[j] = ((MonoBehaviour)objs[j]).gameObject;

            var prefab = mergeData.GetMergeObject(mergable.Color, mergable.Tier);
            IMatch mergedObj = GameObject.Instantiate(prefab, mergeParent).GetComponent<IMatch>();
            mergedObj.Mergable = false;

            if (mergedObj is IDeckItem mergedDeckItem)
                mergedDeckItem.InDeck = true;

            // Remove holder from queues before insert
            mergeDeck.RemoveAt(i);
            int readyHolderIdx = readyDeck.IndexOf(mergable);
            if (readyHolderIdx >= 0) readyDeck.RemoveAt(readyHolderIdx);

            inDeck.Insert(insertIndex, mergedObj);
            inDeckSet.Add(mergedObj);
            mergedObj.SelectOrder = objs[^1].SelectOrder;

            if (insertIndex < readyDeck.Count)
                readyDeck.Insert(insertIndex, mergedObj);
            else
                readyDeck.Add(mergedObj);
            readySet.Add(mergedObj);

            for (int j = 0; j < objs.Length; j++)
            {
                var obj = objs[j];
                RemoveFromDeck(obj);
                SetForProcessing(M3State.Merging, obj);
            }

            processOrder = true;

            M3Animation.Instance.AnimateMergeFollow(
                gameObjects,
                ((MonoBehaviour)mergedObj).gameObject,
                () =>
                {
                    int amount = 0;
                    for (int j = 0; j < objs.Length; j++)
                        if (objs[j] is IFillable fillObj)
                            amount += fillObj.Amount;

                    if (mergedObj is IFillable mergeFill)
                        mergeFill.Amount = amount;
                },
                () =>
                {
                    SetForProcessing(M3State.InDeck, mergedObj);
                    mergedObj.Mergable = true;
                }
            );
        }
    }

    bool GetMergeReady(MergeHolder holder)
    {
        var objs = holder.MergeObjects;
        for (int i = 0; i < objs.Length; i++)
        {
            if (objs[i] is IDeckItem deckObj)
            {
                if (!deckObj.InDeck) return false;
            }
        }
        return true;
    }

    int IndexInDeckFast(IMatch match)
    {
        if (match is IDeckItem d)
        {
            int idx = d.Index;
            if ((uint)idx < (uint)inDeck.Count && ReferenceEquals(inDeck[idx], match))
                return idx;
        }
        return inDeck.IndexOf(match);
    }

    int NextSelectOrder()
    {
        selectCounter += 1;
        return selectCounter;
    }
}