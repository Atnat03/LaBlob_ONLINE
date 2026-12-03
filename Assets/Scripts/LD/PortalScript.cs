using MyPrint;
using Unity.Netcode;
using UnityEngine;

public class PortalScript : NetworkBehaviour
{
    [SerializeField] private Transform portal2;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer)
            return;
        
        if (!other.TryGetComponent(out PlayerController player))
            return;

        OnTeleportPlayerRpc(player.NetworkObject, portal2.position, RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
    }
    
    [Rpc(SendTo.SpecifiedInParams)]
    private void OnTeleportPlayerRpc(NetworkObjectReference playerReference, Vector3 destination, RpcParams rpcParams = default)
    {
        if (playerReference.TryGet(out NetworkObject player))
        {
            player.transform.position = destination;
        }
    }
}