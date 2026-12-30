using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace IntoTheWoods {
    public class Buttons : MonoBehaviour {
        [FormerlySerializedAs("Haensel")]
        public GameObject haensel;
        [FormerlySerializedAs("Gretel")]
        public GameObject gretel;
        public AudioSource _audioSource;

        public void Play() {
            playSound();
            Debug.Log("Play");
            haensel.gameObject.SetActive(true);
            gretel.gameObject.SetActive(true);
        }

        public void Quit() {
            playSound();
            Application.Quit();
        }

        public void HaenselPlayer() {
            playSound();
            GameState.Instance.gretelChosen = false;
            LoadScene();
        }

        public void GretelPlayer() {
            playSound();
            GameState.Instance.gretelChosen = true;
            LoadScene();
        }

        private void LoadScene() {
            Debug.Log("Should load");
            SceneManager.LoadScene("MainScene");
        }

        private void playSound() {
            _audioSource.Play();
        }
    }
}
