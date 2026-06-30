using UnityEngine;

// 브레멘타격대 - 입력 → Direction 변환 후 보드로 전달.
// 입력 방식이 바뀌어도(터치/스와이프 등) 이 클래스만 고치면 된다.

public class InputRouter : MonoBehaviour
{
    [SerializeField] BoardView board;

    void Update()
    {
        if (board == null) return;

        if (Input.GetKeyDown(KeyCode.LeftArrow))       board.HandleMove(Direction.Left);
        else if (Input.GetKeyDown(KeyCode.RightArrow)) board.HandleMove(Direction.Right);
        else if (Input.GetKeyDown(KeyCode.UpArrow))    board.HandleMove(Direction.Up);
        else if (Input.GetKeyDown(KeyCode.DownArrow))  board.HandleMove(Direction.Down);
    }
}
