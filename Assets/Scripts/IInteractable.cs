
using UnityEngine.EventSystems;

public interface IInteractable : IPointerDownHandler
{
    bool Interactable{ get; set; }
}