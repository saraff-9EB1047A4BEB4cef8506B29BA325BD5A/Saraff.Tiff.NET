# Changelog

## 2.2.0

### Added

- Public `TiffCodecBlockInfo` and `TiffCodecContext.BlockInfo` so strip-oriented
  codecs can learn the rows in the current strip and the strip index.
- Companion package `Saraff.Tiff.Compression.Ccitt` with CCITT RLE/RLEW,
  Group 3 (1D/2D), and Group 4 (T.6) encoders and decoders, plus explicit
  `CcittCodecs.Register` registration.
- CCITT mutation fuzz harness, fuzz smoke tests, and a BenchmarkDotNet suite
  with a nightly hardening workflow.
- TIFF-faithful CCITT framing: byte-aligned Compression 2 rows, Group 3 fill
  bits and `K = 2` 1D/2D schedule without RTC, Group 4 EOFB, and raw sample
  polarity independent of `PhotometricInterpretation`.
- `TiffReader` applies its `MaxDecodedBytes` limit before invoking a codec.

## 2.1.0

### Added

- `ITiffCompressionCodec` and `TiffCodecRegistry` for plugging in compression
  codecs.
- Built-in PackBits, LZW, zlib-wrapped Deflate, and `NONE` compression codecs.
- Integer horizontal predictor (`Predictor = 2`) for the built-in codecs.
- `TiffValueCodecRegistry` / `ITiffValueCodec` for custom TIFF data types.
- Public `TiffTagAttribute` and extensible `TiffTagRegistry` for custom tag
  enumeration mappings.
- `TiffReader.ReadData`/`TiffWriter.WriteData` overloads that decode/encode data
  blocks with a registered codec.
- `TiffReaderOptions.Codecs`, `TiffReaderOptions.ValueCodecs`,
  `TiffWriterOptions.Codecs`, and `TiffWriterOptions.ValueCodecs`.
- `TiffReaderOptions.MaxDecodedBytes` to bound decompressed data.
- Public `TiffReader.ByteOrder` and `TiffWriter.ByteOrder`; `TiffCodecRegistry.CreateEmpty()`.

## 2.0.0

### Fixed

- Corrected the `T6Options` tag identifier from 292 to 293.
- Corrected `TIFF_IFD` handling: values are unsigned 32-bit offsets.
- Validated the TIFF byte-order marker and version; BigTIFF is rejected explicitly.
- Added bounds checking for IFD offsets, tag counts, value offsets, and data reads.
- Fixed silent partial reads on truncated streams.
- Fixed reading of `RATIONAL`/`SRATIONAL` values; they are now returned as `TiffRational`.
- ASCII values are read as a `string` instead of individual characters.
- Fixed the inconsistent `ITag` contract: writing now requires `ITagValues` and
  reports a clear `ArgumentException` for unsupported implementations.

### Changed

- Migrated to SDK-style projects targeting `netstandard2.0`, `net48`, and `net10.0`.
- Dropped the broken .NET 2.0 project; .NET 2.0 is no longer supported.
- Added `TiffReaderOptions` and `TiffWriterOptions`.
- Added `BaseOffset` to support TIFF embedded at a non-zero stream position.
- Tag values are read once per tag into a bounded buffer instead of issuing one
  stream read per element.
- `LeaveOpen` defaults to `true`: the reader/writer no longer disposes caller streams.
- The writer no longer disposes caller-provided `TiffHandle` instances.
- Removed the public `_Tag` implementation base class; `Tag<T>` now implements
  `ITagValues` directly.
- The TIFF header must be read from and written at stream position 0.
- Added big-endian read/write support.
- Added `ITagInfo`/`ITagValues`, public `TiffDataType`, `TiffRational`,
  `TiffFormatException`, and `TiffByteOrder`.
- Added `MaxValueBytes` and `MaxPages` limits for untrusted input.
- Tag-to-enum mapping is cached instead of scanning the assembly for every value.

### Infrastructure

- Added a solution, xUnit test suite, and GitHub Actions CI.
- Added NuGet.org trusted publishing via GitHub OIDC
  (`.github/workflows/publish.yml`, `docs/publishing.md`).
- Package, assembly, and file versions are now derived from the release version
  and verified by `eng/verify-version.ps1` in CI and before publishing.
- Added hand-built little-endian/big-endian golden-file tests, randomized
  round-trip tests, mutation/random-byte fuzz tests, and a GDI+ interop test
  for files produced by `System.Drawing` on .NET Framework.
- Added a BenchmarkDotNet project for reading and writing 1000-tag directories.
- Added NuGet package metadata and README.
