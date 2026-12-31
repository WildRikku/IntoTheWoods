using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UIElements;

namespace IntoTheWoods {
    public class Buttons : MonoBehaviour, InputSystem_Actions.IMenuActions {
        [FormerlySerializedAs("Haensel")]
        public GameObject haensel;
        [FormerlySerializedAs("Gretel")]
        public GameObject gretel;
        public AudioSource _audioSource;
        public GameObject settings;
        public GameObject firstElementSettings;
        public GameObject firstElementMainMenu;
        
        // internal setup fields
        private @InputSystem_Actions _wrapper;

        private void Awake() {
            _wrapper = new();
            _wrapper.Menu.AddCallbacks(this);
            _wrapper.Enable();
        }
        
        private void OnDisable() {
            _wrapper.Menu.RemoveCallbacks(this);
            _wrapper.Disable();
        }

        public void Play() {
            playSound();
            haensel.gameObject.SetActive(true);
            gretel.gameObject.SetActive(true);
        }

        public void Quit() {
            playSound();
            Application.Quit();
        }
        
        public void OnMenu(InputAction.CallbackContext context) {
            if (context.started) {
                settings.gameObject.SetActive(!settings.gameObject.activeSelf);
                if (settings.gameObject.activeSelf) {
                    EventSystem.current.SetSelectedGameObject(firstElementSettings);
                }
                else {
                    EventSystem.current.SetSelectedGameObject(firstElementMainMenu);
                }
            }
        }
        
        public void OpenSettings() {
            playSound();
            settings.gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(firstElementSettings);
        }

        public void BackToMenu() {
            playSound();
            settings.gameObject.SetActive(false);
            EventSystem.current.SetSelectedGameObject(firstElementMainMenu);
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
            SceneManager.LoadScene("MainScene");
        }

        private void playSound() {
            _audioSource.Play();
        }
    }
}
