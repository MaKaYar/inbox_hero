using System;

namespace InboxHero.Core
{
    public class DeterministicRng
    {
        private readonly Random _rng;

        public DeterministicRng(int seed) => _rng = new Random(seed);

        public int Next(int minInclusive, int maxExclusive) => _rng.Next(minInclusive, maxExclusive);

        public double NextDouble() => _rng.NextDouble();

        public T PickWeighted<T>(System.Collections.Generic.IReadOnlyList<T> items, System.Collections.Generic.IReadOnlyList<int> weights)
        {
            if (items.Count != weights.Count) throw new ArgumentException("items/weights size mismatch");
            int total = 0;
            for (int i = 0; i < weights.Count; i++) total += Math.Max(0, weights[i]);
            if (total <= 0) throw new ArgumentException("total weight <= 0");

            int roll = Next(0, total);
            int acc = 0;
            for (int i = 0; i < items.Count; i++)
            {
                acc += Math.Max(0, weights[i]);
                if (roll < acc) return items[i];
            }
            return items[^1];
        }
    }
}
