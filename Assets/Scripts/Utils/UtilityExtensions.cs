using System;
using System.Collections.Generic;

public static class UtilityExtensions
{
    public static void AddOrUpdate<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key, TValue value)
    {
        if (dictionary.ContainsKey(key))
        {
            dictionary[key] = value; // Update existing key
        }
        else
        {
            dictionary.Add(key, value); // Add new key
        }
    }

    // public static TValue TryGetValue<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key)
    // {
    //     if (dictionary.ContainsKey(key))
    //     {
    //         return dictionary[key];
    //     }
    //     else
    //     {
    //         return default;
    //     }
    // }

    // public static bool TryGetValue<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key, out TValue value)
    // {
    //     if (dictionary.ContainsKey(key))
    //     {
    //         value = dictionary[key];
    //         return true;
    //     }
    //     else
    //     {
    //         value = default;
    //         return false;
    //     }
    // }
}