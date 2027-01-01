using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;

namespace IntoTheWoods.Characters {
    public class Gretel : Character, InputSystem_Actions.IGretelActions {
        // Cached property indices for animator for efficiency
        private static readonly int Pickup = Animator.StringToHash("pickup");
        private static readonly int PickupNet = Animator.StringToHash("pickupnet");

        // setup fields
        [SerializeField] private Animator animator;

        // internal setup fields
        private @InputSystem_Actions _wrapper;
        private CollectibleDetector _collectibleDetector;
        private AnimatorSignal _animatorSignal;

        // interactions
        private Dictionary<int, Collectible> _nearbyCollectibles;

        private void Awake() {
            _wrapper = new();
            _wrapper.Gretel.AddCallbacks(this);
            _wrapper.Enable();

            Assert.IsNotNull(animator);
            Assert.IsNotNull(inventory);

            _nearbyCollectibles = new();

            _collectibleDetector = GetComponentInChildren<CollectibleDetector>();
            _animatorSignal = GetComponentInChildren<AnimatorSignal>();
        }

        private void OnEnable() {
            if (_collectibleDetector != null) {
                _collectibleDetector.CollectibleDetected += OnCollectibleDetected;
                _collectibleDetector.CollectibleLost += OnCollectibleLost;
            }

            if (_animatorSignal != null) {
                _animatorSignal.AnimationEnded += OnAnimationEnded;
                _animatorSignal.AnimationSignal += OnAnimationSignal;
            }
        }

        private void OnDisable() {
            if (_collectibleDetector != null) {
                _collectibleDetector.CollectibleDetected -= OnCollectibleDetected;
                _collectibleDetector.CollectibleLost -= OnCollectibleLost;
            }

            if (_animatorSignal != null) {
                _animatorSignal.AnimationEnded -= OnAnimationEnded;
                _animatorSignal.AnimationSignal -= OnAnimationSignal;
            }
        }

        public void OnPickup(InputAction.CallbackContext context) {
            if (!GameState.Instance.menuActive && !walker.IsTransfering && _nearbyCollectibles.Count > 0 && context.performed && !GameState.Instance.kidsAreDoomed) {
                walker.StopWalking(true);
                // animation resets itself
                // animation also triggers the actual pickup via event
                foreach (Collectible collectible in _nearbyCollectibles.Values) {
                    animator.SetBool(collectible is NetCollectible ? PickupNet : Pickup, true);
                }
            }
        }

        private void OnCollectibleDetected(Collider2D obj) {
            Collectible c = obj.GetComponent<Collectible>();
            if (c != null) {
                _nearbyCollectibles.TryAdd(obj.gameObject.GetInstanceID(), c);
            }
        }

        private void OnCollectibleLost(Collider2D obj) {
            _nearbyCollectibles.Remove(obj.gameObject.GetInstanceID());
            // Debug.Log($"Bye {obj.gameObject.name}");
        }

        private void OnAnimationSignal(string obj) {
            // TODO: This works because only the animation end signals use this method
            // needs cleanup once the methods are unified
            walker.walkingBlocked = false;
        }

        private void OnAnimationEnded() {
            foreach ((int _, Collectible value) in _nearbyCollectibles) {
                value.PickUp();
                inventory.AddCollectible(value);
            }

            _nearbyCollectibles.Clear();
        }

        public override bool IsBusy() {
            return animator.GetBool(Pickup) || animator.GetBool(PickupNet) || animator.GetBool(ThrowingNet);
        }
    }
}
