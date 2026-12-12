using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerSaveData : INetworkSerializable
{
    public int versionNum = 1;
    public Vector3 playerPos;
    public float health;
    public float hunger;
    public int difficulty;
    public bool inAdrenalineMode;
    public bool inSlowMode;
    public float adrenalineProgress;
    public float adrenalineCountdown;
    public bool inEther;
    public bool shardReady;
    public float shardProgress;
    public bool playerHasHome;
    public Vector3 playerHomePos;

    public Dictionary<int, int> playerInvTypes = new Dictionary<int, int>();
    public Dictionary<int, int> playerInvAmounts = new Dictionary<int, int>();
    public Dictionary<int, int> playerInvDurabilities = new Dictionary<int, int>();
    public Dictionary<int, int> playerInvAmmo = new Dictionary<int, int>();
    public Dictionary<int, int[]> playerInvContainedTypes = new Dictionary<int, int[]>();

    public int handItemType;
    public int handItemAmount;
    public int handItemUses;
    public int handItemAmmo;

    public int headItemType;
    public int headItemAmount;
    public int headItemUses;
    public int headItemAmmo;

    public int chestItemType;
    public int chestItemAmount;
    public int chestItemUses;
    public int chestItemAmmo;

    public int legsItemType;
    public int legsItemAmount;
    public int legsItemUses;
    public int legsItemAmmo;

    public int feetItemType;
    public int feetItemAmount;
    public int feetItemUses;
    public int feetItemAmmo;

    public MobSaveData mobRide;

    public virtual void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref playerPos);
        serializer.SerializeValue(ref health);
        serializer.SerializeValue(ref hunger);
        serializer.SerializeValue(ref difficulty);
        serializer.SerializeValue(ref inAdrenalineMode);
        serializer.SerializeValue(ref adrenalineProgress);
        serializer.SerializeValue(ref adrenalineCountdown);
        serializer.SerializeValue(ref inEther);
        serializer.SerializeValue(ref shardReady);
        serializer.SerializeValue(ref shardProgress);
        serializer.SerializeValue(ref playerHasHome);
        serializer.SerializeValue(ref playerHomePos);

        int typesCount = playerInvTypes.Count;
        int amountCount = playerInvAmounts.Count;
        int durabilityCount = playerInvDurabilities.Count;
        int ammoCount = playerInvAmmo.Count;
        serializer.SerializeValue(ref typesCount);
        serializer.SerializeValue(ref amountCount);
        serializer.SerializeValue(ref durabilityCount);
        serializer.SerializeValue(ref ammoCount);

        int containedCount = playerInvContainedTypes.Count;
        serializer.SerializeValue(ref containedCount);

        if (serializer.IsReader)
        {
            DeserializeIntIntDictionary(ref playerInvTypes, serializer, typesCount);
            DeserializeIntIntDictionary(ref playerInvAmounts, serializer, amountCount);
            DeserializeIntIntDictionary(ref playerInvDurabilities, serializer, durabilityCount);
            DeserializeIntIntDictionary(ref playerInvAmmo, serializer, ammoCount);

            DeserializeIntIntArrayDictionary(ref playerInvContainedTypes, serializer, containedCount);
        }
        else
        {
            SerializeIntIntDictionary(ref playerInvTypes, serializer);
            SerializeIntIntDictionary(ref playerInvAmounts, serializer);
            SerializeIntIntDictionary(ref playerInvDurabilities, serializer);
            SerializeIntIntDictionary(ref playerInvAmmo, serializer);

            SerializeIntIntArrayDictionary(ref playerInvContainedTypes, serializer);
        }

        serializer.SerializeValue(ref handItemType);
        serializer.SerializeValue(ref handItemAmount);
        serializer.SerializeValue(ref handItemUses);
        serializer.SerializeValue(ref handItemAmmo);

        serializer.SerializeValue(ref headItemType);
        serializer.SerializeValue(ref headItemAmount);
        serializer.SerializeValue(ref headItemUses);
        serializer.SerializeValue(ref headItemAmmo);

        serializer.SerializeValue(ref chestItemType);
        serializer.SerializeValue(ref chestItemAmount);
        serializer.SerializeValue(ref chestItemUses);
        serializer.SerializeValue(ref chestItemAmmo);

        serializer.SerializeValue(ref legsItemType);
        serializer.SerializeValue(ref legsItemAmount);
        serializer.SerializeValue(ref legsItemUses);
        serializer.SerializeValue(ref legsItemAmmo);

        serializer.SerializeValue(ref feetItemType);
        serializer.SerializeValue(ref feetItemAmount);
        serializer.SerializeValue(ref feetItemUses);
        serializer.SerializeValue(ref feetItemAmmo);

        bool hasMobRide = mobRide != null;
        serializer.SerializeValue(ref hasMobRide);

        if (hasMobRide)
        {
            serializer.SerializeNetworkSerializable(ref mobRide);
        }
    }

    private void DeserializeIntIntDictionary<T>(ref Dictionary<int, int> dictionary, BufferSerializer<T> serializer, int kvpCount) where T : IReaderWriter
    {
        dictionary = new Dictionary<int, int>();
        for (int i = 0; i < kvpCount; i++)
        {
            int key = -1;
            int value = -1;

            serializer.SerializeValue(ref key);
            serializer.SerializeValue(ref value);
            dictionary[key] = value;
        }
    }

    private void SerializeIntIntDictionary<T>(ref Dictionary<int, int> dictionary, BufferSerializer<T> serializer) where T : IReaderWriter
    {
        foreach (var kvp in dictionary)
        {
            int key = kvp.Key;
            int value = kvp.Value;
            serializer.SerializeValue(ref key);
            serializer.SerializeValue(ref value);
        }
    }

    private void DeserializeIntIntArrayDictionary<T>(ref Dictionary<int, int[]> dictionary, BufferSerializer<T> serializer, int kvpCount) where T : IReaderWriter
    {
        dictionary = new Dictionary<int, int[]>();
        for (int i = 0; i < kvpCount; i++)
        {
            int key = -1;
            int[] value = new int[0];

            serializer.SerializeValue(ref key);
            serializer.SerializeValue(ref value);
            dictionary[key] = value;
        }
    }

    private void SerializeIntIntArrayDictionary<T>(ref Dictionary<int, int[]> dictionary, BufferSerializer<T> serializer) where T : IReaderWriter
    {
        foreach (var kvp in dictionary)
        {
            int key = kvp.Key;
            int[] value = kvp.Value;
            serializer.SerializeValue(ref key);
            serializer.SerializeValue(ref value);
        }
    }
}
