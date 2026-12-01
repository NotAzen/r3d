using UnityEngine;
using UnityEngine.InputSystem;

public interface IInteractable
{
    // interaction function, interactor is used to pass the player
    public void Interact(GameObject interactor);

    public void Hover();
}

public class Interaction : MonoBehaviour
{
    private IInteractable currentInteractable;

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;

        currentInteractable?.Interact(gameObject);
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable))
        {
            currentInteractable?.Hover();

            // track interactable
            currentInteractable = interactable;
            currentInteractable.Hover();
        }
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable) && currentInteractable == interactable)
        {
            currentInteractable.Hover();

            // no more interactable
            currentInteractable = null;
        }
    }
}
