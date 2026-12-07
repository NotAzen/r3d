using UnityEngine;
using UnityEngine.InputSystem;

public interface IInteractable
{
    // interaction function, interactor is used to pass the player
    public void Interact(GameObject interactor, bool close = false);

    public void Hover(bool close = false);
}

public class Interaction : MonoBehaviour
{
    private IInteractable currentInteractable;
    private ElasticTween holdProgressTween;

    void Update()
    {

    }

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        Debug.Log(ctx.startTime);
        Debug.Log("giojk");

        if (ctx.started)
        {
            // start hold timer
        }
        else if (ctx.canceled)
        {
            // cancel timer
        }
        else if (ctx.performed)
        {
            // 
            currentInteractable?.Interact(gameObject);
        }
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable))
        {
            currentInteractable?.Hover(close: true);

            // track interactable
            currentInteractable = interactable;
            currentInteractable.Hover();
        }
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable) && currentInteractable == interactable)
        {
            currentInteractable.Hover(close: true);

            // no more interactable
            currentInteractable = null;
        }
    }
}
