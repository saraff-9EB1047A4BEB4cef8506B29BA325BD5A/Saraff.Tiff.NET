# Saraff.Tiff.Compression.Ccitt

CCITT fax compression codecs for
[`Saraff.Tiff`](https://www.nuget.org/packages/Saraff.Tiff/).

The package provides encoders and decoders for bilevel TIFF data:

- `CCITTRLE` (compression 2) and `CCITTRLEW` (compression 32771);
- `CCITTFAX3` / `CCITT_T4` (compression 3, Group 3, 1D and 2D);
- `CCITTFAX4` / `CCITT_T6` (compression 4, Group 4).

## Installation

```powershell
dotnet add package Saraff.Tiff.Compression.Ccitt
```

## Usage

Register the codecs explicitly, then decode or encode a strip through the
regular `TiffReader`/`TiffWriter` API:

```csharp
using System;
using Saraff.Tiff;
using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

var codecs = new TiffCodecRegistry();
CcittCodecs.Register(codecs);

using var reader = TiffReader.Create(stream, new TiffReaderOptions { Codecs = codecs });

var tags = new Dictionary<TiffTags, object> {
    [TiffTags.ImageWidth] = width,
    [TiffTags.ImageLength] = imageLength,
    [TiffTags.RowsPerStrip] = rowsPerStrip,
    [TiffTags.BitsPerSample] = new[] { 1 },
    [TiffTags.SamplesPerPixel] = 1,
    [TiffTags.FillOrder] = 1,
    [TiffTags.PhotometricInterpretation] = 0
};
var rowsInStrip = Math.Min(rowsPerStrip, imageLength);
var context = new TiffCodecContext(
    TiffByteOrder.LittleEndian,
    tags,
    0,
    new TiffCodecBlockInfo(rowsInStrip, stripIndex: 0));

var decoded = reader.ReadData(
    stripOffset,
    stripByteCount,
    TiffCompression.CCITTFAX4,
    context);
```

To encode, pass the uncompressed 1-bit strip bytes to `TiffWriter.WriteData`:

```csharp
var writer = TiffWriter.Create(output, new TiffWriterOptions { Codecs = codecs });
var header = writer.WriteHeader();
var compressedHandle = writer.WriteData(
    rawStripBytes,
    TiffCompression.CCITTFAX4,
    context);
```

For multi-strip images, pass `TiffCodecBlockInfo` for every strip. `RowsInStrip`
is the actual number of rows in that strip, which may be smaller than
`RowsPerStrip` for the last strip. When `RowsInStrip` is zero, the codecs accept
only a single-strip image and use `ImageLength` as the row count.

Decoded rows are packed as one bit per pixel. The bit order of the returned
bytes follows `FillOrder`: most significant bit first for `FillOrder = 1` and
least significant bit first for `FillOrder = 2`. Each row is padded to a byte
boundary.

CCITT white runs always produce raw sample `0` and black runs sample `1`
regardless of `PhotometricInterpretation`. The tag controls how samples are
displayed (`WhiteIsZero` or `BlackIsZero`), not the sample polarity in the
strip.

## Requirements and limitations

- `ImageWidth`, `BitsPerSample = 1`, and `SamplesPerPixel = 1` are required.
- `FillOrder` must be 1 or 2; `PhotometricInterpretation` must be 0
  (WhiteIsZero) or 1 (BlackIsZero).
- Group 3 reads fill bits and emits them before EOL when `T4Options.FILLBITS`
  is set. Mixed 1D/2D output alternates 1D and 2D rows (`K = 2`) and does not
  append an RTC trailer.
- Group 4 writes the 24-bit EOFB marker after the last row.
- The uncompressed/extension mode (`T6Options`/`T4Options`) is not supported.

## License

LGPL-3.0-or-later. See `COPYING.LESSER.txt` and `COPYING.txt`.
