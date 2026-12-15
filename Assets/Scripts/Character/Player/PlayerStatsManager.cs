using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStatsManager : CharacterStatsManager
{
    PlayerManager player;

    protected override void Awake()
    {
        base.Awake();

        player = GetComponent<PlayerManager>();
    }

    // MAX HEALTH, MANA AND STAMINA ARE WORKED OUT FROM OUR STATS IN PlayerManager (ON SPAWN AND WHEN LOADING A SAVE)
    // AND IN PlayerNetworkManager (WHEN A STAT CHANGES). A "Start" THAT CALCULATED THEM HERE AND THREW THE RESULTS AWAY WAS REMOVED

}
