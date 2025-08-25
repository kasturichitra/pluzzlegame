using System;
using System.Collections.Generic;
using FrameWork;
using UnityEditor;
using UnityEngine;

public class LevelSystem : StateSystem<GameState>
{
    const MatchTier fallbackTier = MatchTier.Tier1;

    private struct ParentChildren
    {
        public Transform parent;
        public Transform[] children;

        public ParentChildren(string name)
        {
            parent = new GameObject(name).transform;
            children = null;
        }

        public void Clear()
        {
            string name = parent.gameObject.name;
            GameObject.Destroy(parent.gameObject);
            parent = new GameObject(name).transform;
            children = null;
        }
    }

    [System.Serializable]
    private struct LevelInfo
    {
        [SerializeField][EnumNamedArray(typeof(MatchTier))][Range(0, 1)]public float[] tierPercentages;
    }

    [SerializeField] Transform mapForm;
    [SerializeField] Transform conveyorForm;
    [Space(8)]
    [SerializeField] Texture2D gridLayout;
    [SerializeField] Texture2D levelIMG;
    [Space(8)]
    [SerializeField] GridData gridData;
    [SerializeField] MergeData mergeData;
    [SerializeField] FillData fillData;

    [SerializeField] LevelInfo level;

    ParentChildren match;
    ParentChildren belt;

    public override void Init()
    {
        match = new ParentChildren("Match Items");
        belt = new ParentChildren("Belt Items");

        InitGrid();
        InitBelt();
        SetLevel();
        ReflectLevel();
    }

    public override void DeInit() { }

    public override void Reset()
    {
        match.Clear();
        belt.Clear();

        InitGrid();
        InitBelt();
        SetLevel();
        ReflectLevel();
    }

    public override void ProcessState(GameState obj) { }

    void InitGrid()
    {
        int count = mapForm.childCount;
        match.children = new Transform[count];

        for (int i = 0; i < count; i++)
            match.children[i] = mapForm.GetChild(i);

        int width = GridData.gridWidth;
        int height = GridData.gridHeight;
        int index = 0;

        Node[,] grid = new Node[width, height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color col = gridLayout.GetPixel(x, y);

                grid[x, y] = new Node(x, y);

                if (col.r > 0 && index < match.children.Length)
                {
                    grid[x, y].position = match.children[index].position;
                    grid[x, y].index = index;
                    grid[x, y].walkable = true;
                    index++;
                }
            }
        }

        gridData.SetGrid(grid);
    }

    void InitBelt()
    {
        int count = conveyorForm.childCount;
        belt.children = new Transform[count];
        Vector3[] beltPath = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            belt.children[i] = conveyorForm.GetChild(i);
            beltPath[i] = belt.children[i].position;
        }

        fillData.SetPath(beltPath);
    }

    void SetLevel()
    {
        int widthL = GridData.imageWidth;
        int heightL = GridData.imageHeight;

        bool[,] _traverse = new bool[widthL, heightL];
        bool[,] _spawn = new bool[widthL, heightL];

        bool traversable;
        bool spawnable;
        Color col;
        int difference = 2;

        for (int y = 0; y < heightL; y++)
        {
            for (int x = 0; x < widthL; x++)
            {
                col = levelIMG.GetPixel(x, y);

                spawnable = col.b > 0;
                traversable = col.r > 0;

                _spawn[x, y] = spawnable;
                _traverse[x, y] = traversable;
            }
        }

        for (int y = 0; y < heightL; y++)
            for (int x = difference; x < widthL + difference; x++)
            {
                gridData.Grid[x, y].walkable = _traverse[x - difference, y];
            }

        gridData.SetLevelData(new LevelData { traverse = _traverse, spawn = _spawn });
    }

    void ReflectLevel()
    {
        int widthL = GridData.imageWidth;
        int heightL = GridData.imageHeight;

        int difference = 2;

        bool active;
        bool spawn;
        int index;

        List<Vector3> spawnPositions = new List<Vector3>();

        for (int y = 0; y < heightL; y++)
        {
            for (int x = difference; x < widthL + difference; x++)
            {
                active = gridData.Grid[x, y].walkable;
                spawn = gridData.LevelData.spawn[x - difference, y];
                index = gridData.Grid[x, y].index;
                match.children[index].gameObject.SetActive(active);
    
                if (active && spawn)
                    spawnPositions.Add(gridData.Grid[x, y].position);
            }
        }

        // After marking walkable, spawn procedural merge items
        GenerateAndSpawnAllItems(spawnPositions);
    }

    void GenerateAndSpawnAllItems(List<Vector3> spawnPositions)
    {
        System.Random rand = new();

        // Clear carry-over
        if (fillData.ItemQueue != null)
            fillData.ItemQueue.Clear();

        int spawnSlots = spawnPositions.Count;
        if (spawnSlots <= 0)
        {
            fillData.ItemQueue = new List<GameObject>();
            return;
        }

        // Short-hands
        int Cap(MatchTier t) => fillData.GetCapacity(t);
        int ToMerge(MatchTier t) => mergeData.GetToMerge(t);

        // 0) Validate MergeData for Base
        int baseGroupSize = ToMerge(MatchTier.Base);
        if (baseGroupSize <= 0)
        {
            Debug.LogWarning("[LevelGen] ToMerge(Base) <= 0; forcing to 2 to avoid division by zero.");
            baseGroupSize = 2;
        }

        // 1) Build exactly 'spawnSlots' items (no expansion).
        MatchColor[] colors = (MatchColor[])System.Enum.GetValues(typeof(MatchColor));
        MatchTier[] tiers = (MatchTier[])System.Enum.GetValues(typeof(MatchTier));

        // Use level-defined distribution (tiers aligned with level.tierPercentages by index).
        var topItems = BuildWithTierCap(spawnSlots, colors, tiers, level.tierPercentages);

        // 1a) Enforce full Base groups per color to avoid leftover Base pieces.
        {
            Dictionary<MatchColor, int> basePerColor = new Dictionary<MatchColor, int>();
            foreach (var it in topItems)
            {
                if (it.tier == MatchTier.Base)
                    basePerColor[it.color] = basePerColor.TryGetValue(it.color, out var c) ? c + 1 : 1;
            }

            foreach (var kv in basePerColor)
            {
                var color = kv.Key;
                int remainder = kv.Value % baseGroupSize;
                if (remainder == 0) continue;

                for (int i = 0; i < topItems.Count && remainder > 0; i++)
                {
                    if (topItems[i].color == color && topItems[i].tier == MatchTier.Base)
                    {
                        topItems[i] = (color, fallbackTier);
                        remainder--;
                    }
                }
            }
        }

        // 1b) Promote zero-capacity containers so none remain unfunded.
        // Any tier >= 1 with Cap(tier) == 0 is promoted to the nearest higher tier
        // that has positive capacity; if none exist, demote to Base (which contributes only via Base groups).
        for (int i = 0; i < topItems.Count; i++)
        {
            var (color, tier) = topItems[i];

            if (tier >= MatchTier.Tier1 && Cap(tier) <= 0)
            {
                // Try promote up to a tier that has positive capacity
                MatchTier newTier = tier;
                bool found = false;

                for (int t = (int)tier + 1; t <= (int)MatchTier.Tier3; t++)
                {
                    var candidate = (MatchTier)t;
                    if (Cap(candidate) > 0)
                    {
                        newTier = candidate;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    // If no higher tier has capacity, fall back to Base (will be funded only via Base groups)
                    newTier = MatchTier.Base;
                }

                topItems[i] = (color, newTier);
            }
        }

        // Shuffle after promotions
        Shuffle(topItems, rand);

        // 2) Spawn exactly one merge item per spawn position
        for (int i = 0; i < spawnPositions.Count; i++)
        {
            var it = topItems[i];
            SpawnMergeItem(it.color, it.tier, spawnPositions[i]);
        }

        // 3) Mark nodes occupied
        for (int i = 0; i < spawnPositions.Count; i++)
        {
            var node = PathFindingUtil.FindClosestNode(gridData.Grid, spawnPositions[i]);
            if (node != null) node.occupied = true;
        }

        // 4) Compute total fill demand per color (after all promotions):
        // - Tier >= 1: add Cap(tier) directly for each item (now guaranteed Cap(tier) >= 0; zero-cap tiers were promoted away).
        // - Base: per color, each full group of 'baseGroupSize' contributes Cap(Tier1).
        Dictionary<MatchColor, int> demandByColor = new Dictionary<MatchColor, int>();
        Dictionary<MatchColor, int> baseCountByColor = new Dictionary<MatchColor, int>();

        for (int i = 0; i < topItems.Count; i++)
        {
            var it = topItems[i];

            if (it.tier == MatchTier.Base)
            {
                baseCountByColor[it.color] = baseCountByColor.TryGetValue(it.color, out var cnt) ? cnt + 1 : 1;
            }
            else
            {
                int add = Mathf.Max(0, Cap(it.tier)); // should be >0 after promotion, but keep safe
                if (add <= 0) continue;

                demandByColor[it.color] = demandByColor.TryGetValue(it.color, out var cur) ? cur + add : add;
            }
        }

        int capT1 = Mathf.Max(0, Cap(MatchTier.Tier1));
        foreach (var kv in baseCountByColor)
        {
            int baseCount = kv.Value;
            int fullGroups = baseCount / baseGroupSize; // no remainder due to step 1a
            int add = fullGroups * capT1;
            if (add <= 0) continue;

            demandByColor[kv.Key] = demandByColor.TryGetValue(kv.Key, out var cur) ? cur + add : add;
        }

        // 5) Build the fill queue from demand
        List<MatchColor> fillColorsPlan = new List<MatchColor>();
        foreach (var kv in demandByColor)
        {
            for (int i = 0; i < kv.Value; i++)
                fillColorsPlan.Add(kv.Key);
        }

        if (fillColorsPlan.Count == 0)
        {
            fillData.ItemQueue = new List<GameObject>();
            return;
        }

        Shuffle(fillColorsPlan, rand);

        // 6) Instantiate fill items on the belt
        Vector3 origin = (fillData.Path != null && fillData.Path.Length > 0) ? fillData.Path[0] : Vector3.zero;
        float gap = fillData.ItemGap;
        var fillObjs = new List<GameObject>(fillColorsPlan.Count);

        for (int i = 0; i < fillColorsPlan.Count; i++)
        {
            var pos = origin + Vector3.right * (gap * i);
            fillObjs.Add(SpawnFillItem(fillColorsPlan[i], pos));
        }

        // 7) Assign to FillData
        fillData.ItemQueue = fillObjs;
    }

    List<(MatchColor color, MatchTier tier)> BuildWithTierCap(
        int count,
        MatchColor[] colors,
        MatchTier[] tiers,
        float[] tierPercentage)
    {
        // Input validation and normalization
        if (count <= 0)
            return new List<(MatchColor, MatchTier)>();

        if (colors == null || colors.Length == 0)
            colors = new[] { MatchColor.Red };

        if (tiers == null || tierPercentage == null || tiers.Length == 0 || tiers.Length != tierPercentage.Length)
            throw new System.ArgumentException("tiers and tierPercentage must be non-null, same length, and non-empty.");

        // Normalize percentages to sum = 1 (handle zeros and arbitrary totals)
        float sum = 0f;
        for (int i = 0; i < tierPercentage.Length; i++)
            sum += Mathf.Max(0f, tierPercentage[i]);

        // If all zeros, default to uniform distribution
        if (sum <= 0f)
        {
            float uniform = 1f / tiers.Length;
            for (int i = 0; i < tierPercentage.Length; i++)
                tierPercentage[i] = uniform;
            sum = 1f;
        }

        // Build target counts via Largest Remainder Method (Hamilton method)
        int[] baseCounts = new int[tiers.Length];
        float[] exactCounts = new float[tiers.Length];
        float[] remainders = new float[tiers.Length];

        int assigned = 0;
        for (int i = 0; i < tiers.Length; i++)
        {
            float p = Mathf.Max(0f, tierPercentage[i]) / sum;   // normalized share
            float exact = p * count;
            int floor = Mathf.FloorToInt(exact);
            baseCounts[i] = floor;
            exactCounts[i] = exact;
            remainders[i] = exact - floor;
            assigned += floor;
        }

        // Distribute remaining slots to the largest remainders
        int remaining = count - assigned;
        while (remaining > 0)
        {
            int bestIdx = 0;
            float bestRem = -1f;

            for (int i = 0; i < remainders.Length; i++)
            {
                if (remainders[i] > bestRem)
                {
                    bestRem = remainders[i];
                    bestIdx = i;
                }
            }

            baseCounts[bestIdx] += 1;
            remainders[bestIdx] = -1f; // mark as used so next largest is picked
            remaining--;
        }

        // Build the list according to final counts
        var result = new List<(MatchColor color, MatchTier tier)>(count);

        int colorIdx = 0;
        for (int i = 0; i < tiers.Length; i++)
        {
            int c = baseCounts[i];
            for (int k = 0; k < c; k++)
            {
                var color = colors[colorIdx];
                colorIdx = (colorIdx + 1) % colors.Length;

                result.Add((color, tiers[i]));
            }
        }

        // Safety: ensure exact size (should already be exact)
        if (result.Count > count)
            result.RemoveRange(count, result.Count - count);
        else if (result.Count < count)
        {
            // If due to any unforeseen rounding glitch, pad with the last tier
            while (result.Count < count)
            {
                var color = colors[colorIdx];
                colorIdx = (colorIdx + 1) % colors.Length;
                result.Add((color, fallbackTier));
            }
        }

        return result;
    }

    void Shuffle<T>(IList<T> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    GameObject SpawnMergeItem(MatchColor color, MatchTier tier, Vector3 position)
    {
        return GameObject.Instantiate(mergeData.GetMergeObject(color, tier), position + (Vector3.up * GridData.heightOffset), Quaternion.identity, match.parent);
    }
    
    GameObject SpawnFillItem(MatchColor color, Vector3 position)
    {
        return GameObject.Instantiate(fillData.GetFillItem(color), position + (Vector3.up * FillData.heightOffset), Quaternion.identity, belt.parent);
    }
}