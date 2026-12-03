using Bus;
using UnityEngine;
using UnityEngine.InputSystem;
using Cursor = UnityEngine.Cursor;
using Slider = UnityEngine.UI.Slider;

namespace Controller
{
    public class PlayerSettings : NetworkBusListener
    {
        private const string _soundPlayerPref = "Sound";
        
        private bool _isPaused = false;
        
        [SerializeField] private PlayerInput _playerInput;
        
        [Header("UI")]
        [SerializeField] private GameObject _pausePanel;
        
        [Header("Sound")]
        [SerializeField] private Slider _soundSlider;
        
        private void OnEnable()
        {
            _playerInput.actions["Pause"].performed += UpdatePausePanel;
            
            _soundSlider.value = PlayerPrefs.GetFloat(_soundPlayerPref, _soundSlider.value);
        }
        
        private void UpdatePausePanel(InputAction.CallbackContext obj)
        {
            if(!IsOwner) return;
            
            _isPaused = !_isPaused;
            
            _pausePanel.SetActive(_isPaused);
            
            Cursor.visible = _isPaused;
            Cursor.lockState = _isPaused ? CursorLockMode.None : CursorLockMode.Locked;
        }

        public void UpdateSlider()
        {
            if (!IsOwner) return;
            
            PlayerPrefs.SetFloat(_soundPlayerPref, _soundSlider.value);
            AudioListener.volume = _soundSlider.value;
        }
    }
}