using Unity.Netcode;
using UnityEngine;

public class PortalScript : MonoBehaviour
{

    [SerializeField] private Transform portal2;
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (other.gameObject.GetComponent<NetworkBehaviour>().IsOwner)
            {
                other.transform.position =  portal2.position;
            }
        }
    }
}
