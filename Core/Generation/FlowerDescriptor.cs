using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bomome.Bouquet.Generation
{
    public sealed class FlowerDescriptor
    {
        public string Id { get; }
        public IReadOnlyList<string> Tags { get; }
        public FlowerDescriptor(string id, params string[] tags)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Stable flower ID required.", nameof(id));
            Id = id;
            var copy = tags == null ? Array.Empty<string>() : (string[])tags.Clone();
            for (int i = 0; i < copy.Length; i++)
                if (string.IsNullOrWhiteSpace(copy[i])) throw new ArgumentException("Tags cannot be empty.", nameof(tags));
            Tags = new ReadOnlyCollection<string>(copy);
        }
    }
}
