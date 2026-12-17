using System;
using UnityEngine;

public class AimController : MonoBehaviour
{
    [SerializeField] private Animator animator;

    public void Shrink()
    {
        animator.Play("Base Layer." + nameof(Shrink), 0, 0f);
    }

    public void Expand()
    {
        animator.Play("Base Layer." + nameof(Expand), 0, 0f);
    }

    public void Active()
    {
        animator.Play("Base Layer." + nameof(Active), 0, 0f);
    }

    private void Update() {
        if(Input.GetKeyDown(KeyCode.Mouse0))
            Active();
    }
}
