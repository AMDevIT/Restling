# Restling.Csv

Optional buffered CSV codec for Restling, powered by CsvHelper 34. Reference `CsvHelper` directly in the project that declares the models or maps so its source generator runs there.

```csharp
using CsvHelper;

[CsvRecord]
public sealed partial class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
```

For types you cannot edit, declare a `[CsvRecordMap(typeof(Product))]` partial map in your project. For input without headers, set `HasHeaderRecord = false` and specify the zero-based index of every mapped column with `[CsvColumn(Index = ...)]`. See the [CsvHelper guide to record types](https://joshclose.github.io/CsvHelper/records.html).

```csharp
using AMDevIT.Restling.Core;
using AMDevIT.Restling.Core.Network;
using AMDevIT.Restling.Core.Network.Builders;
using AMDevIT.Restling.Csv;

HttpClientContextBuilder builder = new();
builder.AddCodec(new CsvContentCodec());

RestlingClient client = new(builder);
RestRequestResult<List<Product>> result = await client.GetAsync<List<Product>>("https://api.example.com/products");
```

CSV request bodies require explicit codec selection:

```csharp
RestRequest<List<Product>> request = new("https://api.example.com/products",
                                         AMDevIT.Restling.Core.HttpMethod.Post,
                                         products)
{
    ContentMediaType = HttpMediaType.TextCsv,
    UseContentCodec = true
};
```

Response targets can be arrays, `List<T>`, or standard generic collection interfaces. `CsvContentCodecOptions` controls culture, the single ASCII delimiter and header handling. The `ConfigureReader` and `ConfigureWriter` callbacks receive immutable CsvHelper options and return the options to use. Apply custom converters through CsvHelper 34 record or map attributes. See the [CsvHelper 34 migration guide](https://joshclose.github.io/CsvHelper/migration/v34.0.0.html).
