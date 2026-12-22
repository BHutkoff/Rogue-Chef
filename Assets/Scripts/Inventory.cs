using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class IngredientData
{
    public Ingredient ingredient;
    [Min(1)] public int quantity;
}

public class Inventory : MonoBehaviour
{
    [SerializeField, Min(1)] int capacity = 60;
    [SerializeField] IngredientData[] startingItems = Array.Empty<IngredientData>();
    [SerializeField] Relic[] startingRelics = Array.Empty<Relic>();
    readonly List<Relic> relics = new List<Relic>();
    public IReadOnlyList<Relic> Relics => relics;
    public event Action RelicsChanged;
    readonly Dictionary<Ingredient, int> carried = new Dictionary<Ingredient, int>();
    readonly Dictionary<Ingredient, int> available = new Dictionary<Ingredient, int>();
    readonly Dictionary<Ingredient, int> keep = new Dictionary<Ingredient, int>();

    public int Capacity => capacity;
    public int Total => carried.Values.Sum();
    public bool Choosing => available.Count > 0;
    public IEnumerable<Ingredient> Items => carried.Keys;
    public IEnumerable<Ingredient> Options => available.Keys;
    public int SelectedTotal => keep.Values.Sum();
    public int Selected(Ingredient item) => keep.TryGetValue(item, out int n) ? n : 0;
    public int Offered(Ingredient item) => available[item] - Count(item);
    public int Count(Ingredient item) => carried.TryGetValue(item, out int n) ? n : 0;
    public bool HasIngredient(Ingredient item) => Count(item) > 0;
    public event Action Changed;

    void Awake()
    {
        foreach (var relic in startingRelics) CollectRelic(relic);
        Offer(startingItems);
    }

    public bool CollectRelic(Relic relic)
    {
        if (!relic || relics.Contains(relic)) return false;
        relics.Add(relic);
        RelicsChanged?.Invoke();
        return true;
    }

    // Submit a whole reward together. Never overwrite an unresolved exchange.
    public void Offer(IEnumerable<IngredientData> bundle)
    {
        if (Choosing) throw new InvalidOperationException("Resolve the current pack exchange first.");
        foreach (var entry in carried) available.Add(entry.Key, entry.Value);
        foreach (var entry in bundle)
        {
            if (entry == null || !entry.ingredient || entry.quantity <= 0) continue;
            available.TryGetValue(entry.ingredient, out int n);
            available[entry.ingredient] = n + entry.quantity;
        }
        bool fits = available.Values.Sum() <= capacity;
        foreach (var entry in fits ? available : carried) keep.Add(entry.Key, entry.Value);
        if (fits) Confirm();
        else Changed?.Invoke();
    }

    public void Adjust(Ingredient item, int step)
    {
        if (!available.ContainsKey(item)) return;
        int next = Selected(item) + step;
        if (next < 0 || next > available[item] || SelectedTotal + step > capacity) return;
        keep[item] = next;
    }

    public void Confirm()
    {
        if (!Choosing) return;
        carried.Clear();
        foreach (var entry in keep)
            if (entry.Value > 0) carried.Add(entry.Key, entry.Value);
        available.Clear();
        keep.Clear();
        Changed?.Invoke();
    }

    public bool Use(Ingredient item)
    {
        if (Choosing || !HasIngredient(item)) return false;
        if (--carried[item] == 0) carried.Remove(item);
        Changed?.Invoke();
        return true;
    }
}
