using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // A long list of lines laid out in columns no taller than the screen allows.
    public static class TextColumns
    {
        /// <summary>Fills each column with whole lines up to maxHeight; the last one allowed takes whatever is left.</summary>
        public static List<string> Split(string text, float maxHeight, int maxColumns, Func<string, float> height)
        {
            var columns = new List<string>();
            string column = null;
            foreach (string line in (text ?? "").Split('\n'))
            {
                string longer = column == null ? line : column + "\n" + line;
                if (column != null && columns.Count + 1 < maxColumns && height(longer) > maxHeight)
                {
                    columns.Add(column);
                    longer = line;
                }
                column = longer;
            }
            columns.Add(column);
            return columns;
        }
    }
}
