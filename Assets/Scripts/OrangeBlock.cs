using UnityEngine;

public class OrangeBlock : MonoBehaviour
{
    public int FirstParametr;
    public int LastParametr;

    public int GetFirstParametr()
    {
        return FirstParametr;
    }

    public int GetLastParametr()
    {
        return LastParametr;
    }

    private void OnTriggerEnter(Collider other) 
    {
        Player pl = other.gameObject.GetComponent<Player>();
        if (pl != null){
            pl.OrangeScript = this.gameObject.GetComponent<OrangeBlock>();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Player pl = other.gameObject.GetComponent<Player>();
        if (pl != null)
        {
            pl.OrangeScript = null;
        }
    }
}
