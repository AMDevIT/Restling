using CsvHelper;
using System.Xml.Serialization;

namespace AMDevIT.Restling.Tests.Models
{
    [XmlRoot("item")]
    [CsvRecord]
    public sealed partial class CodecTestModel
    {
        #region Properties

        [CsvColumn(Index = 0)]
        public int Id { get; set; }

        [CsvColumn(Index = 1)]
        public string? Name { get; set; }

        #endregion
    }
}
