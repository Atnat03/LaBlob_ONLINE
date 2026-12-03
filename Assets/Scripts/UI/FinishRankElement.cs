using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class FinishRankElement : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _rankText;
        [SerializeField] private TextMeshProUGUI _timeText;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private Image _rankBG;
        [SerializeField] private Color[] _rankColors;
        
        public void Setup(int rank, float time, string nom, string format = "F2")
        {
            _rankText.text = rank.ToString();
            _timeText.text = time.ToString(format);
            _nameText.text = nom;

            if (rank > 3)
            {
                _rankBG.color = _rankColors[3];
            }
            else
            {
                _rankBG.color = _rankColors[rank-1];
            }
        }
    }
}