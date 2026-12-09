using UnityEngine;
using UnityEngine.InputSystem;

public interface IInteractable
{
    public void StartInteract();
    public void CancelInteract();

    // interaction function, interactor is used to pass the player
    public void Interact(GameObject interactor, bool close = false);

    public void Hover(bool close = false);
}

public class Interaction : MonoBehaviour
{
    private InputActionAsset playerActions => GetComponent<PlayerInput>().actions;
    private IInteractable currentInteractable;

    void Start()
    {
        playerActions.FindAction("Interact").Disable();
    }

    void Update()
    {
    }

    public void OnInteract(InputAction.CallbackContext ctx)
    {
        // ltierally can't interact with anything
        if (currentInteractable == null) return;

        Debug.Log(ctx.startTime);
        Debug.Log("giojk");

        if (ctx.started)
        {
            // start hold timer
            currentInteractable.StartInteract();
        }
        else if (ctx.canceled)
        {
            // cancel timer
            currentInteractable.CancelInteract();
        }
        else if (ctx.performed)
        {
            // interact
            currentInteractable.Interact(gameObject);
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

            playerActions.FindAction("Interact").Enable();
        }
    }

    public void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable) && currentInteractable == interactable)
        {
            currentInteractable.Hover(close: true);

            // no more interactable
            currentInteractable = null;

            playerActions.FindAction("Interact").Disable();
        }
    }
}
