using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class MobSaveData : INetworkSerializable
{
    public MobSaveData()
    {

    }

    public MobSaveData(string mobType, Vector3 mobLocation, float currentHealth, bool isRidable, string saddle, bool isEtherTarget)
    {
        this.mobType = mobType;
        this.mobLocation = mobLocation;
        this.currentHealth = currentHealth;
        this.isRidable = isRidable;
        this.saddle = saddle;
        this.isEtherTarget = isEtherTarget;
    }

    public string mobType = string.Empty;
    public Vector3 mobLocation;
    public float currentHealth;

    public bool isRidable;
    public string saddle = string.Empty;
    public bool isEtherTarget;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref mobType);
        serializer.SerializeValue(ref mobLocation);
        serializer.SerializeValue(ref currentHealth);
        serializer.SerializeValue(ref isRidable);
        serializer.SerializeValue(ref saddle);
        serializer.SerializeValue(ref isEtherTarget);
    }
}
