using System;
using Bus;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GameManaging
{
    [Serializable]
    public struct LD
    {
        public GameObject LDPrefab;
        public Transform LDParent;
    }
    
    public class LDSpawner : NetworkBusListener
    {
        [SerializeField] private LD[] _ldList;
        [SerializeField] private GameManager _gameManager;
        private NetworkObject _currentLD;
        
        private void OnEnable()
        {
            _gameManager.OnLoadNewLD += LoadLD;
        }

        private void LoadLD()
        {
            if (!IsServer) return;

            int number = Random.Range(0, _ldList.Length);
            
            if (_currentLD != null)
            {
                _currentLD.Despawn();
                _currentLD = null;
            }
            
            LD ld = _ldList[number];
            
            _currentLD = Instantiate(ld.LDPrefab, ld.LDParent).GetComponent<NetworkObject>();
            _currentLD.Spawn();

            _currentLD.GetComponentInChildren<FinishLine>().SetGameManager(_gameManager);
        }
    }
}