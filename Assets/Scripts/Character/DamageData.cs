using Unity.Netcode;
using UnityEngine;

// EVERYTHING THE SERVER TELLS EVERY MACHINE ABOUT ONE HIT, PACKED INTO ONE VALUE INSTEAD OF A LONG LIST OF FLOATS.
// TO SEND SOMETHING NEW WITH A HIT, ADD A FIELD HERE AND SERIALIZE IT BELOW (THE HOST AND THE CLIENTS MUST RUN THE SAME BUILD)
public struct DamageData : INetworkSerializable
{
    public float physicalDamage;
    public float magicDamage;
    public float fireDamage;
    public float lightningDamage;
    public float holyDamage;
    public float poiseDamage;
    public float angleHitFrom;
    public Vector3 contactPoint;
    public ulong sendingClientID; // THE MACHINE THAT SAW THE HIT. IT ALREADY PLAYED THE HIT STOP, CAMERA SHAKE AND RUMBLE, WITHOUT WAITING FOR THE SERVER

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref physicalDamage);
        serializer.SerializeValue(ref magicDamage);
        serializer.SerializeValue(ref fireDamage);
        serializer.SerializeValue(ref lightningDamage);
        serializer.SerializeValue(ref holyDamage);
        serializer.SerializeValue(ref poiseDamage);
        serializer.SerializeValue(ref angleHitFrom);
        serializer.SerializeValue(ref contactPoint);
        serializer.SerializeValue(ref sendingClientID);
    }
}
