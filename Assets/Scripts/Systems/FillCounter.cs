using UnityEngine;
using System.Linq;
using System;
using FrameWork;

[System.Serializable]
public class FillCounter : FWSystem
{
    public int itemCount;
    public int itemCapacity;
    public int containerCount;
    public int baseCount;
    public int totalCapacity;
    public int filledAmount;

    IFillItem[] items;
    IFillable[] containers;

    [SerializeField] FillData fillData;

    public override void Init()
    {
    }

    public override void DeInit()
    {
    }

    public override void Reset()
    {
    }

    public override void UpdateSystem()
    {
        Calc();
    }

    void Calc()
    {
        items = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OfType<IFillItem>().ToArray();
        containers = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OfType<IFillable>().ToArray();

        itemCount = items.Length;
        containerCount = containers.Length;

        itemCapacity = 0;
        totalCapacity = 0;
        baseCount = 0;
        filledAmount = 0;

        foreach (var cont in containers)
        {
            int cap = fillData.GetCapacity(cont.Tier);
            totalCapacity += cap;
            if (cap == 0)
                baseCount += 1;
            filledAmount += cont.Amount;
        }

        foreach (var item in items)
        {
            itemCapacity += item.Amount;
        }

        totalCapacity += fillData.GetCapacity(MatchTier.Tier1) * Mathf.RoundToInt(baseCount / 3);
    }
}