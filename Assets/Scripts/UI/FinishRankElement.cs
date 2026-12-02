using TMPro;
using UnityEngine;

namespace UI
{
    public class FinishRankElement : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _rankText;
        [SerializeField] private TextMeshProUGUI _timeText;
        [SerializeField] private TextMeshProUGUI _nameText;
        
        public void Setup(int rank, float time, string nom, string format = "F2")
        {
            _rankText.text = rank.ToString();
            _timeText.text = time.ToString(format);
            _nameText.text = nom;
        }
    }
}