using MyPrint;
using Unity.Netcode;
using UnityEngine;

public class PortalScript : NetworkBehaviour
{
    [SerializeField] private Transform portal2;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerController player))
            return;
        
        player.transform.position = portal2.position;
    }
}