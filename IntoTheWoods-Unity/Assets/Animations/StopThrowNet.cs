using UnityEngine;

public class StopThrowNet : StateMachineBehaviour {
    private static readonly int Throw = Animator.StringToHash("throwingNet");

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        animator.SetBool(Throw, false);
    }
}
