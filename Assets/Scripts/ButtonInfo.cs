using UnityEngine;
using UnityEngine.UIElements;

public class ButtonInfo : MonoBehaviour
{
    public GameObject panel;

    public void setActivity()
    {
        panel.SetActive(!panel.activeSelf);
    }

    public void RestartLevel()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void GameMenu()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
}
