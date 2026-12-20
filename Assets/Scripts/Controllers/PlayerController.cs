using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public Player Player;
    private bool _isGamepad = false;

    void OnMove(InputValue value)
    {
        if (Player == null)
        {
            return;
        }

        var moveInput = value.Get<Vector2>();
        Player.Move(moveInput);
    }

    void OnLook(InputValue value)
    {
        if (Player == null)
        {
            return;
        }

        if (_isGamepad)
            Player.LookTowards(value.Get<Vector2>());
    }

    void OnRotate(InputValue value)
    {
        if (Player == null)
        {
            return;
        }

        Player.Rotate(value.Get<float>());
    }

    void OnControlsChanged(PlayerInput playerInput)
    {
        _isGamepad = playerInput.currentControlScheme == "Gamepad";
        if (!_isGamepad && Player != null)
            Player.LookTowards(Vector2.zero);
    }
}
