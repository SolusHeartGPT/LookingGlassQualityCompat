// ----------------------------------------------------------------------------------------------------
// Hides quality lines that come out as 0 (HideZeroLines).
// ----------------------------------------------------------------------------------------------------
// Nothing here depends on Quality's numbers.
// ----------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LookingGlassQualityCompat
{
    /// <summary>Removes quality lines whose value came out as 0 from a finished tooltip.</summary>
    internal static class TooltipCleanup
    {
        private const string Diamond = "<sprite name=\"Quality\">";
        private static readonly Regex Tags = new Regex("<[^>]*>");
        private static readonly Regex ZeroValue = new Regex(@":\s*-?0([.,]0+)?[^0-9]*$");

        public static string HideZeroLines(string text)
        {
            string header = QualitySecondaryStats.SecondaryHeaderLabel;
            if (string.IsNullOrEmpty(text) || !text.Contains(header))
                return text;

            var kept = new List<string>();
            int headerAt = -1;       // index in kept of the current block's header
            int shown = 0;           // lines kept under that header
            foreach (string line in text.Split('\n'))
            {
                if (line.Contains(header))
                {
                    DropEmptyHeader(kept, headerAt, shown);
                    headerAt = kept.Count;
                    shown = 0;
                }
                else if (headerAt >= 0 && line.Contains(Diamond))
                {
                    if (ZeroValue.IsMatch(Tags.Replace(line, "")))
                    {
                        // The last line also closes LookingGlass's size tag.
                        if (line.Contains("</size>") && kept.Count > 0)
                            kept[kept.Count - 1] += "</size>";
                        continue;
                    }
                    shown++;
                }
                kept.Add(line);
            }
            DropEmptyHeader(kept, headerAt, shown);
            return string.Join("\n", kept.ToArray());
        }

        private static void DropEmptyHeader(List<string> kept, int headerAt, int shown)
        {
            if (headerAt < 0 || shown > 0)
                return;
            bool closes = kept[headerAt].Contains("</size>");
            kept.RemoveAt(headerAt);
            if (closes && kept.Count > 0)
                kept[kept.Count - 1] += "</size>";
        }
    }
}
