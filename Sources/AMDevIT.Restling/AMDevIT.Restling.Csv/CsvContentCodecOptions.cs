using CsvHelper;
using System.Globalization;

namespace AMDevIT.Restling.Csv
{
    /// <summary>CSV settings. Callbacks can replace the default options for each operation.</summary>
    public sealed class CsvContentCodecOptions
    {
        #region Properties

        public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;
        /// <summary>Gets the single ASCII character used to separate fields.</summary>
        public string Delimiter { get; init; } = ",";
        public bool HasHeaderRecord { get; init; } = true;

        /// <summary>Returns the options used for reading CSV. Must be safe for concurrent calls.</summary>
        public Func<CsvReaderOptions, CsvReaderOptions>? ConfigureReader { get; init; }

        /// <summary>Returns the options used for writing CSV. Must be safe for concurrent calls.</summary>
        public Func<CsvWriterOptions, CsvWriterOptions>? ConfigureWriter { get; init; }

        #endregion
    }
}
