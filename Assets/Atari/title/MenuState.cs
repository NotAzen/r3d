using UnityEngine;
using UnityEngine.InputSystem;

public enum MenuStates
{
    MainMenu,
    CreditsSelection,
    Credits,
}

public class MenuState : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float transitionSpeed = 0.1f;
    [SerializeField] private MenuStates currentState = MenuStates.MainMenu;
    private Transform menuPositioner => transform.GetChild(1);
    private Vector2 targetArea = Vector2.zero; // default value, main menu area

    // ------------------------------------------------------------------------------- //
    // FUNCTION WRAPPERS ------------------------------------------------------------- //

    [ContextMenu("Main Menu")]
    public void MainMenu()
    {
        SetState(MenuStates.MainMenu);
    }

    [ContextMenu("Credits Selection")]
    public void CreditsSelection()
    {
        SetState(MenuStates.CreditsSelection);
    }

    [ContextMenu("Credits")]
    public void Credits()
    {
        SetState(MenuStates.Credits);
    }

    // ------------------------------------------------------------------------------- //

    // sets the target area based on the current state
    public void SetState(MenuStates newState)
    {
        currentState = newState;

        switch (currentState)
        {
            case MenuStates.MainMenu:
                targetArea = Vector2.zero;
                break;
            case MenuStates.CreditsSelection:
                targetArea = new Vector2(1280, 0);
                break;
            case MenuStates.Credits:
                targetArea = new Vector2(1280, 720);
                break;
        }
    }

    void Update()
    {
        float lerpFactor = Mathf.Clamp01(1 - Mathf.Pow(1 - transitionSpeed, Time.deltaTime));
        menuPositioner.localPosition = Vector2.Lerp(menuPositioner.localPosition, -targetArea, lerpFactor);
    }
}
