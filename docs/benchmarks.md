# CCITT hardening and benchmarks

This page records the fuzz and performance baseline for the
`Saraff.Tiff.Compression.Ccitt` package.

## Fuzz harness

The deterministic mutation fuzzer lives in
`tools/Saraff.Tiff.Compression.Ccitt.Fuzz`:

```powershell
dotnet run -c Release --project tools/Saraff.Tiff.Compression.Ccitt.Fuzz -- --seconds 60 --seed 1
```

It compresses a deterministic 256×64 bilevel image with RLE, RLEW, Group 3
(1D/2D), and Group 4, then applies truncation, bit flips, byte insertion and
deletion, zero ranges, and random-data mutations. Only `TiffFormatException`
and `NotSupportedException` are accepted for malformed input. Any other
exception is treated as a crash and the input is written to `fuzz-artifacts`.

A mutation smoke test (`MutatedStreamsFailOnlyWithFormatOrNotSupportedExceptions`)
runs as part of the regular test suite. The nightly
`.github/workflows/hardening.yml` job runs the standalone harness for 10
minutes by default.

Baseline smoke run on 2026-12-13: 456,759 iterations in 10 seconds
(~46k iterations/s), 0 unexpected exceptions.

## Benchmark suite

`benchmarks/Saraff.Tiff.Compression.Ccitt.Benchmarks` uses BenchmarkDotNet:

```powershell
dotnet run -c Release --project benchmarks/Saraff.Tiff.Compression.Ccitt.Benchmarks -- --job short
```

The suite measures encode/decode throughput and allocations for Group 4,
Group 3 (1D/2D), RLE, and RLEW at 1 MP and 8 MP, with `Width = 1728` and a
document-like pattern that exercises all 2D modes.

### Baseline

Environment: Windows 11, Intel Core i5-14400F 2.50 GHz, .NET SDK 10.0.400,
BenchmarkDotNet 0.15.8, `--job short`.

| Method           | Pixels  | Mean       | Allocated  |
|------------------|---------|-----------:|-----------:|
| Group4Encode     | 1000000 |   3.884 ms |  178.66 KB |
| Group4Decode     | 1000000 |   3.172 ms |  125.50 KB |
| Group3_1D_Encode | 1000000 |   2.311 ms |  353.33 KB |
| Group3_1D_Decode | 1000000 |   3.042 ms |  125.50 KB |
| Group3_2D_Encode | 1000000 |   2.977 ms |  325.59 KB |
| Group3_2D_Decode | 1000000 |   3.051 ms |  125.50 KB |
| RleEncode        | 1000000 |   2.179 ms |  351.05 KB |
| RleDecode        | 1000000 |   2.747 ms |  123.72 KB |
| RleWEncode       | 1000000 |   2.195 ms |  351.25 KB |
| RleWDecode       | 1000000 |   3.013 ms |  123.72 KB |
| Group4Encode     | 8000000 |  31.095 ms | 1405.76 KB |
| Group4Decode     | 8000000 |  24.629 ms |  980.68 KB |
| Group3_1D_Encode | 8000000 |  18.501 ms | 2803.33 KB |
| Group3_1D_Decode | 8000000 |  26.430 ms |  980.68 KB |
| Group3_2D_Encode | 8000000 |  24.226 ms | 2581.43 KB |
| Group3_2D_Decode | 8000000 |  25.358 ms |  980.68 KB |
| RleEncode        | 8000000 |  17.692 ms | 2796.93 KB |
| RleDecode        | 8000000 |  22.299 ms |  979.04 KB |
| RleWEncode       | 8000000 |  17.472 ms | 2798.92 KB |
| RleWDecode       | 8000000 |  22.500 ms |  979.04 KB |

The numbers are an indicative short-run baseline, not a release SLA. Re-run on
the release hardware and with `--job medium` or `--job long` before quoting
performance. The `byte[]` codec contract allocates the decoded/encoded output;
streaming is a separate design change.

## Planned hardening work

- 24-hour cumulative fuzz run before the release; keep every crash input as a
  regression test.
- Compare compressed sizes and throughput with GDI+ and LibTIFF/ImageMagick.
- Track regressions above 10% in the nightly benchmark artifacts.
- Add corpus files for RLE/G3 streams produced by independent encoders.
