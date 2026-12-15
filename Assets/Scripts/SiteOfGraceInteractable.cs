using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class SiteOfGraceInteractable : Interactable
{
    [Header("Site of Grace info")]
    [SerializeField] int siteOfGraceID;

    [Header("VFX")]
    [SerializeField] GameObject particles;

    [Header("Activated")]
    public NetworkVariable<bool> isActivated = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Interaction Text")]
    [SerializeField] string unactivatedInteractionText = "Restore Site of Grace";
    [SerializeField] string activatedInteractionText = "Rest";

    // TODO MAKE SITE OF GRACE WORK ON ALL CLIENTS - NOT JUST THE HOST
    protected override void Start()
    {
        base.Start();

        if (IsOwner)
        {
            if (WorldSaveGameManager.instance.currentCharacterData.siteOfGrace.ContainsKey(siteOfGraceID))
            {
                isActivated.Value = WorldSaveGameManager.instance.currentCharacterData.siteOfGrace[siteOfGraceID];
            }
            else
            {
                isActivated.Value = false;
            }
        }

        if(isActivated.Value)
        {
            interactableText = activatedInteractionText;
        } else
        {
            interactableText = unactivatedInteractionText;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // if we join when a site has been activated, we force the onchange function to run here upon joining
        if (!IsOwner)
        {
            OnIsActivatedChanged(false, isActivated.Value);
        }

        isActivated.OnValueChanged += OnIsActivatedChanged;
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        isActivated.OnValueChanged -= OnIsActivatedChanged;
    }

    // THE SITE OF GRACE IS OWNED BY THE SERVER, SO ONLY THE SERVER CAN CHANGE "isActivated". CLIENTS ASK THE SERVER TO DO IT
    // (WHEN THE HOST CALLS A SERVER RPC IT RUNS STRAIGHT AWAY ON THE HOST)
    [ServerRpc(RequireOwnership = false)]
    private void ActivateSiteOfGraceServerRpc()
    {
        isActivated.Value = true;
    }

    // ONLY THE SERVER CAN DESPAWN AND RESPAWN THE ENEMIES, SO A CLIENT RESTING HERE ASKS THE SERVER TO RESET THEM
    [ServerRpc(RequireOwnership = false)]
    private void ResetAllCharactersServerRpc()
    {
        WorldAIManager.instance.ResetAllCharacters();
    }

    private void RestoreSiteOfGrace(PlayerManager player)
    {

        ActivateSiteOfGraceServerRpc();

        // if our save file contains info on this site, we remove it and then add it as activated
        if (WorldSaveGameManager.instance.currentCharacterData.siteOfGrace.ContainsKey(siteOfGraceID) )
        {
            WorldSaveGameManager.instance.currentCharacterData.siteOfGrace.Remove(siteOfGraceID);
        }
        WorldSaveGameManager.instance.currentCharacterData.siteOfGrace.Add(siteOfGraceID, true);

        // WE RESPAWN HERE IF WE DIE
        player.SetRespawnPosition(player.transform.position);

        player.playerAnimatorManager.PlayerTargetActionAnimation("Active_Site_Of_Grace_01", true);
        // TODO hide weapon models

        PlayerUIManager.instance.playerUIPopUpManager.SendBossDefeatedPopUp("Site of Grace RESTORED");

        StartCoroutine(WaitForAnimationAndPopUpThenRestoreCollider());
    }

    private void RestAtSiteOfGrace(PlayerManager player)
    {
        Debug.Log("resting");
        interactableCollider.enabled = true;

        player.playerNetworkManager.currentHealth.Value = player.playerNetworkManager.maxHealth.Value;
        player.playerNetworkManager.currentStamina.Value = player.playerNetworkManager.maxStamina.Value;
        player.playerNetworkManager.currentMana.Value = player.playerNetworkManager.maxMana.Value;

        // WE RESPAWN HERE IF WE DIE
        player.SetRespawnPosition(player.transform.position);

        // AUTOSAVE WHEN RESTING, SO A CRASH OR QUIT NEVER LOSES MORE THAN WHAT HAPPENED SINCE OUR LAST REST
        WorldSaveGameManager.instance.SaveGame();

        // reset monsters, character location (done by the server, see ResetAllCharactersServerRpc)
        ResetAllCharactersServerRpc();
    }

    private IEnumerator WaitForAnimationAndPopUpThenRestoreCollider()
    {
        yield return new WaitForSeconds(2); // this should give enough time for animation to play
        interactableCollider.enabled = true;
    }

    private void OnIsActivatedChanged(bool oldStatus, bool newStatus)
    {
        if (isActivated.Value)
        {
            // PLAY FX HERE to light the fire
            particles.SetActive(true);
            interactableText = activatedInteractionText;
        } else
        {
            interactableText = unactivatedInteractionText;
        }


    }


    public override void Interact(PlayerManager player)
    {
        base.Interact(player);

        if(!isActivated.Value)
        {
            RestoreSiteOfGrace(player);
        } else
        {
            RestAtSiteOfGrace(player);
        }
    }
}
