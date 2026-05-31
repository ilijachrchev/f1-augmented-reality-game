using UnityEngine;

public class character_Ctrl : MonoBehaviour
{
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();

        if (animator != null)
        {
            animator.speed = Random.Range(0.8f, 1.0f);
        }
    }

    void Update()
    {
        // Disabled keyboard input because this project uses Unity's new Input System.
        // The crowd can still use idle/default animations.
    }
}