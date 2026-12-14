using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using System.Linq;

public class WorldAIManager : MonoBehaviour
{
    public static WorldAIManager instance;

    [Header("Characters")]
    [SerializeField] List<AICharacterSpawner> aiCharacterSpawners;
    [SerializeField] List<AICharacterManager> spawnedCharacters;

    [Header("Bosses")]
    [SerializeField] List<AIBossCharacterManager> spawnedBossCharacters;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SpawnCharacter(AICharacterSpawner aiCharacterSpawner)
    {
        if (NetworkManager.Singleton.IsServer)
        {
            aiCharacterSpawners.Add(aiCharacterSpawner);
            aiCharacterSpawner.AttemptToSpawnCharacter();
        }
    }

    public void AddCharacterToSpawnedCharactersList(AICharacterManager character)
    {
        if (spawnedCharacters.Contains(character))
        {
            return;
        }

        spawnedCharacters.Add(character);

        AIBossCharacterManager bossCharacter = character as AIBossCharacterManager;

        if(bossCharacter != null)
        {
            if (spawnedBossCharacters.Contains(bossCharacter))
            {
                return;
            }
            spawnedBossCharacters.Add(bossCharacter);
        }
    }

    public AIBossCharacterManager GetBossCharacterByID(int ID)
    {
        return spawnedBossCharacters.FirstOrDefault(boss => boss.bossID == ID);
    }

    void DespawnAllCharacters()
    {
        foreach (var character in spawnedCharacters)
        {
            // KILLED CHARACTERS ARE DESTROYED AFTER THEIR DEATH ANIMATION, SO THEIR ENTRY IS NULL. WE SKIP THEM
            // ("return" HERE STOPPED THE LOOP, SO LIVING CHARACTERS WERE NEVER DESPAWNED AND THEIR SPAWNER SPAWNED A DUPLICATE)
            if (character == null) continue;

            NetworkObject networkObject = character.GetComponent<NetworkObject>();

            if (networkObject.IsSpawned)
            {
                networkObject.Despawn();
            }
        }

        spawnedCharacters.Clear();
        // THE BOSSES WERE DESPAWNED ABOVE TOO. CLEAR THEM SO "GetBossCharacterByID" FINDS THE NEWLY SPAWNED BOSS, NOT THE OLD DESTROYED ONE
        spawnedBossCharacters.Clear();
    }

    //TODO 
    void DisableAllCharacters()
    {
        foreach (var character in spawnedCharacters)
        {
            if (character == null) return;
        }
    }

    public void ResetAllCharacters()
    {
        // ONLY THE SERVER CAN DESPAWN AND SPAWN NETWORK OBJECTS (A CLIENT RESTING AT A SITE OF GRACE GOT AN ERROR HERE)
        // TODO LET CLIENTS ASK THE SERVER TO RESET THE CHARACTERS WITH A SERVER RPC
        if (!NetworkManager.Singleton.IsServer) return;

        DespawnAllCharacters();

        foreach (var spawner in aiCharacterSpawners)
        {
            spawner.AttemptToSpawnCharacter();
        }
    }
}
