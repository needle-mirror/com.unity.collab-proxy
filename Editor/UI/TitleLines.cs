using System;
using System.Collections.Generic;

namespace Unity.PlasticSCM.Editor.UI
{
    internal static class TitleLines
    {
        internal static List<string> Split(
            string title,
            float firstLineWidth,
            float fullWidth,
            int maxLines,
            Func<string, float> measureWidth)
        {
            List<string> result = new List<string>();

            int firstLineLength = GetLineLength(title, 0, firstLineWidth, measureWidth);
            result.Add(title.Substring(0, firstLineLength));

            int restMaxLines = Math.Max(1, maxLines - 1);
            int start = firstLineLength;

            while (start < title.Length)
            {
                if (result.Count == restMaxLines)
                {
                    result.Add(Ellipsize(title.Substring(start), fullWidth, measureWidth));
                    break;
                }

                int lineLength = GetLineLength(title, start, fullWidth, measureWidth);
                result.Add(title.Substring(start, lineLength));
                start += lineLength;
            }

            return result;
        }

        static int GetLineLength(
            string text, int start, float width, Func<string, float> measureWidth)
        {
            string remainingText = text.Substring(start);

            if (measureWidth(remainingText) <= width)
                return remainingText.Length;

            int fittingLength = GetFittingLength(remainingText, width, measureWidth);

            if (fittingLength == remainingText.Length)
                return fittingLength;

            if (remainingText[fittingLength] == ' ')
                return fittingLength + 1;

            for (int i = fittingLength - 1; i > 0; i--)
            {
                if (IsBreakOpportunityAfter(remainingText[i]))
                    return i + 1;
            }

            return fittingLength;
        }

        static int GetFittingLength(
            string text, float width, Func<string, float> measureWidth)
        {
            int low = 1;
            int high = text.Length;

            while (low < high)
            {
                int middle = (low + high + 1) / 2;

                if (measureWidth(text.Substring(0, middle)) <= width)
                    low = middle;
                else
                    high = middle - 1;
            }

            return low;
        }

        static string Ellipsize(string text, float width, Func<string, float> measureWidth)
        {
            if (measureWidth(text) <= width)
                return text;

            int low = 0;
            int high = text.Length;

            while (low < high)
            {
                int middle = (low + high + 1) / 2;

                if (measureWidth(text.Substring(0, middle) + ELLIPSIS) <= width)
                    low = middle;
                else
                    high = middle - 1;
            }

            return text.Substring(0, low) + ELLIPSIS;
        }

        static bool IsBreakOpportunityAfter(char character)
        {
            return character == ' ' || character == '/' || character == '-';
        }

        const string ELLIPSIS = "\u2026";
    }
}
