using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public Player Player;

    void OnMove(InputValue value)
    {
        if (Player == null || GameStageManager.Instance?.CurrentGameStage == GameStage.GameOver)
        {
            return;
        }

        var moveInput = value.Get<Vector2>();
        Player.Move(moveInput);
    }

    void OnRotate(InputValue value)
    {
        if (Player == null || GameStageManager.Instance?.CurrentGameStage == GameStage.GameOver)
        {
            return;
        }

        Player.Rotate(value.Get<float>());
    }
}
