using Bus;
using UnityEngine;

namespace GameManaging
{
    public class ButtonSound : MonoBusListener
    {
        [SerializeField] private AudioClip[] _audioClips;
        private AudioSource _audioSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
        }

        public void PlaySound()
        {
            _audioSource.PlayOneShot(_audioClips[Random.Range(0, _audioClips.Length)]);
        }
    }
}