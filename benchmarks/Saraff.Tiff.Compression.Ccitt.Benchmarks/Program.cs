using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt.Benchmarks;

[MemoryDiagnoser]
public class CcittCodecBenchmarks {

    private const int Width=1728;

    [Params(1_000_000,8_000_000)]
    public int Pixels;

    private int _rows;

    private byte[] _raw=null!;

    private CcittGroup4Codec _g4=null!;
    private CcittGroup3Codec _g3=null!;
    private CcittRleCodec _rle=null!;
    private CcittRleCodec _rleW=null!;

    private TiffCodecContext _g4Context=null!;
    private TiffCodecContext _g3OneDimensionalContext=null!;
    private TiffCodecContext _g3TwoDimensionalContext=null!;
    private TiffCodecContext _rleContext=null!;
    private TiffCodecContext _rleWContext=null!;

    private byte[] _g4Data=null!;
    private byte[] _g3OneDimensionalData=null!;
    private byte[] _g3TwoDimensionalData=null!;
    private byte[] _rleData=null!;
    private byte[] _rleWData=null!;

    [GlobalSetup]
    public void Setup() {
        this._rows=Math.Max(1,this.Pixels/Width);
        this._raw=CreateRaw(this._rows);

        this._g4=new CcittGroup4Codec();
        this._g3=new CcittGroup3Codec();
        this._rle=new CcittRleCodec(TiffCompression.CCITTRLE);
        this._rleW=new CcittRleCodec(TiffCompression.CCITTRLEW);

        this._g4Context=CreateContext(TiffCompression.CCITTFAX4,0);
        this._g3OneDimensionalContext=CreateContext(TiffCompression.CCITTFAX3,0);
        this._g3TwoDimensionalContext=CreateContext(TiffCompression.CCITTFAX3,1);
        this._rleContext=CreateContext(TiffCompression.CCITTRLE,0);
        this._rleWContext=CreateContext(TiffCompression.CCITTRLEW,0);

        this._g4Data=this._g4.Compress(this._raw,this._g4Context);
        this._g3OneDimensionalData=this._g3.Compress(this._raw,this._g3OneDimensionalContext);
        this._g3TwoDimensionalData=this._g3.Compress(this._raw,this._g3TwoDimensionalContext);
        this._rleData=this._rle.Compress(this._raw,this._rleContext);
        this._rleWData=this._rleW.Compress(this._raw,this._rleWContext);
    }

    [Benchmark]
    public byte[] Group4Encode() => this._g4.Compress(this._raw,this._g4Context);

    [Benchmark]
    public byte[] Group4Decode() => this._g4.Decompress(this._g4Data,this._g4Context);

    [Benchmark]
    public byte[] Group3_1D_Encode() => this._g3.Compress(this._raw,this._g3OneDimensionalContext);

    [Benchmark]
    public byte[] Group3_1D_Decode() => this._g3.Decompress(this._g3OneDimensionalData,this._g3OneDimensionalContext);

    [Benchmark]
    public byte[] Group3_2D_Encode() => this._g3.Compress(this._raw,this._g3TwoDimensionalContext);

    [Benchmark]
    public byte[] Group3_2D_Decode() => this._g3.Decompress(this._g3TwoDimensionalData,this._g3TwoDimensionalContext);

    [Benchmark]
    public byte[] RleEncode() => this._rle.Compress(this._raw,this._rleContext);

    [Benchmark]
    public byte[] RleDecode() => this._rle.Decompress(this._rleData,this._rleContext);

    [Benchmark]
    public byte[] RleWEncode() => this._rleW.Compress(this._raw,this._rleWContext);

    [Benchmark]
    public byte[] RleWDecode() => this._rleW.Decompress(this._rleWData,this._rleWContext);

    private byte[] CreateRaw(int rows) {
        var stride=(Width+7)/8;
        var raw=new byte[stride*rows];
        for(var y=0; y<rows; y++) {
            for(var x=0; x<Width; x++) {
                if(IsBlack(x,y)) {
                    raw[y*stride+(x>>3)]|=(byte)(0x80>>(x&7));
                }
            }
        }
        return raw;
    }

    private TiffCodecContext CreateContext(TiffCompression compression,int t4Options) {
        var tags=new Dictionary<TiffTags,object> {
            [TiffTags.ImageWidth]=Width,
            [TiffTags.ImageLength]=this._rows,
            [TiffTags.RowsPerStrip]=this._rows,
            [TiffTags.BitsPerSample]=new[] { 1 },
            [TiffTags.SamplesPerPixel]=1,
            [TiffTags.FillOrder]=1,
            [TiffTags.PhotometricInterpretation]=0,
            [TiffTags.T4Options]=t4Options
        };
        return new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(this._rows,0));
    }

    private static bool IsBlack(int x,int y) {
        return ((x/8)+(y/8))%2==0||(x+y)%17<4||(x%97<4&&y%13<8)||(y%211<2);
    }
}

public static class Program {

    public static int Main(string[] args) {
        var summary=BenchmarkRunner.Run<CcittCodecBenchmarks>(args:args);
        if(summary.HasCriticalValidationErrors) {
            return 2;
        }
        if(summary.Reports.Length==0) {
            return 3;
        }
        if(summary.Reports.Any(report=>!report.Success)) {
            return 4;
        }
        return 0;
    }
}
