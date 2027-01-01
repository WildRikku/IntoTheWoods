using System;
using UnityEngine;

namespace IntoTheWoods {
    public class AnimatorSignal : MonoBehaviour {
        // TODO: unify these two
        public event Action AnimationEnded;
        public event Action<string> AnimationSignal;

        /// <summary>
        /// Throws <see cref="AnimationEnded"/> at the correct point in the animation.
        /// </summary>
        public void TriggerAnimationEndSignal() {
            AnimationEnded?.Invoke();
        }

        public void TriggerAnimationSignal(string arg) {
            AnimationSignal?.Invoke(arg);
        }
    }
}
