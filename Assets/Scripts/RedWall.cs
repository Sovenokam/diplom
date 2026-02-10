using UnityEngine;

public class RedWall : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Player pl = other.gameObject.GetComponent<Player>();
        if (pl != null )
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
}
