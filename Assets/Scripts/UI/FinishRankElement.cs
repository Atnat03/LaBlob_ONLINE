using TMPro;
using UnityEngine;

namespace UI
{
    public class FinishRankElement : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _rankText;
        [SerializeField] private TextMeshProUGUI _timeText;
        [SerializeField] private TextMeshProUGUI _nameText;
        
        public void Setup(int rank, float time, string nom)
        {
            _rankText.text = rank.ToString();
            _timeText.text = time.ToString("F2");
            _nameText.text = nom;
        }
    }
}