using UnityEngine;
using System.Collections;

public class MainMenuGoPlayer : MonoBehaviour
{
    private Player player;

    private void Start()
    {
        player = this.gameObject.GetComponent<Player>();
        StartCoroutine(InfiniteMovementLoop());
    }

    private IEnumerator InfiniteMovementLoop()
    {
        while (true)
        {
            for (int i = 0; i < 6; i++)
            {
                player.MoveForward();
                yield return new WaitUntil(() => !player.IsMoving);
            }

            for (int i = 0; i < 4; i++)
            {
                player.MoveRight();
                yield return new WaitUntil(() => !player.IsMoving);
            }

            for (int i = 0; i < 6; i++)
            {
                player.MoveBackward();
                yield return new WaitUntil(() => !player.IsMoving);
            }

            for (int i = 0; i < 4; i++)
            {
                player.MoveLeft();
                yield return new WaitUntil(() => !player.IsMoving);
            }
        }
    }
}
