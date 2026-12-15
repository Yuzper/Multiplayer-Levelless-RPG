using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EventTriggerBossFight : MonoBehaviour
{

    [SerializeField] private int bossID;

    private void OnTriggerEnter(Collider other)
    {
        // ONLY A PLAYER STARTS THE FIGHT. ENEMIES WANDER AROUND NEAR THE ARENA, AND THEY WOKE THE BOSS WHEN ONE OF THEM WALKED IN
        if (other.GetComponentInParent<PlayerManager>() == null) return;

        AIBossCharacterManager boss = WorldAIManager.instance.GetBossCharacterByID(bossID);

        if (boss != null)
        {
            boss.WakeBoss();
        }
    }

}
