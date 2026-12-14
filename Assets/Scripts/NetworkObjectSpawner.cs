using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class NetworkObjectSpawner : MonoBehaviour
{
    [Header("Objects")]
    [SerializeField] GameObject networkGameObject;
    [SerializeField] GameObject instantiatedGameObject;

    private void Awake()
    {
        
    }

    private void Start()
    {
        WorldObjectManager.instance.SpawnObject(this);
        gameObject.SetActive(false);
    }

    public void AttemptToSpawnObject()
    {
        if (networkGameObject != null)
        {
            instantiatedGameObject = Instantiate(networkGameObject);
            instantiatedGameObject.transform.position = transform.position;
            instantiatedGameObject.transform.rotation = transform.rotation;
            // "true" = DESTROY WITH SCENE, SO THIS OBJECT IS REMOVED WHEN WE LOAD ANOTHER SCENE INSTEAD OF STAYING AROUND IN IT
            instantiatedGameObject.GetComponent<NetworkObject>().Spawn(true);
        }
    }

}
