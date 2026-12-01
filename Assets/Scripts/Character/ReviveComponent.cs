using Bus;
using Unity.Netcode;
using UnityEngine;

public class ReviveComponent : NetworkBusListener
{
    public Vector2 LastCheckpointPos;
    public Vector2 revivePosOffset;
    
    void Awake()
    {
        SetRevivePos(transform.position);
        ListenToEvent<OnPlayerDeathEvent>(OnDeathEvent);
    }
    
    
    public void SetRevivePos(Vector2 pos) => LastCheckpointPos = pos + revivePosOffset;

    private void OnDeathEvent(OnPlayerDeathEvent obj)
    {
        if (IsOwner)
        {
            transform.position = LastCheckpointPos;
        }
    }
    
    
    
    void OnTriggerEnter2D(Collider2D other)
    {
        
        if (!IsServer) return;
        Debug.Log("JEFERETOURNERMEBATTRE");
        if (other.CompareTag("Spike"))
        {
            if (other.TryGetComponent(out NetworkObject netPlayer))
            {
                SendDeathInfoRpc(RpcTarget.Single(netPlayer.OwnerClientId, RpcTargetUse.Temp));

            }
        }
    }


    [Rpc(SendTo.SpecifiedInParams)]
    void SendDeathInfoRpc(RpcParams param= default)
    {
        InvokeEvent(new OnPlayerDeathEvent());
    }
}
