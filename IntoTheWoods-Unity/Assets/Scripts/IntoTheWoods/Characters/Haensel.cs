using System;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;

namespace IntoTheWoods.Characters {
    public class Haensel : Character, InputSystem_Actions.IHaenselActions {
        // Cached property indices for animator for efficiency
        private static readonly int ThrowingBread = Animator.StringToHash("throwingBread");

        // setup fields
        [SerializeField] private Animator animator;

        // internal setup fields
        private @InputSystem_Actions _wrapper;
        private AnimatorSignal _animatorSignal;

        private void Awake() {
            _wrapper = new();
            _wrapper.Haensel.AddCallbacks(this);
            _wrapper.Enable();

            _animatorSignal = GetComponentInChildren<AnimatorSignal>();

            Assert.IsNotNull(animator);
        }

        private void OnEnable() {
            if (_animatorSignal != null) {
                _animatorSignal.AnimationSignal += OnAnimationSignal;
            }
        }

        private void OnDisable() {
            if (_animatorSignal != null) {
                _animatorSignal.AnimationSignal -= OnAnimationSignal;
            }
        }

        public void OnThrowBread(InputAction.CallbackContext context) {
            // note that the order matters because TryGetBread() will reduce bread count
            if (!GameState.Instance.menuActive && !walker.IsTransfering && context.performed && !GameState.Instance.kidsAreDoomed && inventory.TryGetBread()) {
                walker.StopWalking(true);
                animator.SetBool(ThrowingBread, true); // will reset itself
            }
        }

        private void OnAnimationSignal(string obj) {
            walker.walkingBlocked = false;
        }

        public override bool IsBusy() {
            return animator.GetBool(ThrowingBread) || animator.GetBool(ThrowingNet);
        }
    }
}
