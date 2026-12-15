using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ResetActionFlag : StateMachineBehaviour
{
    CharacterManager character;

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (character == null)
        {
            character = animator.GetComponent<CharacterManager>();
        }

        // THE UPPER BODY LAYER HAS ITS OWN EMPTY STATE, WHICH IT RETURNS TO AFTER SWAPPING WEAPONS OR CASTING A SPELL. IF AN ATTACK, ROLL OR JUMP STARTED
        // ON THE ACTION LAYER IN THE MEANTIME IT IS NOT OVER YET, SO LEAVE THE FLAGS ALONE. THE ACTION LAYER RESETS THEM WHEN IT RETURNS TO ITS OWN EMPTY STATE
        if (IsActionLayerBusy(animator, layerIndex)) return;

        // THIS IS CALLED WHEN THE ACTION ENDS, AND STATE RETURNS TO EMPTY.
        character.isPerformingAction = false;
        character.isDancing = false;
        character.characterAnimatorManager.applyRootMotion = false;
        character.characterLocomotionManager.canRotate = true;
        character.characterLocomotionManager.canMove = true;
        character.characterLocomotionManager.isRolling = false;
        character.characterLocomotionManager.isBackstepping = false;
        // IF WE STILL HOLD OUR GUARD UP (AFTER A BLOCKED HIT FOR EXAMPLE) WE KEEP FACING OUR CAMERA
        character.characterLocomotionManager.useMouseForRotation = character.characterNetworkManager.isBlocking.Value;
        character.characterCombatManager.DisableCanDoCombo();
        character.characterCombatManager.DisableCanDoRollingAttack();
        character.characterCombatManager.DisableCanDoBackstepAttack();
        character.characterSpellManager?.StopSpell();
        character.characterSpellManager?.RemoveHandVFX();

        // Reset damage colliders in player if they are interrupted in animation
        if (character.GetComponent<PlayerManager>() != null)
        {
            PlayerManager player = character.GetComponent<PlayerManager>();

            WeaponManager mainHandWeapon = player.playerEquipmentManager.get_mainHandWeaponManager();
            mainHandWeapon.meleeDamageCollider.DisableDamageCollider();

            WeaponManager offHandWeapon = player.playerEquipmentManager.get_offHandWeaponManager();
            offHandWeapon.meleeDamageCollider.DisableDamageCollider();
        }
        

        if (character.IsOwner)
        {
            character.characterNetworkManager.isJumping.Value = false;
            character.characterNetworkManager.isInvulnerable.Value = false;
            character.characterNetworkManager.isAttacking.Value = false;
        }
    }

    private bool IsActionLayerBusy(Animator animator, int layerIndex)
    {
        int actionLayerIndex = animator.GetLayerIndex("Action Override");

        // THIS ANIMATOR HAS NO ACTION LAYER, OR IT IS THE ACTION LAYER ITSELF THAT RETURNED TO EMPTY
        if (actionLayerIndex == -1 || actionLayerIndex == layerIndex) return false;

        AnimatorStateInfo actionState = animator.IsInTransition(actionLayerIndex)
            ? animator.GetNextAnimatorStateInfo(actionLayerIndex)
            : animator.GetCurrentAnimatorStateInfo(actionLayerIndex);

        return actionState.shortNameHash != Animator.StringToHash("Empty");
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    //override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
