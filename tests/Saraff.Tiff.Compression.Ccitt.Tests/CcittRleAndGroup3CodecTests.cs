using System;
using System.Collections.Generic;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt.Tests;

public class CcittRleAndGroup3CodecTests {

    private const string GoldenDecoded=
        "AP8AAAAPAP4A/wAAAA8A/QD/AAAADwD7AP8AAAAPAPcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8Af/8A/wD/AP4A/wD/AP8A/QD/AP8A/wD7AP8A/wD/APcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8AfwAA/wD/AP4A/wD/AP8A/QD/AP8A/wD7AP8A/wD/APcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8AfwD//wD/AP4A/wD/AP8A/QD/AP8A/wD7AP8A/wD/APcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8AfwD/AA==";

    [Theory]
    [InlineData(TiffCompression.CCITTRLE)]
    [InlineData(TiffCompression.CCITTRLEW)]
    public void RleRoundTrips(TiffCompression compression) {
        var codec=new CcittRleCodec(compression);
        var raw=Convert.FromBase64String(GoldenDecoded);
        var context=CreateContext(compression);
        var compressed=codec.Compress(raw,context);

        Assert.NotEmpty(compressed);
        Assert.Equal(raw,codec.Decompress(compressed,context));
        if(compression==TiffCompression.CCITTRLEW) {
            Assert.Equal(0,compressed.Length%2);
        }
    }

    [Fact]
    public void RleRejectsUnsupportedCompression() {
        Assert.Throws<ArgumentException>(()=>new CcittRleCodec(TiffCompression.LZW));
    }

    [Fact]
    public void RleUsesByteAlignedRows() {
        var raw=new byte[] { 0x00,0xFF };
        var context=CreateContext(TiffCompression.CCITTRLE,t4Options:0,width:8,rows:2);
        var codec=new CcittRleCodec(TiffCompression.CCITTRLE);
        var expected=new byte[] { 0x98,0x35,0x14 };

        Assert.Equal(expected,codec.Compress(raw,context));
        Assert.Equal(raw,codec.Decompress(expected,context));
    }

    [Fact]
    public void RleWUsesWordAlignedRows() {
        var raw=new byte[] { 0x00,0xFF };
        var context=CreateContext(TiffCompression.CCITTRLEW,t4Options:0,width:8,rows:2);
        var codec=new CcittRleCodec(TiffCompression.CCITTRLEW);
        var expected=new byte[] { 0x98,0x00,0x35,0x14 };

        Assert.Equal(expected,codec.Compress(raw,context));
        Assert.Equal(raw,codec.Decompress(expected,context));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    public void Group3RoundTrips(int t4Options) {
        var codec=new CcittGroup3Codec();
        var raw=Convert.FromBase64String(GoldenDecoded);
        var context=CreateContext(TiffCompression.CCITTFAX3,t4Options);
        var compressed=codec.Compress(raw,context);

        Assert.NotEmpty(compressed);
        Assert.Equal(raw,codec.Decompress(compressed,context));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Group3FillBitsEndEolOnByteBoundary(int t4Options) {
        var raw=new byte[] { 0x00 };
        var context=CreateContext(TiffCompression.CCITTFAX3,t4Options:t4Options,width:8,rows:1);
        var encoded=new CcittGroup3Codec().Compress(raw,context);

        Assert.True(encoded.Length>=2);
        Assert.Equal(0x00,encoded[0]);
        Assert.Equal(0x01,encoded[1]);
        Assert.Equal(raw,new CcittGroup3Codec().Decompress(encoded,context));
    }

    [Fact]
    public void Group3RejectsTwoDimensionalFirstLine() {
        var codec=new CcittGroup3Codec();
        var raw=Convert.FromBase64String(GoldenDecoded);
        var context=CreateContext(TiffCompression.CCITTFAX3,1);
        var corrupted=codec.Compress(raw,context);

        corrupted[1]&=0xF7;
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(corrupted,context));
    }

    [Fact]
    public void Group3DecodesFillBitsBeforeEol() {
        var codec=new CcittGroup3Codec();
        var raw=Convert.FromBase64String(GoldenDecoded);
        var context=CreateContext(TiffCompression.CCITTFAX3,0);
        var compressed=codec.Compress(raw,context);

        var withFill=new byte[compressed.Length+1];
        Array.Copy(compressed,0,withFill,1,compressed.Length);
        Assert.Equal(raw,codec.Decompress(withFill,context));
    }

    [Theory]
    [InlineData(TiffCompression.CCITTRLE)]
    [InlineData(TiffCompression.CCITTRLEW)]
    [InlineData(TiffCompression.CCITTFAX3)]
    public void FullWidthRunsRoundTrip(TiffCompression compression) {
        const int width=1728;
        const int rows=1;
        var stride=(width+7)/8;
        var patterns=new[] {
            new byte[stride],
            Enumerable.Repeat((byte)0xFF,stride).ToArray()
        };

        foreach(var raw in patterns) {
            var context=CreateContext(compression,t4Options:0,width:width,rows:rows);
            ITiffCompressionCodec codec=compression==TiffCompression.CCITTFAX3
                ?new CcittGroup3Codec()
                :new CcittRleCodec(compression);
            var encoded=codec.Compress(raw,context);
            Assert.Equal(raw,codec.Decompress(encoded,context));
        }
    }

    [Theory]
    [InlineData(TiffCompression.CCITTRLE)]
    [InlineData(TiffCompression.CCITTRLEW)]
    [InlineData(TiffCompression.CCITTFAX3)]
    public void BenchmarkPatternRoundTrips(TiffCompression compression) {
        const int width=1728;
        const int rows=578;
        var stride=(width+7)/8;
        var raw=new byte[stride*rows];
        for(var y=0; y<rows; y++) {
            for(var x=0; x<width; x++) {
                if(IsBenchmarkBlack(x,y)) {
                    raw[y*stride+(x>>3)]|=(byte)(0x80>>(x&7));
                }
            }
        }

        var context=CreateContext(compression,t4Options:0,width:width,rows:rows);
        ITiffCompressionCodec codec=compression==TiffCompression.CCITTFAX3
            ?new CcittGroup3Codec()
            :new CcittRleCodec(compression);
        var encoded=codec.Compress(raw,context);
        Assert.Equal(raw,codec.Decompress(encoded,context));
    }

    private static bool IsBenchmarkBlack(int x,int y) {
        return ((x/8)+(y/8))%2==0||(x+y)%17<4||(x%97<4&&y%13<8)||(y%211<2);
    }

    [Fact]
    public void DecodersRejectTruncatedData() {
        var raw=Convert.FromBase64String(GoldenDecoded);
        var codecs=new ITiffCompressionCodec[] {
            new CcittRleCodec(TiffCompression.CCITTRLE),
            new CcittRleCodec(TiffCompression.CCITTRLEW),
            new CcittGroup3Codec()
        };

        foreach(var codec in codecs) {
            var context=CreateContext(codec.Compression);
            var compressed=codec.Compress(raw,context);
            var truncated=compressed.Take(4).ToArray();
            Assert.Throws<TiffFormatException>(()=>codec.Decompress(truncated,context));
        }
    }

    [Fact]
    public void DecodersRejectRandomDataSafely() {
        var random=new Random(123456);
        var codecs=new ITiffCompressionCodec[] {
            new CcittRleCodec(TiffCompression.CCITTRLE),
            new CcittRleCodec(TiffCompression.CCITTRLEW),
            new CcittGroup3Codec(),
            new CcittGroup4Codec()
        };

        for(var iteration=0; iteration<200; iteration++) {
            var data=new byte[random.Next(0,128)];
            random.NextBytes(data);
            foreach(var codec in codecs) {
                var context=CreateContext(codec.Compression,iteration%2);
                try {
                    codec.Decompress(data,context);
                } catch(TiffFormatException) {
                } catch(NotSupportedException) {
                }
            }
        }
    }

    [Fact]
    public void MutatedStreamsFailOnlyWithFormatOrNotSupportedExceptions() {
        var raw=Convert.FromBase64String(GoldenDecoded);
        var seeds=CreateSeeds(raw);
        var random=new Random(987654321);

        for(var iteration=0; iteration<2000; iteration++) {
            var seed=seeds[random.Next(seeds.Count)];
            var data=random.Next(10)==0?RandomBytes(random):Mutate(seed.Data,random);
            try {
                seed.Codec.Decompress(data,seed.Context);
            } catch(TiffFormatException) {
            } catch(NotSupportedException) {
            }
        }
    }

    private static List<FuzzSeed> CreateSeeds(byte[] raw) {
        var result=new List<FuzzSeed>();
        var g4=new CcittGroup4Codec();
        var g4Context=CreateContext(TiffCompression.CCITTFAX4);
        result.Add(new FuzzSeed(g4,g4.Compress(raw,g4Context),g4Context));

        var g3=new CcittGroup3Codec();
        var g3OneDimensional=CreateContext(TiffCompression.CCITTFAX3,0);
        result.Add(new FuzzSeed(g3,g3.Compress(raw,g3OneDimensional),g3OneDimensional));

        var g3TwoDimensional=CreateContext(TiffCompression.CCITTFAX3,1);
        result.Add(new FuzzSeed(g3,g3.Compress(raw,g3TwoDimensional),g3TwoDimensional));

        var rle=new CcittRleCodec(TiffCompression.CCITTRLE);
        var rleContext=CreateContext(TiffCompression.CCITTRLE);
        result.Add(new FuzzSeed(rle,rle.Compress(raw,rleContext),rleContext));

        var rleW=new CcittRleCodec(TiffCompression.CCITTRLEW);
        var rleWContext=CreateContext(TiffCompression.CCITTRLEW);
        result.Add(new FuzzSeed(rleW,rleW.Compress(raw,rleWContext),rleWContext));

        return result;
    }

    private static byte[] RandomBytes(Random random) {
        var data=new byte[random.Next(0,128)];
        random.NextBytes(data);
        return data;
    }

    private static byte[] Mutate(byte[] seed,Random random) {
        var data=(byte[])seed.Clone();
        var mutations=random.Next(1,6);
        for(var mutation=0; mutation<mutations; mutation++) {
            switch(random.Next(6)) {
                case 0:
                    if(data.Length>0) {
                        Array.Resize(ref data,random.Next(0,data.Length));
                    }
                    break;
                case 1:
                    if(data.Length>0) {
                        var index=random.Next(data.Length);
                        data[index]^=(byte)(1<<random.Next(8));
                    }
                    break;
                case 2:
                    if(data.Length>0) {
                        data[random.Next(data.Length)]=(byte)random.Next(256);
                    }
                    break;
                case 3:
                    var insert=random.Next(0,data.Length+1);
                    var inserted=new byte[data.Length+1];
                    Array.Copy(data,0,inserted,0,insert);
                    inserted[insert]=(byte)random.Next(256);
                    Array.Copy(data,insert,inserted,insert+1,data.Length-insert);
                    data=inserted;
                    break;
                case 4:
                    if(data.Length>0) {
                        var index=random.Next(data.Length);
                        var deleted=new byte[data.Length-1];
                        Array.Copy(data,0,deleted,0,index);
                        Array.Copy(data,index+1,deleted,index,data.Length-index-1);
                        data=deleted;
                    }
                    break;
                case 5:
                    if(data.Length>0) {
                        var start=random.Next(data.Length);
                        var length=random.Next(1,Math.Min(16,data.Length-start)+1);
                        Array.Clear(data,start,length);
                    }
                    break;
            }
        }
        return data;
    }

    private sealed class FuzzSeed {

        internal FuzzSeed(ITiffCompressionCodec codec,byte[] data,TiffCodecContext context) {
            this.Codec=codec;
            this.Data=data;
            this.Context=context;
        }

        internal ITiffCompressionCodec Codec { get; }

        internal byte[] Data { get; }

        internal TiffCodecContext Context { get; }
    }

    private static TiffCodecContext CreateContext(TiffCompression compression,int t4Options=0,int width=64,int rows=32) {
        var tags=new Dictionary<TiffTags,object> {
            [TiffTags.ImageWidth]=width,
            [TiffTags.ImageLength]=rows,
            [TiffTags.RowsPerStrip]=rows,
            [TiffTags.BitsPerSample]=new[] { 1 },
            [TiffTags.SamplesPerPixel]=1,
            [TiffTags.FillOrder]=1,
            [TiffTags.PhotometricInterpretation]=(int)TiffPhotoMetric.WhiteIsZero,
            [TiffTags.T4Options]=t4Options
        };
        return new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(rows,0));
    }
}
