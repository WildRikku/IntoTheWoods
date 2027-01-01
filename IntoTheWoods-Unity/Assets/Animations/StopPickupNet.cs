using UnityEngine;

public class StopPickupNet : StateMachineBehaviour {
    private static readonly int PickupNet = Animator.StringToHash("pickupnet");

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        animator.SetBool(PickupNet, false);
    }
}
