using UnityEngine;

public class collectables : MonoBehaviour
{
    private PlayerMovement PM;
    public Locks Objname;

    void Awake()
    {
        PM = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerMovement>(); 
    }

    public void OnTriggerEnter2D(UnityEngine.Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PM.UnlockAbility(Objname);
            Destroy(this.gameObject, 0.2f);
        }
    }
}
