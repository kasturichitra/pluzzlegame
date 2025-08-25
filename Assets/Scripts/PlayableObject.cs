using UnityEngine;
using UnityEngine.EventSystems;
using FrameWork;
using TMPro;
using System;

public class PlayableObject : MonoBehaviour, IGridMovable, IInteractable, IMatch, IMoveSwitch<MoveType>, IFillable, IDeckItem
{
    static Vector3 Forward = -Vector3.forward;

    [SerializeField] bool interact = true;
    Vector2Int gridTarget;
    MoveType moveType;
    Movement movement;
    bool mergeFlag = true;
    bool inDeck = false;
    int deckIndex = -1;
    int selectOrder = -1;
    bool full = false;
    int capacity = 0;

    [SerializeField] int amount = 0;
    [SerializeField] MatchColor color;
    [SerializeField] MatchTier tier;
    [SerializeField] bool canMerge;

    TMP_Text textElement;

    bool IMovable.IsMoving => movement != null && movement.IsMoving;
    Vector3 IMovable.Forward => transform.position;
    void IMovable.QueueAfterSegment(Delegate del) => movement?.QueueAfterSegment(del);
    void IMovable.QueueAfterMovement(Delegate del) => movement?.QueueAfterMovement(del);
    bool IMatch.Match(object obj) => obj is IMatch other && color == other.Color && tier == other.Tier;
    
    public MatchColor Color => color;
    public MatchTier Tier => tier;

    void Start()
    {
        StateObjectSystem<M3State>.SetForProcessing(M3State.CheckMovable, this);
        GetText();

        transform.forward = Forward;
        textElement.transform.forward = Camera.main.transform.forward;
    }

    public void Reset()
    {
        interact = true;
        mergeFlag = true;
        inDeck = false;
        deckIndex = -1;
        selectOrder = -1;
        amount = 0;
        capacity = 0;
        full = false;
        textElement.gameObject.SetActive(false);
    }

    bool IInteractable.Interactable
    {
        get => interact;
        set => interact = value;
    }

    bool IMatch.Mergable
    {
        get => mergeFlag && canMerge;
        set => mergeFlag = value;
    }

    Vector2Int IGridMovable.GridTarget
    {
        get => gridTarget;
        set => gridTarget = value;
    }

    bool IFillable.Full => full;
    void IFillable.SetCapacity(int cap)
    {
        capacity = cap;

        if (capacity > 0)
            SetDisplay(true, amount.ToString() + "/" + capacity.ToString());

        if (amount < capacity)
            full = false;
    }

    int IFillable.Amount
    {
        get => amount;
        set
        {
            amount = value;
            if (amount >= capacity)
                full = true;

            if (amount > 0)
                SetDisplay(true, amount.ToString() + "/" + capacity.ToString());
            else
                SetDisplay(false);
        }
    }
    
    bool IDeckItem.InDeck
    {
        get => inDeck;
        set => inDeck = value;
    }
    
    int IDeckItem.Index
    {
        get => deckIndex;
        set => deckIndex = value;
    }

    int IMatch.SelectOrder
    {
        get => selectOrder;
        set => selectOrder = value;
    }

    void IMoveSwitch<MoveType>.SetMovement(MoveType type)
    {
        if (moveType == type && movement != null)
            return;

        moveType = type;
        switch (type)
        {
            case MoveType.Deck:
                movement = new CatmulRomSplineMove();
                break;
            case MoveType.Hop:
                movement = new DirectPathHopMove();
                break;
            default:
                movement = new CatmulRomSplineMove();
                break;
        }

        movement.DefaultForward = Forward;
    }

    void IMovable.SetPath(Vector3[] newPath, bool rotateAtEnd)
    {
        if (movement == null)
            return;

        movement.SetTransform(transform);
        movement.SetPath(newPath, rotateAtEnd);
    }

    void IMovable.UpdateMovement(float moveSpeed)
    {
        if (movement == null)
            return;

        movement.UpdateMovement(moveSpeed);
        transform.position = movement.Position;
        if (movement.Forward.sqrMagnitude > 1e-8f)
            transform.rotation = Quaternion.LookRotation(movement.Forward, Vector3.up);

        textElement.transform.forward = Camera.main.transform.forward;
    }

    void IPointerDownHandler.OnPointerDown(PointerEventData data)
    {
        if (!interact)
            return;

        StateObjectSystem<M3State>.SetForProcessing(M3State.Movable, this);
    }

    void SetDisplay(bool active, string text = "")
    {
        if (textElement == null)
            GetText(active);
        else
            textElement.gameObject.SetActive(active);
        textElement.text = text;
        textElement.transform.forward = Camera.main.transform.forward;
    }

    void GetText(bool active = false)
    {
        if (textElement != null)
            return;

        textElement = GetComponentInChildren<TMP_Text>();
        textElement.gameObject.SetActive(active);
    }
}