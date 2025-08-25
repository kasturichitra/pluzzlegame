using System.Collections.Generic;
using UnityEngine;

public interface IQueueMovable : IMovable
{
    void SetUnits(List<GameObject> objects);
    GameObject RemoveHead();
    GameObject RemoveAt(int index);
    void AddToTail(GameObject obj);
    int Count { get; }
}
