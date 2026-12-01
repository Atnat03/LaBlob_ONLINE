using Bus;
using UnityEngine;

namespace Controller
{
    public class PlayerPersonalisation : NetworkBusListener
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _nonOwnerColor = Color.white;
        
        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
            {
                _spriteRenderer.color = _nonOwnerColor;
            }
            else
            {
                _spriteRenderer.sortingOrder = 1;
            }
        }
    }
}