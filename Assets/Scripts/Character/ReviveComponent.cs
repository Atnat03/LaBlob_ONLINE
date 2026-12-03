using Bus;
using Unity.Netcode;
using UnityEngine;

public class ReviveComponent : NetworkBusListener
{
    public Vector2 LastCheckpointPos;
    public Vector2 revivePosOffset;

    [SerializeField] private Rigidbody2D _rb;
    
    [Header("Sound")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _audioClipsDeath;
    
    public override void OnNetworkSpawn()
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
        if (!IsOwner) return;
        
        if (other.CompareTag("Spike"))
        {
            transform.position = LastCheckpointPos;
            _rb.linearVelocity = Vector3.zero;

            ReplicateDeathSoundRpc();
        }
    }

    [Rpc(SendTo.Everyone)]
    private void ReplicateDeathSoundRpc()
    {
        _audioSource.PlayOneShot(_audioClipsDeath);
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void SendDeathInfoRpc(RpcParams param= default)
    {
        InvokeEvent(new OnPlayerDeathEvent());
    }
}
