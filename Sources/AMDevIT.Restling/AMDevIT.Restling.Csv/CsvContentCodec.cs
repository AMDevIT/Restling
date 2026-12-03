using AMDevIT.Restling.Core.Codecs;
using CsvHelper;
using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Reflection;

namespace AMDevIT.Restling.Csv
{
    /// <summary>Optional buffered CSV codec for arrays, lists and standard collection interfaces.</summary>
    public sealed class CsvContentCodec : IContentCodec
    {
        #region Fields

        private static readonly ConcurrentDictionary<Type, Func<CsvReader, bool, object>> readers = new();
        private static readonly ConcurrentDictionary<Type, Action<CsvWriter, IEnumerable>> writers = new();
        private readonly CsvContentCodecOptions options;
        private readonly CultureInfo culture;
        private readonly char separator;

        #endregion

        #region Properties

        /// <inheritdoc />
        public bool IsBinary => false;

        #endregion

        #region .ctor

        /// <summary>Creates a CSV codec using invariant culture, comma separation and headers by default.</summary>
        public CsvContentCodec(CsvContentCodecOptions? options = null)
        {
            this.options = options ?? new CsvContentCodecOptions();
            ArgumentNullException.ThrowIfNull(this.options.Culture);
            if (this.options.Delimiter is not { Length: 1 } || !char.IsAscii(this.options.Delimiter[0]))
                throw new ArgumentException("The CSV delimiter must be a single ASCII character.", nameof(options));

            this.culture = CultureInfo.ReadOnly((CultureInfo)this.options.Culture.Clone());
            this.separator = this.options.Delimiter[0];
        }

        #endregion

        #region Methods

        /// <inheritdoc />
        public bool CanRead(string? mediaType)
        {
            return string.Equals(mediaType, "text/csv", StringComparison.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public bool CanWrite(string? mediaType) => this.CanRead(mediaType);

        /// <inheritdoc />
        public T? Deserialize<T>(byte[] content, MediaTypeHeaderValue? contentType, ContentCodecContext context)
        {
            Type targetType = typeof(T);
            Type recordType = GetRecordType(targetType);
            string text = context.DecodeText(content, contentType).TrimStart('\uFEFF');
            CsvReaderOptions readerOptions = new()
            {
                Separator = this.separator,
                HasHeader = this.options.HasHeaderRecord,
                FormatProvider = this.culture,
                IncludeValuesInExceptions = false,
                MalformedData = CsvMalformedDataHandling.Throw,
                MissingField = CsvMissingFieldHandling.Throw
            };

            using CsvReader reader = CsvReader.FromText(text, this.options.ConfigureReader?.Invoke(readerOptions) ?? readerOptions);
            Func<CsvReader, bool, object> read = readers.GetOrAdd(recordType, static type =>
                CreateRecordDelegate<Func<CsvReader, bool, object>>(nameof(ReadRecords), type));
            return (T)read(reader, targetType.IsArray);
        }

        /// <inheritdoc />
        public HttpContent Serialize<T>(T value, MediaTypeHeaderValue contentType, ContentCodecContext context)
        {
            if (value is not IEnumerable records || value is string || value is byte[])
                throw new ArgumentException("CSV serialization requires a collection of records.", nameof(value));

            CsvWriterOptions writerOptions = new()
            {
                Separator = this.separator,
                HasHeader = this.options.HasHeaderRecord,
                FormatProvider = this.culture
            };
            using StringWriter output = new(this.culture);
            using (CsvWriter writer = CsvWriter.Create(output, this.options.ConfigureWriter?.Invoke(writerOptions) ?? writerOptions, leaveOpen: true))
                WriteRecords(writer, records);

            return context.CreateTextContent(output.ToString(), contentType);
        }

        /// <summary>Binds the CsvHelper operation for the collection's record type.</summary>
        private static TDelegate CreateRecordDelegate<TDelegate>(string methodName, Type recordType) where TDelegate : Delegate
        {
            MethodInfo method = typeof(CsvContentCodec).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)!;
            return method.MakeGenericMethod(recordType).CreateDelegate<TDelegate>();
        }

        /// <summary>Materializes the records in the collection shape requested by the caller.</summary>
        private static object ReadRecords<TRecord>(CsvReader reader, bool asArray)
        {
            IEnumerable<TRecord> records = reader.GetRecords<TRecord>();
            return asArray ? records.ToArray() : records.ToList();
        }

        /// <summary>Writes a typed sequence, or resolves record types individually for untyped sequences.</summary>
        private static void WriteRecords(CsvWriter writer, IEnumerable records)
        {
            Type[] recordTypes = records.GetType().GetInterfaces()
                .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                .Select(type => type.GetGenericArguments()[0])
                .ToArray();

            if (recordTypes is [Type recordType] && recordType != typeof(object) && !recordType.IsAbstract)
            {
                GetRecordWriter(recordType)(writer, records);
                return;
            }

            object[] row = new object[1];
            foreach (object? record in records)
            {
                if (record is null)
                    continue;

                row[0] = record;
                GetRecordWriter(record.GetType())(writer, row);
            }
        }

        /// <summary>Retrieves the writer for the given record type.</summary>
        private static Action<CsvWriter, IEnumerable> GetRecordWriter(Type recordType)
        {
            return writers.GetOrAdd(recordType, static type =>
                CreateRecordDelegate<Action<CsvWriter, IEnumerable>>(nameof(WriteTypedRecords), type));
        }

        /// <summary>Writes records using the CsvHelper mapping for their element type.</summary>
        private static void WriteTypedRecords<TRecord>(CsvWriter writer, IEnumerable records)
        {
            writer.WriteRecords(records.Cast<TRecord>());
        }

        /// <summary>Resolves supported collection targets, rejecting ambiguous single-record models.</summary>
        private static Type GetRecordType(Type targetType)
        {
            if (targetType.IsArray && targetType.GetArrayRank() == 1)
                return targetType.GetElementType()!;

            if (targetType.IsGenericType)
            {
                Type definition = targetType.GetGenericTypeDefinition();
                if (definition == typeof(List<>) || definition == typeof(IEnumerable<>) ||
                    definition == typeof(ICollection<>) || definition == typeof(IList<>) ||
                    definition == typeof(IReadOnlyCollection<>) || definition == typeof(IReadOnlyList<>))
                    return targetType.GetGenericArguments()[0];
            }
            throw new NotSupportedException("CSV responses require TRecord[], List<TRecord> or a standard collection interface.");
        }

        #endregion
    }
}
