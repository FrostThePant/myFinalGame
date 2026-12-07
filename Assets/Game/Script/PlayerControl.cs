using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControl : MonoBehaviour
{
    private InputSystem_Actions controls;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private bool facingRightByDefault = true;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Vector2 moveInput;
    
    public bool canMove = true;

    private void Awake()
    {
        controls = new InputSystem_Actions();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        controls.Enable();
    }

    private void OnDisable()
    {
        controls.Disable();
    }

    public void SetCanMove(bool value)
    {
        canMove = value;
        if (!canMove)
        {
            moveInput = Vector2.zero;
            if (animator != null) animator.SetBool("IsMoving", false);
        }
    }
    
    void Update()
    {
        if (!canMove)
        {
            if (animator != null) animator.SetBool("IsMoving", false);
            return;
        }

        moveInput = controls.Player.Move.ReadValue<Vector2>();
        bool isMoving = Mathf.Abs(moveInput.x) > 0.01f;

        if (animator != null)
        {
            animator.SetBool("IsMoving", isMoving);
        }

        if (spriteRenderer != null && isMoving)
        {
            spriteRenderer.flipX = moveInput.x > 0f ? !facingRightByDefault : facingRightByDefault;
        }

        Vector2 movement = new Vector2(moveInput.x, 0);
        transform.Translate(movement * moveSpeed * Time.deltaTime);
    }
}
