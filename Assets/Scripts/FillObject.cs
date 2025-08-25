using UnityEngine;

public class FillObject : MonoBehaviour, IFillItem
{
    [SerializeField] int fillAmount;
    [SerializeField] MatchColor color;

    int IFillItem.Amount => fillAmount;
    MatchColor IFillItem.Color => color;
}