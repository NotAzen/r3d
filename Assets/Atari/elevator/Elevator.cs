using UnityEngine;

public class Elevator : MonoBehaviour, IInteractable
{
    private bool isHover = false;
    private bool inInteraction = false;

    public void Interact(GameObject interactor)
    {
        if (inInteraction) Close();
        else Open();
    }

    private void Open()
    {
        inInteraction = true;
    }

    private void Close()
    {
        inInteraction = false;
    }
}
