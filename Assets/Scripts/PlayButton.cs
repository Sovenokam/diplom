using UnityEngine;
using UnityEngine.UI;

public class PlayButton : MonoBehaviour
{
    public void OffInteractable()
    {
        Button but = this.gameObject.GetComponent<Button>();
        but.interactable = false;
    }
}
