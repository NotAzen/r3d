using UnityEngine;

public class healthyCode : MonoBehaviour
{
    public Transform lcp;
    public GameObject player;
    

    [SerializeField] private GameObject healthObj1;
    [SerializeField] private GameObject healthObj2;
    [SerializeField] private GameObject healthObj3;

    public int health = 3;

    void Start()
    {
        player = this.gameObject;
        
        
    }
    void Update()
    {
        if(health <= 0)
        {
            Destroy(this.gameObject);
          
        }
        if (health < 1)
        {
           
            Destroy(healthObj1);

        }
        if (health < 2)
        {
            
            Destroy(healthObj2);
        }
        if (health < 3)
        {
           
            Destroy(healthObj3);
        }
    }
    private void OnTriggerEnter2D(UnityEngine.Collider2D col)
    {
        if (col.gameObject.CompareTag("point"))
        {
            lcp.position = col.transform.position;
            Debug.Log("log");
        }
       
    }
public void OnCollisionEnter2D(Collision2D ol)
    {
       
        if (ol.gameObject.CompareTag("hazard"))
        {
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            health--;
            Debug.Log("log");
        }
    }
}
