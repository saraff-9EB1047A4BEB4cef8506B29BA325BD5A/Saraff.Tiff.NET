# Saraff.Tiff.NET

[![NuGet](https://img.shields.io/nuget/v/Saraff.Tiff.svg)](https://www.nuget.org/packages/Saraff.Tiff/)
[![CI](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Tiff.NET/actions/workflows/ci.yml/badge.svg)](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Tiff.NET/actions/workflows/ci.yml)
![license: LGPL 3.0 or later](https://img.shields.io/badge/license-LGPL%203.0%20or%20later-blue?style=flat&logo=git)

`Saraff.Tiff.NET` is a small, dependency-free C# library for reading and writing
classic TIFF files at a low level. It does not decode or encode pixel data and
does not implement compression codecs; it reads and writes TIFF headers,
directories, tags, values, and arbitrary binary blocks.

## Installation

```powershell
dotnet add package Saraff.Tiff
```

Package Manager Console:

```powershell
Install-Package Saraff.Tiff
```

See also the [NuGet package](https://www.nuget.org/packages/Saraff.Tiff/) and the
[project wiki](https://saraff-9eb1047a4beb4cef8506b29ba325bd5a.github.io/sarafftiff/).

## Features

- Forward-only, non-cached reading with explicit control over directories and tags.
- Writing of single-page and multi-page TIFF files.
- Little-endian and big-endian byte order.
- Inline and out-of-line tag values, read in one bounded block per tag.
- Reading and writing TIFF embedded at a non-zero stream position via `BaseOffset`.
- Cached tag-to-enum mapping and explicit TIFF data type information.
- Built-in PackBits, LZW, and Deflate codecs, plus integer (horizontal) prediction.
- Extension points for custom tag enumerations, TIFF data type codecs, and
  compression codecs.
- Bounds checking and configurable limits for untrusted input.
- Multi-target packages for `netstandard2.0`, `net48`, and `net10.0`.

## Limitations

- BigTIFF (`version 43`) is not supported.
- JPEG/OJPEG, JPEG2000, JBIG, and vendor-specific compression schemes are not
  built in, but can be plugged in through `ITiffCompressionCodec` and
  `TiffCodecRegistry`. CCITT RLE/RLEW, Group 3, and Group 4 encoding and
  decoding are available in the separate
  [`Saraff.Tiff.Compression.Ccitt`](https://www.nuget.org/packages/Saraff.Tiff.Compression.Ccitt/)
  package.
- The floating-point TIFF predictor (`Predictor = 3`) is not implemented.
- Pixel decoding, photometric conversion, and EXIF/GPS object models are out of scope.
- Streams must be readable/writable and seekable.
- TIFF offsets are relative to the TIFF header. The header position can be set with
  `BaseOffset` when TIFF data is embedded into a larger container.

## Writing a TIFF file

```csharp
using System.Collections.ObjectModel;
using System.IO;
using Saraff.Tiff;
using Saraff.Tiff.Core;

var stream = new MemoryStream();
var writer = TiffWriter.Create(stream);

var header = writer.WriteHeader();
// 2x2 RGB image with 8 bits per sample: 2 * 2 * 3 = 12 bytes.
var pixels = writer.WriteData(new byte[12]);

var tags = new Collection<ITag> {
    Tag<ushort>.Create(TiffTags.ImageWidth, 2),
    Tag<ushort>.Create(TiffTags.ImageLength, 2),
    Tag<ushort>.Create(TiffTags.BitsPerSample, 8, 8, 8),
    Tag<TiffCompression>.Create(TiffTags.Compression, TiffCompression.NONE),
    Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation, TiffPhotoMetric.RGB),
    Tag<TiffHandle>.Create(TiffTags.StripOffsets, pixels),
    Tag<ushort>.Create(TiffTags.SamplesPerPixel, 3),
    Tag<ushort>.Create(TiffTags.RowsPerStrip, 2),
    Tag<ushort>.Create(TiffTags.StripByteCounts, 12)
};

writer.WriteImageFileDirectory(header, tags);
writer.Flush();
```

## Reading a TIFF file

```csharp
stream.Position = 0;
using var reader = TiffReader.Create(stream);
reader.ReadHeader();

// Read header first, then a directory, then all tags and their values.
int tagCount = reader.ReadImageFileDirectory();
ITag? tag;
while ((tag = reader.ReadTag()) != null) {
    object? value;
    while ((value = reader.ReadValue()) != null) {
        // Handle value. ASCII values are returned as string,
        // RATIONAL/SRATIONAL as TiffRational.
    }
}
```

The reader enforces a strict call order: after `ReadTag()` all values of the tag
must be consumed with `ReadValue()` (or `ReadHandle()`) before the next tag or
directory can be read.

## Built-in compression codecs

`TiffCodecRegistry.Default`, and every registry created with `new TiffCodecRegistry()`,
contains:

- `TiffCompression.NONE` — pass-through.
- `TiffCompression.PACKBITS` — PackBits run-length encoding.
- `TiffCompression.LZW` — TIFF LZW.
- `TiffCompression.ADOBE_DEFLATE` and `TiffCompression.DEFLATE` — zlib-wrapped Deflate.

CCITT RLE/RLEW, Group 3, and Group 4 encoding and decoding are provided by the
separate `Saraff.Tiff.Compression.Ccitt` package. Register them explicitly so
that the default registry stays small for callers that do not read
fax-compressed files:

```csharp
var codecs = new TiffCodecRegistry();
CcittCodecs.Register(codecs);
```

`TiffCodecRegistry.CreateEmpty()` creates a registry without codecs. Use
`RegisterOrReplace` to substitute a different implementation for a built-in scheme.

LZW and Deflate honor the integer horizontal predictor (`Predictor = 2`) when the
`TiffCodecContext` contains `Predictor`, `ImageWidth`, `BitsPerSample`,
`SamplesPerPixel`, and `PlanarConfiguration`.

```csharp
var tags = new Dictionary<TiffTags, object> {
    [TiffTags.Predictor] = 2,
    [TiffTags.ImageWidth] = 640,
    [TiffTags.BitsPerSample] = new[] { 8, 8, 8 },
    [TiffTags.SamplesPerPixel] = 3,
    [TiffTags.PlanarConfiguration] = 1
};
var context = new TiffCodecContext(TiffByteOrder.LittleEndian, tags);

var handle = writer.WriteData(pixels, TiffCompression.LZW, context);
var decoded = reader.ReadData(handle, compressedLength, TiffCompression.LZW, context);
```

## Extending codecs

The library exposes three extension points:

- `ITiffCompressionCodec` + `TiffCodecRegistry` — encode and decode data blocks.
- `ITiffValueCodec` + `TiffValueCodecRegistry` — read and write custom TIFF data types.
- `TiffTagRegistry` + `TiffTagAttribute` — map custom tag values to CLR enumerations.

Registries can be registered process-wide via their `Default` instances, or scoped
to a reader/writer through options. Custom value codecs must not override built-in
TIFF data types.

```csharp
sealed class XorCodec : ITiffCompressionCodec {
    public TiffCompression Compression => TiffCompression.PACKBITS;
    public byte[] Compress(byte[] data, TiffCodecContext context) => Transform(data);
    public byte[] Decompress(byte[] data, TiffCodecContext context) => Transform(data);
    static byte[] Transform(byte[] data) => data.Select(b => (byte)(b ^ 0x5A)).ToArray();
}

var codecs = new TiffCodecRegistry();
codecs.RegisterOrReplace(new XorCodec());

var writer = TiffWriter.Create(stream, new TiffWriterOptions { Codecs = codecs });
var handle = writer.WriteData(pixels, TiffCompression.PACKBITS);

var reader = TiffReader.Create(stream, new TiffReaderOptions { Codecs = codecs });
// count is the number of compressed bytes, for example from StripByteCounts.
var decoded = reader.ReadData(handle, compressedLength, TiffCompression.PACKBITS);
```

`TiffCodecContext` carries the byte order and the tag values that a codec may need,
such as `Predictor`, `BitsPerSample`, and `ImageWidth`.

For strip-oriented codecs, `TiffCodecContext.BlockInfo` describes the strip being
processed: the number of rows it contains and its zero-based index. A
`RowsInStrip` value of `0` means the row count is unknown.

```csharp
var blockInfo = new TiffCodecBlockInfo(rowsInStrip: 64, stripIndex: 0);
var context = new TiffCodecContext(TiffByteOrder.LittleEndian, tags, 0, blockInfo);
```

Custom tag enumerations are registered from their `TiffTagAttribute` declarations:

```csharp
[TiffTag(TiffTags.PIXAR_FOVCOT)]
enum MyTagValue : ushort { First = 1, Second = 2 }

TiffTagRegistry.Register(typeof(MyTagValue));
```

## Resource ownership

- `TiffReader.Create` and `TiffWriter.Create` default to `LeaveOpen = true`.
  Pass `TiffReaderOptions`/`TiffWriterOptions` with `LeaveOpen = false` to make
  the reader or writer dispose the stream.
- The writer does not dispose `TiffHandle` instances supplied by the caller.
- `TiffHandle.Dispose()` only marks the handle closed; it does not release data.

## Safety limits

`TiffReaderOptions` provides:

- `MaxValueBytes` (default 64 MiB) — maximum size of a single buffered tag value.
- `MaxDecodedBytes` (default 256 MiB) — maximum size of a decompressed data block;
  `0` disables the limit.
- `MaxPages` (default 1,000,000) — maximum number of IFDs.
- `BaseOffset` (default 0) — absolute stream position of the TIFF header.

`TiffWriterOptions.MaxValueBytes` limits buffered tag values on write, and
`TiffWriterOptions.BaseOffset` writes the header at a non-zero stream position.

Tag values are read in one bounded block per tag; `ReadData` remains the API for
arbitrary binary blocks such as pixel data.

## Building and testing

```powershell
dotnet build Saraff.Tiff.sln
dotnet test Saraff.Tiff.sln
dotnet pack src/Saraff.Tiff/Saraff.Tiff.csproj -c Release -o artifacts

# Benchmarks
dotnet run -c Release --project benchmarks/Saraff.Tiff.Benchmarks -- --job short

# CCITT fuzz and benchmarks
dotnet run -c Release --project tools/Saraff.Tiff.Compression.Ccitt.Fuzz -- --seconds 60
dotnet run -c Release --project benchmarks/Saraff.Tiff.Compression.Ccitt.Benchmarks -- --job short
```

## Publishing

Publishing to nuget.org uses GitHub Actions OIDC via
[NuGet Trusted Publishing](https://www.nuget.org/account/trustedpublishing).
No long-lived API key is stored in the repository.

The release workflow is `.github/workflows/publish.yml`; it runs when a GitHub
Release is published or can be started manually. The nuget.org policy and
repository environment setup are described in
[docs/publishing.md](docs/publishing.md).

## License

LGPL-3.0-or-later. See `COPYING.LESSER.txt` and `COPYING.txt`.
