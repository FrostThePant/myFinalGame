using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControl : MonoBehaviour
{
    private InputSystem_Actions controls;
    [SerializeField] private float moveSpeed = 2f;
    private Vector2 moveInput;
    
    public bool canMove = true;

    private void Awake()
    {
        controls = new InputSystem_Actions();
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
        }
    }
    
    void Update()
    {
        if (!canMove) return;

        moveInput = controls.Player.Move.ReadValue<Vector2>();
        Vector2 movement = new Vector2(moveInput.x, 0);
        transform.Translate(movement * moveSpeed * Time.deltaTime);
    }
}
