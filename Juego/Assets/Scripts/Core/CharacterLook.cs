using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public sealed class CharacterLook
    {
        public string Name; // the first name
        public string Surname, Alias; // version 68: null in older saves
        public bool Female;
        public Dictionary<string, int> Values = new Dictionary<string, int>(StringComparer.Ordinal);
        // Expresividad: the idle stance and the floor sit the player picked (IdleStances names; null = the first of each).
        public string IdleStance;
        public string SitStyle;

        public int Get(string id, int fallback = 0)
        {
            if (Values != null && !string.IsNullOrEmpty(id) && Values.TryGetValue(id, out int v))
                return v;
            return fallback;
        }

        public void Set(string id, int value)
        {
            if (string.IsNullOrEmpty(id)) return;
            Values ??= new Dictionary<string, int>(StringComparer.Ordinal);
            Values[id] = value;
        }
    }
}
