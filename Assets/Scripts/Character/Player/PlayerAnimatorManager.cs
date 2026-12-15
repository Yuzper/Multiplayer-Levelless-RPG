using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAnimatorManager : CharacterAnimatorManager
{
    PlayerManager player;

    protected override void Awake()
    {
        base.Awake();

        player = GetComponent<PlayerManager>();
    }

    private void OnAnimatorMove()
    {
        // ANOTHER PLAYER'S CHARACTER ALREADY FOLLOWS ITS NETWORK POSITION (SEE CharacterManager.Update). ADDING ROOT MOTION ON TOP MADE IT JITTER.
        // HAVING THIS METHOD STILL MATTERS: IT STOPS THE ANIMATOR FROM MOVING THE CHARACTER BY ITSELF
        if (!player.IsOwner) return;

        if (player.characterAnimatorManager.applyRootMotion)
        {
            Vector3 velocity = player.animator.deltaPosition;

            if (player.characterLocomotionManager.canMove)
            {
                // WE ARE FREE TO MOVE (WHILE JUMPING), SO PlayerLocomotionManager ALREADY MOVES US FORWARD. ONLY USE THE UP AND DOWN OF THE ANIMATION
                velocity.x = 0;
                velocity.z = 0;
            }
            else
            {
                player.playerLocomotionManager.RememberRootMotionVelocity(velocity);
            }

            player.characterController.Move(velocity);
            player.transform.rotation *= player.animator.deltaRotation;
        }
    }

}
