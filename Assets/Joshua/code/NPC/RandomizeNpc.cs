using UnityEngine;

public class RandomizeNPC : MonoBehaviour
{
    [SerializeField] private RuntimeAnimatorController[] animatorControllers;
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();

        if (animatorControllers != null && animatorControllers.Length > 0)
        {
            int randomIndex = Random.Range(0, animatorControllers.Length);
            animator.runtimeAnimatorController = animatorControllers[randomIndex];
        }
    }
}