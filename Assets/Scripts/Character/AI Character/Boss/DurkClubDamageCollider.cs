using System.Collections;
using System.Collections.Generic;
using UnityEngine;


    public class DurkClubDamageCollider : DamageCollider
    {
        protected override void Awake()
        {
            base.Awake();

            damageCollider = GetComponent<Collider>();

            //  DURK, WHO THIS CLUB BELONGS TO (USUALLY ALREADY SET IN THE PREFAB)
            if (characterCausingDamage == null)
            {
                characterCausingDamage = GetComponentInParent<AIBossCharacterManager>();
            }
        }

        //  DURK'S HITS GO THROUGH THE SERVER (SEE "DamageTarget" IN DamageCollider)
        protected override bool SendsDamageThroughServer()
        {
            return true;
        }

        //  OPTION 01 (THE DEFAULT IN DamageCollider):
        //  THE A.I's OWNER SENDS THE HIT, SO DAMAGE IS APPLIED IF THE A.I HITS ITS TARGET ON THE HOSTS SIDE REGARDLESS OF HOW IT LOOKS ON ANY OTHER CLIENTS SIDE

        //  OPTION 02 (USED HERE):
        //  THE TARGET'S OWNER SENDS THE HIT, SO DAMAGE IS APPLIED IF THE A.I HITS ITS TARGET ON THE CONNECTED CHARACTERS SIDE REGARDLESS OF HOW IT LOOKS ON ANY OTHER CLIENTS SIDE
        protected override bool IsThisMachineSendingTheHit(CharacterManager damageTarget)
        {
            return damageTarget.IsOwner;
        }

}