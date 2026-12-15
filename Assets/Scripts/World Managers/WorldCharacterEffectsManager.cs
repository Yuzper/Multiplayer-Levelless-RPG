using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorldCharacterEffectsManager : MonoBehaviour
{
    public static WorldCharacterEffectsManager instance;

    [Header("VFX")]
    public GameObject bloodSplatterVFX;

    [Header("Damage")]
    public TakeDamageEffect takeDamageEffect;
    public TakeBlockedDamageEffect takeBlockedDamageEffect;

    [Header("Hit Strength")]
    [Tooltip("The poise damage of the hardest hit, which gives the longest hit stop and the strongest camera shake and rumble. A light attack does about 25, a heavy attack 50 and a charged attack 75 to 90")]
    [SerializeField] float poiseDamageOfHardestHit = 90;
    [Tooltip("How much stronger the camera shake and rumble are when we get hit, compared to when we hit someone else")]
    [SerializeField] float damageTakenShakeMultiplier = 1.5f;

    [Header("Hit Stop")]
    [Tooltip("How long the attacker and the target freeze when the weakest hit lands, in seconds. Set both times to 0 to turn hit stop off")]
    [SerializeField] float minimumHitStopTime = 0.05f;
    [Tooltip("How long they freeze when the hardest hit lands, in seconds")]
    [SerializeField] float maximumHitStopTime = 0.14f;

    [Header("Knockback")]
    [Tooltip("How far a hit that staggers the target pushes it back, in metres for each point of poise damage. Set to 0 to turn knockback off")]
    [SerializeField] float knockbackDistancePerPoiseDamage = 0.016f;
    [Tooltip("How much of that distance is left if the hit only makes the target flinch")]
    [SerializeField] float flinchKnockbackMultiplier = 0.5f;

    [SerializeField] List<InstantCharacterEffect> instantEffects;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        GenerateEffectIDs();
    }

    // POISE DAMAGE ALREADY GOES UP WITH STRONGER ATTACKS (SEE "GetAttackDamageModifier"), SO WE USE IT AS THE STRENGTH OF A HIT.
    // IT IS SENT WITH EVERY HIT TOO, SO EVERY MACHINE FREEZES FOR THE SAME TIME
    private float GetHitStrength(float poiseDamage)
    {
        return Mathf.Clamp01(poiseDamage / poiseDamageOfHardestHit);
    }

    public float GetHitStopTime(float poiseDamage)
    {
        return Mathf.Lerp(minimumHitStopTime, maximumHitStopTime, GetHitStrength(poiseDamage));
    }

    public float GetShakeStrength(float poiseDamage, bool isDamageTaken)
    {
        float strength = GetHitStrength(poiseDamage);

        return isDamageTaken ? strength * damageTakenShakeMultiplier : strength;
    }

    public float GetKnockbackDistance(float poiseDamage, bool isStaggered)
    {
        float distance = poiseDamage * knockbackDistancePerPoiseDamage;

        return isStaggered ? distance : distance * flinchKnockbackMultiplier;
    }

    private void GenerateEffectIDs()
    {
        for (int i = 0; i < instantEffects.Count; i++)
        {
            instantEffects[i].instantEffectID = i;
        }
    }
}


