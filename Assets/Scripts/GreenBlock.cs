using UnityEngine;

public class GreenBlock : MonoBehaviour
{
    public GameObject OrangeBlock;
    private int Password = 0;
    private OrangeBlock OrangeScript;

    private void Start()
    {
        OrangeScript = OrangeBlock.GetComponent<OrangeBlock>();
    }

    public void SetPassword(int Pas)
    {
        Password = Pas;
    }

    public bool Finished()
    {
        if (Password == OrangeScript.GetFirstParametr() + OrangeScript.GetLastParametr())
            return true;
        else 
            return false;
    }

    private void OnTriggerEnter(Collider other) 
    {
        Player pl = other.gameObject.GetComponent<Player>();
        if (pl != null) {
            pl.GreenScript = this.gameObject.GetComponent<GreenBlock>();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Player pl = other.gameObject.GetComponent<Player>();
        if (pl != null)
        {
            pl.GreenScript = null;
        }
    }
}
