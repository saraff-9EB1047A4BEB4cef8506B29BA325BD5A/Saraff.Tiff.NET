using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Saraff.Tiff;
using Saraff.Tiff.Compression;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class BuiltInCodecTests {

    private static TiffCodecContext Context(TiffByteOrder byteOrder=TiffByteOrder.LittleEndian,
        params (TiffTags Tag,object Value)[] tags) {
        var values=new Dictionary<TiffTags,object>();
        foreach(var tag in tags) {
            values[tag.Tag]=tag.Value;
        }
        return new TiffCodecContext(byteOrder,values);
    }

    private static byte[] RandomBytes(int length,int seed=42) {
        var result=new byte[length];
        new Random(seed).NextBytes(result);
        return result;
    }

    [Fact]
    public void DefaultRegistry_ContainsBuiltInCodecs() {
        var registry=new TiffCodecRegistry();
        Assert.True(registry.Contains(TiffCompression.NONE));
        Assert.True(registry.Contains(TiffCompression.PACKBITS));
        Assert.True(registry.Contains(TiffCompression.LZW));
        Assert.True(registry.Contains(TiffCompression.ADOBE_DEFLATE));
        Assert.True(registry.Contains(TiffCompression.DEFLATE));

        var empty=TiffCodecRegistry.CreateEmpty();
        Assert.False(empty.Contains(TiffCompression.NONE));
        Assert.False(empty.Contains(TiffCompression.PACKBITS));
    }

    [Fact]
    public void PackBits_DecodesKnownRuns() {
        var codec=new PackBitsCodec();
        var decoded=codec.Decompress(new byte[] { 0xFE,0xAA,0x02,0x01,0x02,0x03 },TiffCodecContext.Empty);
        Assert.Equal(new byte[] { 0xAA,0xAA,0xAA,0x01,0x02,0x03 },decoded);

        Assert.Empty(codec.Decompress(new byte[] { 0x80 },TiffCodecContext.Empty));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(127)]
    [InlineData(128)]
    [InlineData(129)]
    [InlineData(1024)]
    public void PackBits_RoundTrips(int length) {
        var codec=new PackBitsCodec();
        var data=RandomBytes(length);
        var compressed=codec.Compress(data,TiffCodecContext.Empty);
        Assert.Equal(data,codec.Decompress(compressed,TiffCodecContext.Empty));
    }

    [Fact]
    public void PackBits_HandlesLongRunsAndLiterals() {
        var codec=new PackBitsCodec();
        var data=new byte[1000];
        for(var i=0; i<data.Length; i++) {
            data[i]=(byte)(i<500?0x55:i);
        }
        var compressed=codec.Compress(data,TiffCodecContext.Empty);
        Assert.Equal(data,codec.Decompress(compressed,TiffCodecContext.Empty));
    }

    [Fact]
    public void PackBits_RejectsTruncatedRuns() {
        var codec=new PackBitsCodec();
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(new byte[] { 0x03,0x01 },TiffCodecContext.Empty));
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(new byte[] { 0xFF },TiffCodecContext.Empty));
    }

    [Fact]
    public void PackBits_EnforcesDecodedLimit() {
        var codec=new PackBitsCodec();
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,null,100);
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(new byte[] { 0x81,0x00 },context));
    }

    [Fact]
    public void Deflate_RoundTripsBothIdentifiers() {
        var data=RandomBytes(4096);
        foreach(var compression in new[] { TiffCompression.ADOBE_DEFLATE,TiffCompression.DEFLATE }) {
            var codec=new DeflateCodec(compression);
            var compressed=codec.Compress(data,TiffCodecContext.Empty);
            Assert.Equal(0x78,compressed[0]);
            Assert.Equal(0x9C,compressed[1]);
            Assert.Equal(data,codec.Decompress(compressed,TiffCodecContext.Empty));
        }
    }

    [Fact]
    public void Deflate_DecodesKnownZlibVector() {
        var codec=new DeflateCodec();
        var compressed=new byte[] { 0x78,0x9C,0xCB,0x48,0xCD,0xC9,0xC9,0x07,0x00,0x06,0x2C,0x02,0x15 };
        Assert.Equal(System.Text.Encoding.ASCII.GetBytes("hello"),codec.Decompress(compressed,TiffCodecContext.Empty));
    }

    [Fact]
    public void Deflate_InteroperatesWithDeflateStream() {
        var data=RandomBytes(5000);
        var codec=new DeflateCodec();
        var compressed=codec.Compress(data,TiffCodecContext.Empty);

        using(var input=new MemoryStream(compressed,2,compressed.Length-6,false))
        using(var deflate=new DeflateStream(input,CompressionMode.Decompress))
        using(var output=new MemoryStream()) {
            deflate.CopyTo(output);
            Assert.Equal(data,output.ToArray());
        }

        using(var manual=new MemoryStream()) {
            manual.WriteByte(0x78);
            manual.WriteByte(0x9C);
            using(var deflate=new DeflateStream(manual,CompressionLevel.Optimal,true)) {
                deflate.Write(data,0,data.Length);
            }
            var adler=Adler32(data);
            manual.WriteByte((byte)(adler>>24));
            manual.WriteByte((byte)(adler>>16));
            manual.WriteByte((byte)(adler>>8));
            manual.WriteByte((byte)adler);
            Assert.Equal(data,codec.Decompress(manual.ToArray(),TiffCodecContext.Empty));
        }
    }

    private static uint Adler32(byte[] data) {
        const uint mod=65521;
        uint a=1;
        uint b=0;
        foreach(var value in data) {
            a=(a+value)%mod;
            b=(b+a)%mod;
        }
        return (b<<16)|a;
    }

    [Fact]
    public void Deflate_RejectsInvalidChecksum() {
        var codec=new DeflateCodec();
        var compressed=codec.Compress(RandomBytes(256),TiffCodecContext.Empty);
        compressed[compressed.Length-1]^=0xFF;
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(compressed,TiffCodecContext.Empty));
    }

    [Fact]
    public void Deflate_EnforcesDecodedLimit() {
        var codec=new DeflateCodec();
        var compressed=codec.Compress(new byte[100000],TiffCodecContext.Empty);
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,null,1024);
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(compressed,context));
    }

    [Fact]
    public void Lzw_RoundTripsEmptyAndShortData() {
        var codec=new LzwCodec();
        Assert.Empty(codec.Decompress(codec.Compress(Array.Empty<byte>(),TiffCodecContext.Empty),TiffCodecContext.Empty));
        Assert.Equal(new byte[] { 42 },codec.Decompress(codec.Compress(new byte[] { 42 },TiffCodecContext.Empty),TiffCodecContext.Empty));
        Assert.Equal(new byte[] { 1,1,1,1 },codec.Decompress(codec.Compress(new byte[] { 1,1,1,1 },TiffCodecContext.Empty),TiffCodecContext.Empty));
    }

    [Fact]
    public void Lzw_RoundTripsLargeAndRepetitiveData() {
        var codec=new LzwCodec();
        var random=RandomBytes(100000);
        Assert.Equal(random,codec.Decompress(codec.Compress(random,TiffCodecContext.Empty),TiffCodecContext.Empty));

        var repetitive=new byte[200000];
        for(var i=0; i<repetitive.Length; i++) {
            repetitive[i]=(byte)(i%7);
        }
        Assert.Equal(repetitive,codec.Decompress(codec.Compress(repetitive,TiffCodecContext.Empty),TiffCodecContext.Empty));
    }

    [Fact]
    public void Lzw_RejectsTruncatedData() {
        var codec=new LzwCodec();
        var compressed=codec.Compress(RandomBytes(4096),TiffCodecContext.Empty);
        var truncated=new byte[compressed.Length/2];
        Array.Copy(compressed,truncated,truncated.Length);
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(truncated,TiffCodecContext.Empty));
    }

    [Fact]
    public void Lzw_EnforcesDecodedLimit() {
        var codec=new LzwCodec();
        var compressed=codec.Compress(new byte[100000],TiffCodecContext.Empty);
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,null,1024);
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(compressed,context));
    }

    [Fact]
    public void Predictor_AppliesHorizontalDifferencingForGrayscale() {
        var codec=new PackBitsCodec();
        var context=Context(TiffByteOrder.LittleEndian,
            (TiffTags.Predictor,2),
            (TiffTags.ImageWidth,4),
            (TiffTags.BitsPerSample,new[] { 8 }),
            (TiffTags.SamplesPerPixel,1),
            (TiffTags.PlanarConfiguration,1));
        var data=new byte[] { 10,12,15,20 };
        var compressed=codec.Compress(data,context);
        Assert.Equal(new byte[] { 10,2,3,5 },codec.Decompress(compressed,TiffCodecContext.Empty));
        Assert.Equal(data,codec.Decompress(compressed,context));
    }

    [Fact]
    public void Predictor_AppliesHorizontalDifferencingForRgb() {
        var codec=new PackBitsCodec();
        var context=Context(TiffByteOrder.LittleEndian,
            (TiffTags.Predictor,2),
            (TiffTags.ImageWidth,2),
            (TiffTags.BitsPerSample,new[] { 8,8,8 }),
            (TiffTags.SamplesPerPixel,3),
            (TiffTags.PlanarConfiguration,1));
        var data=new byte[] { 10,20,30,12,25,35 };
        var compressed=codec.Compress(data,context);
        Assert.Equal(new byte[] { 10,20,30,2,5,5 },codec.Decompress(compressed,TiffCodecContext.Empty));
        Assert.Equal(data,codec.Decompress(compressed,context));
    }

    [Fact]
    public void Predictor_AppliesHorizontalDifferencingFor16BitAndBigEndian() {
        var codec=new PackBitsCodec();
        var data=new byte[8];
        var values=new ushort[] { 1000,1005,1002,1100 };
        for(var i=0; i<values.Length; i++) {
            data[i*2]=(byte)(values[i]>>8);
            data[i*2+1]=(byte)values[i];
        }
        var context=Context(TiffByteOrder.BigEndian,
            (TiffTags.Predictor,2),
            (TiffTags.ImageWidth,4),
            (TiffTags.BitsPerSample,new[] { 16 }),
            (TiffTags.SamplesPerPixel,1),
            (TiffTags.PlanarConfiguration,1));
        var compressed=codec.Compress(data,context);
        Assert.Equal(data,codec.Decompress(compressed,context));
    }

    [Fact]
    public void Predictor_AppliesHorizontalDifferencingForPlanarSeparate() {
        var codec=new PackBitsCodec();
        var data=new byte[] { 0x03,0xE8,0x03,0xF2,0x07,0xD0,0x07,0xDC };
        var context=Context(TiffByteOrder.LittleEndian,
            (TiffTags.Predictor,2),
            (TiffTags.ImageWidth,2),
            (TiffTags.BitsPerSample,new[] { 16,16,16 }),
            (TiffTags.SamplesPerPixel,3),
            (TiffTags.PlanarConfiguration,2));
        var compressed=codec.Compress(data,context);
        Assert.Equal(data,codec.Decompress(compressed,context));
    }

    [Fact]
    public void Predictor_RequiresImageTags() {
        var codec=new PackBitsCodec();
        var context=Context(TiffByteOrder.LittleEndian,(TiffTags.Predictor,2));
        Assert.Throws<ArgumentException>(()=>codec.Compress(new byte[16],context));
    }

    [Fact]
    public void BuiltInCodecs_RejectRandomDataSafely() {
        var codecs=new ITiffCompressionCodec[] {
            new PackBitsCodec(),
            new LzwCodec(),
            new DeflateCodec()
        };
        var random=new Random(123456);
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,null,1024*1024);
        for(var iteration=0; iteration<200; iteration++) {
            var data=new byte[random.Next(0,256)];
            random.NextBytes(data);
            foreach(var codec in codecs) {
                try {
                    codec.Decompress(data,context);
                } catch(TiffFormatException) {
                } catch(NotSupportedException) {
                }
            }
        }
    }

    [Fact]
    public void Lzw_WithPredictor_RoundTripsThroughReaderAndWriter() {
        var context=Context(TiffByteOrder.LittleEndian,
            (TiffTags.Predictor,2),
            (TiffTags.ImageWidth,4),
            (TiffTags.BitsPerSample,new[] { 8 }),
            (TiffTags.SamplesPerPixel,1),
            (TiffTags.PlanarConfiguration,1));
        var data=new byte[] { 1,2,3,4,5,6,7,8 };

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var start=stream.Position;
        var handle=writer.WriteData(data,TiffCompression.LZW,context);
        var compressedLength=(int)(stream.Position-start);
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        Assert.Equal(data,reader.ReadData(handle,compressedLength,TiffCompression.LZW,context));
    }
}
