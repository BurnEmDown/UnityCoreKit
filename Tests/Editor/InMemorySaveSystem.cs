using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityCoreKit.Runtime.Core.Interfaces;

namespace UnityCoreKit.Tests.Editor
{
    /// <summary>
    /// An <see cref="ISaveSystem"/> that keeps JSON in memory. Data goes through JSON like in a real
    /// save, so loaded objects are never the same instances that were saved.
    /// </summary>
    internal sealed class InMemorySaveSystem : ISaveSystem
    {
        private readonly Dictionary<string, string> _slots = new();

        public int SaveCount { get; private set; }

        public void Save<T>(string slot, T data)
        {
            _slots[slot] = JsonConvert.SerializeObject(data);
            SaveCount++;
        }

        public T Load<T>(string slot, T defaultValue = default)
        {
            return _slots.TryGetValue(slot, out var json) ? JsonConvert.DeserializeObject<T>(json) : defaultValue;
        }

        public bool HasSave(string slot) => _slots.ContainsKey(slot);

        public Task SaveAsync<T>(string slot, T data)
        {
            Save(slot, data);
            return Task.CompletedTask;
        }

        public Task<T> LoadAsync<T>(string slot, T defaultValue = default) => Task.FromResult(Load(slot, defaultValue));

        public int GetVersion(string slot) => HasSave(slot) ? 1 : -1;

        public void Delete(string slot) => _slots.Remove(slot);

        public void DeleteAll() => _slots.Clear();

        public IEnumerable<string> GetAllSlots() => _slots.Keys;

        /// <summary>Stores raw JSON in a slot, to simulate data written by another version.</summary>
        public void SetRaw(string slot, string json) => _slots[slot] = json;

        public string GetRaw(string slot) => _slots.TryGetValue(slot, out var json) ? json : null;
    }
}
