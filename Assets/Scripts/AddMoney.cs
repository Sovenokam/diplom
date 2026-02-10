using UnityEngine;

public class AddMoney : MonoBehaviour
{
    public bool isPickUp = true;
    public bool isNotMiniGames = true;
    private Player pl;
    
    private void OnTriggerEnter(Collider other)
    {
        pl = other.gameObject.GetComponent<Player>();
        if (pl != null && isPickUp && isNotMiniGames)
        {
            pl.addMoney();
            Destroy(this.gameObject);
        }
    }

    public bool getIsPickUp()
    {
        return isPickUp;
    }

    public void pickUp()
    {
        if (isPickUp && !isNotMiniGames)
        {
            Destroy(this.gameObject);
        }
        else {
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }
}
