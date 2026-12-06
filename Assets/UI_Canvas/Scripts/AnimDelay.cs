using UnityEngine;
using System.Collections;

public class AnimDelay : MonoBehaviour
{
    public Animator animator;
    public float tempoDeDelay;

    public bool inChild;

    void Start()
    {
        if(inChild)
        {
            animator = GetComponentInChildren<Animator>();
        }
        else
        {
            animator = GetComponent<Animator>();
        }
        
        Invoke(nameof(PlayAnim), tempoDeDelay);
    }

    void PlayAnim()
    {
        animator.SetTrigger("Play");
    }
}
