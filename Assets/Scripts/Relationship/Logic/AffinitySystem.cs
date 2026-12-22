using System;
using Rantau.Core;

namespace Rantau.Relationship
{
    public static class AffinitySystem
    {
        public const int Min = -100, Max = 100;

        public static int Get(GameState state, string npcId) =>
            state.affinity.TryGetValue(npcId, out var v) ? v : 0;

        public static void Change(GameState state, string npcId, int delta) =>
            state.affinity[npcId] = Math.Max(Min, Math.Min(Max, Get(state, npcId) + delta));
    }
}
