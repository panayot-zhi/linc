using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace linc.E2ETests.Utility
{
    /// <summary>
    /// The text of a PDF, to check what a generated document really says.
    /// </summary>
    public static class PdfText
    {
        private static readonly Regex WhiteSpace = new(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// All pages as one text without white space: a PDF has no reliable spaces at line and page breaks.
        /// Compare it with <see cref="Compact"/> texts.
        /// </summary>
        public static string ReadCompact(byte[] content)
        {
            using var document = PdfDocument.Open(content);
            return Compact(string.Concat(document.GetPages().Select(x => x.Text)));
        }

        public static string Compact(string text) => WhiteSpace.Replace(text, string.Empty);
    }
}
