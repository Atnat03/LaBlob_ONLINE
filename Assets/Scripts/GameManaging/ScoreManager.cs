using System.Collections.Generic;
using Bus;
using Controller;
using MyPrint;
using Network;
using UI;
using Unity.Netcode;
using UnityEngine;

namespace GameManaging
{
    public struct AddPlayerScore_EVENT
    {
        public ulong PlayerId;
        public int Rank;
    }
    
    public class ScoreManager : NetworkBusListener
    {
        private Dictionary<ulong, PlayerRaceData> _playerDict = new Dictionary<ulong, PlayerRaceData>();

        private NetworkList<PlayerRaceData> _replicatedScoreList;
        [SerializeField] private int[] _scoreGainPerRank;
        
        [Header("UI")]
        [SerializeField] private FinishRankElement _uiElement;
        [SerializeField] private Transform _uiElementParent;
        private List<FinishRankElement> _spawnedUIElements = new();
        
        private void Awake()
        {
            _replicatedScoreList = new();
        }
        
        void AddNewPlayer(ulong playerId, string playerName)
        {
            _playerDict.Add(playerId, new PlayerRaceData
            {
                PlayerName = playerName, 
                Score = 0
            });
        }

        public override void OnNetworkSpawn()
        {
            ListenToEvent<OnPlayerSpawn_EVENT>(PlayerSpawn);
            ListenToEvent<AddPlayerScore_EVENT>(AddPlayerScore);

            _replicatedScoreList.OnListChanged += UpdateUIList;

            RefreshUI();
        }

        public override void OnNetworkDespawn()
        {
            _replicatedScoreList.OnListChanged -= UpdateUIList;
        }

        private void PlayerSpawn(OnPlayerSpawn_EVENT data)
        {
            if (!IsServer) return;
            
            if (NetworkManager.Singleton.ConnectedClients[data.PlayerId].PlayerObject.TryGetComponent(out PlayerPersonalisation player))
            {
                AddNewPlayer(data.PlayerId, player.PlayerName);
                
                ReplicateScoreList();
            }
        }
        
        private void AddPlayerScore(AddPlayerScore_EVENT data)
        {
            if (!IsServer) return;
            
            if(_playerDict.Count <= 0) return;
            
            if(!_playerDict.ContainsKey(data.PlayerId))
            {
                ABPrint.Print("Player is not is the score dictionary", ABColor.Red);
                return;
            }
            
            PlayerRaceData newData = _playerDict[data.PlayerId];

            int addingScore = 0;
            
            if (data.Rank >= _scoreGainPerRank.Length)
            {
                addingScore = 0;
            }
            else
            {
                addingScore = _scoreGainPerRank[data.Rank - 1];
            }
            
            newData.Score += addingScore;
            
            _playerDict[data.PlayerId] = newData;

            ReplicateScoreList();
        }

        private void ReplicateScoreList()
        {
            if (!IsServer) return;
            
            _replicatedScoreList.Clear();

            List<PlayerRaceData> sortedPlayers = new List<PlayerRaceData>(_playerDict.Values);

            sortedPlayers.Sort((a, b) => b.Score.CompareTo(a.Score));

            foreach (PlayerRaceData player in sortedPlayers)
            {
                _replicatedScoreList.Add(player);
            }
        }
        
        private void UpdateUIList(NetworkListEvent<PlayerRaceData> changeEvent)
        {
            RefreshUI();
        }

        private void RefreshUI()
        {
            int playerCount = _replicatedScoreList.Count;

            while (_spawnedUIElements.Count < playerCount)
            {
                FinishRankElement element = Instantiate(_uiElement, _uiElementParent);
                _spawnedUIElements.Add(element);
            }

            while (_spawnedUIElements.Count > playerCount)
            {
                int lastIndex = _spawnedUIElements.Count - 1;

                Destroy(_spawnedUIElements[lastIndex].gameObject);

                _spawnedUIElements.RemoveAt(lastIndex);
            }

            for (int i = 0; i < playerCount; i++)
            {
                PlayerRaceData player = _replicatedScoreList[i];

                _spawnedUIElements[i].Setup(i + 1, player.Score, player.PlayerName.ToString(), "F0");
            }
        }
    }
}