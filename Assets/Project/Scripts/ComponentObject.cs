using UnityEngine;

public class ComponentObject : MonoBehaviour
{
    [SerializeField] protected float componentHeight;
    [SerializeField] protected Terminal[] terminals;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    public void PlaceBetween(Terminal from, Terminal to) 
    {
        if((to.transform.position - from.transform.position).magnitude >= (terminals[0].transform.position - terminals[1].transform.position).magnitude)
        {
            Vector3 direction = to.transform.position - from.transform.position;
            Vector3 center = (to.transform.position + from.transform.position) / 2;
            center.y = componentHeight;

            Quaternion zAlignment = Quaternion.LookRotation(direction, Vector3.up);
            Quaternion xAlignment = zAlignment * Quaternion.Euler(0, -90, 0);

            this.transform.position = center;
            this.transform.rotation = xAlignment;

            // connect terminals bidrectional
            terminals[0].SetConnection(from);
            terminals[1].SetConnection(to);
            from.SetConnection(terminals[0]);
            to.SetConnection(terminals[1]);

            terminals[0].ConstructPin();
            terminals[1].ConstructPin();
        }else
        {
            Debug.LogWarning("Vertical Component placement has not been implemented yet");
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
