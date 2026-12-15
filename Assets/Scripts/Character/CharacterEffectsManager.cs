using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterEffectsManager : MonoBehaviour
{
    CharacterManager character;

    [Header("VFX")]
    [SerializeField] GameObject bloodSplatterVFX;

    public virtual void Awake()
    {
        character = GetComponent<CharacterManager>();
    }

    public virtual void ProcessInstantEffect(InstantCharacterEffect effect)
    {
        effect.ProcessEffect(character);
    }

    // EVERYTHING THAT MAKES A HIT WITH A WEAPON (OR AN ENEMY'S FIST) FEEL HEAVY, EXCEPT THE KNOCKBACK. CALL THIS ONCE ON EVERY MACHINE
    public void PlayImpact(CharacterManager characterCausingDamage, float poiseDamage, bool isBlocked)
    {
        PlayHitStop(characterCausingDamage, poiseDamage);
        PlayShakeAndRumble(characterCausingDamage, poiseDamage, isBlocked);
    }

    // SHAKES THE CAMERA AND CONTROLLER OF THE PLAYER ON THIS MACHINE, BUT ONLY IF THEY GOT HIT OR HIT SOMEONE. OTHER PLAYERS' FIGHTS DO NOT SHAKE OUR CAMERA.
    // WE DO NOT USE "IsOwner" HERE, BECAUSE THE HOST ALSO OWNS EVERY ENEMY
    public void PlayShakeAndRumble(CharacterManager characterCausingDamage, float poiseDamage, bool isBlocked)
    {
        PlayerManager localPlayer = PlayerCamera.instance.player;

        if (localPlayer == null) return;
        if (localPlayer != character && localPlayer != characterCausingDamage) return;

        // GETTING HIT SHAKES HARDER THAN HITTING SOMEONE, UNLESS WE BLOCKED IT
        bool isDamageTaken = localPlayer == character && !isBlocked;
        float strength = WorldCharacterEffectsManager.instance.GetShakeStrength(poiseDamage, isDamageTaken);

        PlayerCamera.instance.Shake(strength);
        PlayerInputManager.instance.Rumble(strength);
    }

    // FREEZES US AND WHOEVER HIT US FOR A MOMENT. THE HARDER THE HIT, THE LONGER THE FREEZE
    private void PlayHitStop(CharacterManager characterCausingDamage, float poiseDamage)
    {
        float hitStopTime = WorldCharacterEffectsManager.instance.GetHitStopTime(poiseDamage);

        character.characterAnimatorManager.StartHitStop(hitStopTime);

        if (characterCausingDamage != null)
        {
            characterCausingDamage.characterAnimatorManager.StartHitStop(hitStopTime);
        }
    }

    // PUSHES US AWAY FROM WHOEVER HIT US
    public void PlayKnockback(CharacterManager characterCausingDamage, float poiseDamage, bool isStaggered)
    {
        if (characterCausingDamage == null) return;

        Vector3 direction = character.transform.position - characterCausingDamage.transform.position;
        float distance = WorldCharacterEffectsManager.instance.GetKnockbackDistance(poiseDamage, isStaggered);

        character.characterLocomotionManager.StartKnockback(direction, distance);
    }

    public void PlayBloodSplatterVFX(Vector3 contactPoint)
    {
        // IF WE MANUALLY HAVE PLACED A BLOOD SPLATTER VFX ON THIS MDEL, PLAY ITS VERSION.
        if (bloodSplatterVFX != null)
        {
            GameObject bloodSplatter = Instantiate(bloodSplatterVFX, contactPoint, Quaternion.identity);
        }
        // ELSE, USE THE GENERIC (DEFAULT VERSION) WE HAVE ELSEWHERE
        else
        {
            GameObject bloodSplatter = Instantiate(WorldCharacterEffectsManager.instance.bloodSplatterVFX, contactPoint, Quaternion.identity);
        }
    }

}
