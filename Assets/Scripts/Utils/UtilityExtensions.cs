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
}