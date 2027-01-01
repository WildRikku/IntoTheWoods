using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Vector2 = UnityEngine.Vector2;

// ReSharper disable Unity.PreferNonAllocApi

namespace IntoTheWoods.Characters {
    /// <summary>
    /// Human control on top of a <see cref="Walker"/>.
    /// </summary>
    public class PlayerController : MonoBehaviour, InputSystem_Actions.IPrimaryPlayerActions {
        // internal setup fields
        private Walker _walker;
        private Character _character;
        private Animator _animator;
        private @InputSystem_Actions _wrapper;

        private void Awake() {
            _wrapper ??= new();
        }

        private void OnEnable() {
            _wrapper.PrimaryPlayer.AddCallbacks(this);
            _wrapper.Enable();
        }

        private void Start() {
            // get components dynamically since PlayerController is instantiated at runtime
            _walker = GetComponent<Walker>();
            _character = GetComponent<Character>();
            _animator = GetComponentInChildren<Animator>();
        }

        private void OnDisable() {
            _wrapper.PrimaryPlayer.RemoveCallbacks(this);
            _wrapper.Disable();
        }

        public void OnMove(InputAction.CallbackContext context) {
            void WalkerOnTransfered() {
                _walker.Transfered -= WalkerOnTransfered;
                ProcessMoving(context);
            }

            if (GameState.Instance.menuActive || _character.IsBusy() || GameState.Instance.kidsAreDoomed) {
                // in settings menu, throwing, picking up, or game is over
                return;
            }

            if (context.started || context.performed) {
                if (_walker.IsBusy()) {
                    // transfering, wait
                    _walker.Transfered += WalkerOnTransfered;
                    return;
                }

                ProcessMoving(context);
            }
            else if (context.canceled) {
                if (_walker.IsBusy()) {
                    // KeyUp while still transfering
                    _walker.Transfered -= WalkerOnTransfered;
                }
                else {
                    _walker.StopWalking();
                }
            }
        }

        public void OnJump(InputAction.CallbackContext context) {
            if (context.started) {
                // rb2D.AddForceY(jumpForce, ForceMode2D.Impulse);
            }
        }

        public void OnChangeLane(InputAction.CallbackContext context) {
            if (!GameState.Instance.menuActive && !_walker.IsBusy() && !_character.IsBusy() && _walker.CanTransfer && context.started && !GameState.Instance.kidsAreDoomed) {
                // grab input
                Vector2 inputVector = DigitizeMovement(context.ReadValue<Vector2>());
                if (inputVector.y == 0) {
                    return;
                }

                _walker.ActivateTransfer(inputVector, true);
            }
        }

        public void OnUseNet(InputAction.CallbackContext context) {
            if (GameState.Instance.menuActive || _walker.IsTransfering || !context.performed || GameState.Instance.kidsAreDoomed) {
                return;
            }
            if (_character.inventory.hasAssembledNet) {
                _walker.StopWalking();
                _animator.SetBool(Character.ThrowingNet, true);

                RaycastHit2D hit = Physics2D.CircleCast(transform.position, 2.5f, Vector2.down, 0.5f, LayerMask.GetMask("Falcon"));
                if (!hit) {
                    Debug.Log("no hit");
                    return;
                }
                Falcon falcon = hit.collider.GetComponent<Falcon>();
                if (falcon == null) {
                    falcon = hit.collider.GetComponentInParent<Falcon>();
                }
                if (falcon != null) {
                    if (falcon.TryCapture()) {
                        Debug.Log("gotcha falcon");
                    }
                    else {
                        Debug.Log("capture attempt failed");
                    }
                }
                else {
                    Debug.Log("no falcon " + hit.collider.gameObject.name);
                }
            }
            else if (_character.inventory.hasNet) {
                // assemble net
                _character.inventory.TryAssembleNet();
            }
        }

        public void OnClick(InputAction.CallbackContext context) {
            if (GameState.Instance.menuActive || !GameState.Instance.gameOver || !context.performed) {
                return;
            }

            GoToMainMenu();
        }

        public void OnMenu(InputAction.CallbackContext context) {
            if (context.started) {
                GameState.Instance.menuActive = !GameState.Instance.menuActive;
                Time.timeScale = GameState.Instance.menuActive ? 0 : 1; // Pause actions
                GameState.Instance.UI.rootVisualElement.style.visibility = !GameState.Instance.menuActive ? Visibility.Visible : Visibility.Hidden;
                GameState.Instance.settings.SetActive(GameState.Instance.menuActive);
                if (GameState.Instance.gameOver) {
                    GoToMainMenu();
                }
            }
        }

        /// <summary>
        /// Our game does not support analogue movement, so sanitize values from joysticks.
        /// This also applies a deadzone. We can't use the deadzone processor from input system since that will check
        /// out of center movement - however, since we drop y input later, we need both directions to have a minimum
        /// displacement separately.
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        private Vector2 DigitizeMovement(Vector2 input) {
            float x = input.x > 0.4f ? 1 : input.x < -0.4f ? -1 : 0;
            float y = input.y > 0.4f ? 1 : input.y < -0.4f ? -1 : 0;
            return new(x, y);
        }

        private void ProcessMoving(InputAction.CallbackContext context) {
            // grab input
            Vector2 moveVector = DigitizeMovement(context.ReadValue<Vector2>());
            if (moveVector.x == 0) {
                return;
            }

            // remove y component in case a joystick was used.
            // This is relevant for distinguishing between player-controled movement and animated movement to background/foreground
            moveVector.y = 0;

            _walker.ActivateWalking(moveVector);
        }

        private void GoToMainMenu() {
            // return to main menu
            SceneManager.LoadScene("MainMenu");
        }
    }
}
