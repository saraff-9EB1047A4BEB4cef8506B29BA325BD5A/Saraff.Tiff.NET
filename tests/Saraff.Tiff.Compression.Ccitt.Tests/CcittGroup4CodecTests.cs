using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt.Tests;

public class CcittGroup4CodecTests {

    private const string GoldenTiff=
        "SUkqAF4AAAAzFJhmY/0v0v0uZimYtL/S/0v7k1FMxTMUzGaBv/RHX+l/0v+l/0v+l/vMxTMUzGaC/RHX9L/S/0v9L/S/vk1FMxTMZoL+iOv9L/pf9L/pf9L/fgAgAg0A/gAEAAEAAAAAAAAAAAEEAAEAAABAAAAAAQEEAAEAAAAgAAAAAgEDAAEAAAABAAAAAwEDAAEAAAAEAAAABgEDAAEAAAAAAAAAEQEEAAEAAAAIAAAAFQEDAAEAAAABAAAAFgEEAAEAAAAgAAAAFwEEAAEAAABWAAAAGgEFAAEAAAAAAQAAGwEFAAEAAAAIAQAAKAEDAAEAAAACAAAAAAAAAAB3AQDoAwAAAHcBAOgDAAA=";

    private const string GoldenStrip=
        "MxSYZmP9L9L9LmYpmLS/0v9L+5NRTMUzFMxmgb/0R1/pf9L/pf9L/pf7zMUzFMxmgv0R1/S/0v9L/S/0v75NRTMUzGaC/ojr/S/6X/S/6X/S/34AIAI=";

    private const string GoldenDecoded=
        "AP8AAAAPAP4A/wAAAA8A/QD/AAAADwD7AP8AAAAPAPcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8Af/8A/wD/AP4A/wD/AP8A/QD/AP8A/wD7AP8A/wD/APcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8AfwAA/wD/AP4A/wD/AP8A/QD/AP8A/wD7AP8A/wD/APcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8AfwD//wD/AP4A/wD/AP8A/QD/AP8A/wD7AP8A/wD/APcA/wD/AP8A7wD/AP8A/wDfAP8A/wD/AL8A/wD/AP8AfwD/AA==";

    public static IEnumerable<object[]> SmallGoldens => new[] {
        new object[] { 7,3,"I+CVJJaSUAEAEA==","bNq2" },
        new object[] { 9,9,"L4JUkqSS0kopJUkqSS0kopJQAQAQ","MwBmAMyAmYAzAGYAzICZgDMA" },
        new object[] {
            1728,1,
            "MxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFMxTMUzFABAB",
            "AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/AP8A/wD/"
        }
    };

    [Theory]
    [MemberData(nameof(SmallGoldens))]
    public void DecodesSmallGoldens(int width,int rows,string compressed,string expected) {
        var codec=new CcittGroup4Codec();
        var context=this.CreateContext(width:width,rows:rows,rowsPerStrip:rows,imageLength:rows);
        var decoded=codec.Decompress(Convert.FromBase64String(compressed),context);
        Assert.Equal(Convert.FromBase64String(expected),decoded);
    }

    [Fact]
    public void DecodesGoldenStrip() {
        var codec=new CcittGroup4Codec();
        var decoded=codec.Decompress(Convert.FromBase64String(GoldenStrip),this.CreateContext());
        Assert.Equal(Convert.FromBase64String(GoldenDecoded),decoded);
    }

    [Fact]
    public void DecodesGoldenTiffThroughReader() {
        var registry=CcittCodecs.CreateRegistry();
        using var stream=new MemoryStream(Convert.FromBase64String(GoldenTiff));
        using var reader=TiffReader.Create(stream,new TiffReaderOptions { Codecs=registry });
        var (tags,offsets,counts)=ReadDirectory(reader);

        var rows=Convert.ToInt32(Single(tags[TiffTags.ImageLength]));
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(rows,0));
        var decoded=reader.ReadData(offsets[0],counts[0],TiffCompression.CCITTFAX4,context);

        Assert.Equal(Convert.FromBase64String(GoldenDecoded),decoded);
    }

    [Fact]
    public void DecodesMultiStripTiffWithBlockInfo() {
        var compressed=Convert.FromBase64String(GoldenStrip);
        var expected=Convert.FromBase64String(GoldenDecoded);
        var stream=new MemoryStream();

        using(var writer=TiffWriter.Create(stream)) {
            var header=writer.WriteHeader();
            var first=writer.WriteData(compressed);
            var second=writer.WriteData(compressed);
            writer.WriteImageFileDirectory(header,new Collection<ITag> {
                Tag<ushort>.Create(TiffTags.ImageWidth,64),
                Tag<ushort>.Create(TiffTags.ImageLength,64),
                Tag<ushort>.Create(TiffTags.BitsPerSample,1),
                Tag<TiffCompression>.Create(TiffTags.Compression,TiffCompression.CCITTFAX4),
                Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation,TiffPhotoMetric.WhiteIsZero),
                Tag<TiffHandle>.Create(TiffTags.StripOffsets,first,second),
                Tag<ushort>.Create(TiffTags.SamplesPerPixel,1),
                Tag<ushort>.Create(TiffTags.RowsPerStrip,32),
                Tag<uint>.Create(TiffTags.StripByteCounts,(uint)compressed.Length,(uint)compressed.Length)
            });
            writer.Flush();
        }

        stream.Position=0;
        var registry=CcittCodecs.CreateRegistry();
        using var reader=TiffReader.Create(stream,new TiffReaderOptions { Codecs=registry });
        var (tags,offsets,counts)=ReadDirectory(reader);

        var rowsPerStrip=Convert.ToInt32(Single(tags[TiffTags.RowsPerStrip]));
        var imageLength=Convert.ToInt32(Single(tags[TiffTags.ImageLength]));
        var decoded=new List<byte>();
        for(var i=0; i<offsets.Count; i++) {
            var rows=Math.Min(rowsPerStrip,imageLength-i*rowsPerStrip);
            var context=new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(rows,i));
            decoded.AddRange(reader.ReadData(offsets[i],counts[i],TiffCompression.CCITTFAX4,context));
        }

        Assert.Equal(2,offsets.Count);
        Assert.Equal(expected.Concat(expected).ToArray(),decoded.ToArray());
    }

    [Fact]
    public void DecodesWithLsbFirstFillOrderAndMirrorsOutputBits() {
        var codec=new CcittGroup4Codec();
        var reversed=Convert.FromBase64String(GoldenStrip).Select(ReverseBits).ToArray();
        var expected=Convert.FromBase64String(GoldenDecoded).Select(ReverseBits).ToArray();
        var decoded=codec.Decompress(reversed,this.CreateContext(fillOrder:2));
        Assert.Equal(expected,decoded);
    }

    [Fact]
    public void BlackIsZeroKeepsRawSamplePolarity() {
        var codec=new CcittGroup4Codec();
        var expected=Convert.FromBase64String(GoldenDecoded);

        var decoded=codec.Decompress(
            Convert.FromBase64String(GoldenStrip),
            this.CreateContext(photometric:(int)TiffPhotoMetric.BlackIsZero));

        Assert.Equal(expected,decoded);
    }

    [Fact]
    public void SingleStripWithoutBlockInfoUsesImageLength() {
        var codec=new CcittGroup4Codec();
        var decoded=codec.Decompress(
            Convert.FromBase64String(GoldenStrip),
            this.CreateContext(includeBlock:false,rowsPerStrip:32,imageLength:32));
        Assert.Equal(Convert.FromBase64String(GoldenDecoded),decoded);

        var withoutRowsPerStrip=codec.Decompress(
            Convert.FromBase64String(GoldenStrip),
            this.CreateContext(includeBlock:false,rowsPerStrip:0,imageLength:32));
        Assert.Equal(Convert.FromBase64String(GoldenDecoded),withoutRowsPerStrip);
    }

    [Fact]
    public void RejectsMultiStripWithoutBlockInfo() {
        var codec=new CcittGroup4Codec();
        var context=this.CreateContext(includeBlock:false,rowsPerStrip:16,imageLength:32);
        Assert.Throws<ArgumentException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),context));
    }

    [Fact]
    public void RejectsInconsistentBlockInfo() {
        var codec=new CcittGroup4Codec();

        var outsideImage=this.CreateContext(rows:32,stripIndex:1,rowsPerStrip:16,imageLength:32);
        Assert.Throws<ArgumentException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),outsideImage));

        var aboveRowsPerStrip=this.CreateContext(rows:17,rowsPerStrip:16,imageLength:16);
        Assert.Throws<ArgumentException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),aboveRowsPerStrip));
    }

    [Fact]
    public void RejectsInvalidWidth() {
        var codec=new CcittGroup4Codec();
        var context=this.CreateContext(width:0);
        Assert.Throws<ArgumentException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),context));
    }

    [Fact]
    public void RejectsNonBilevelData() {
        var codec=new CcittGroup4Codec();
        var data=Convert.FromBase64String(GoldenStrip);

        Assert.Throws<NotSupportedException>(()=>codec.Decompress(data,this.CreateContext(bitsPerSample:8)));
        Assert.Throws<NotSupportedException>(()=>codec.Decompress(data,this.CreateContext(samplesPerPixel:2)));
    }

    [Fact]
    public void RejectsUnsupportedPhotometricInterpretation() {
        var codec=new CcittGroup4Codec();
        var context=this.CreateContext(photometric:(int)TiffPhotoMetric.RGB);
        Assert.Throws<NotSupportedException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),context));
    }

    [Fact]
    public void RejectsInvalidFillOrder() {
        var codec=new CcittGroup4Codec();
        var context=this.CreateContext(fillOrder:3);
        Assert.Throws<ArgumentException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),context));
    }

    [Fact]
    public void RejectsTruncatedData() {
        var codec=new CcittGroup4Codec();
        var truncated=Convert.FromBase64String(GoldenStrip).Take(10).ToArray();
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(truncated,this.CreateContext()));
    }

    [Fact]
    public void EnforcesDecodedLimit() {
        var codec=new CcittGroup4Codec();
        var context=this.CreateContext(maxDecodedBytes:100);
        Assert.Throws<TiffFormatException>(()=>codec.Decompress(Convert.FromBase64String(GoldenStrip),context));
    }

    [Fact]
    public void EncoderRoundTripsGoldenStrip() {
        var codec=new CcittGroup4Codec();
        var raw=Convert.FromBase64String(GoldenDecoded);
        var compressed=codec.Compress(raw,this.CreateContext());
        Assert.NotEmpty(compressed);
        Assert.Equal(raw,codec.Decompress(compressed,this.CreateContext()));
    }

    [Fact]
    public void EncoderWritesEndOfFacsimileBlock() {
        var codec=new CcittGroup4Codec();
        var raw=Convert.FromBase64String(GoldenDecoded);
        var encoded=codec.Compress(raw,this.CreateContext());
        Assert.True(EndsWithEofb(encoded));
    }

    [Fact]
    public void EncoderRoundTripsFillOrderAndPhotometricCombinations() {
        var codec=new CcittGroup4Codec();
        var raw=Convert.FromBase64String(GoldenDecoded);
        foreach(var fillOrder in new[] { 1,2 }) {
            foreach(var photometric in new[] { 0,1 }) {
                var context=this.CreateContext(fillOrder:fillOrder,photometric:photometric);
                var compressed=codec.Compress(raw,context);
                Assert.Equal(raw,codec.Decompress(compressed,context));
            }
        }
    }

    [Fact]
    public void EncoderRejectsWrongDataLength() {
        var codec=new CcittGroup4Codec();
        Assert.Throws<ArgumentException>(()=>codec.Compress(new byte[1],this.CreateContext()));
    }

    [Fact]
    public void RegistryRegistrationIsExplicitAndCoversT6Alias() {
        Assert.False(new TiffCodecRegistry().Contains(TiffCompression.CCITTFAX4));

        var registry=new TiffCodecRegistry();
        CcittCodecs.Register(registry);

        Assert.True(registry.Contains(TiffCompression.CCITTRLE));
        Assert.True(registry.Contains(TiffCompression.CCITTRLEW));
        Assert.True(registry.Contains(TiffCompression.CCITTFAX3));
        Assert.True(registry.Contains(TiffCompression.CCITTFAX4));
        Assert.True(registry.Contains(TiffCompression.CCITT_T6));
        Assert.IsType<CcittRleCodec>(registry.Get(TiffCompression.CCITTRLE));
        Assert.IsType<CcittRleCodec>(registry.Get(TiffCompression.CCITTRLEW));
        Assert.IsType<CcittGroup3Codec>(registry.Get(TiffCompression.CCITTFAX3));
        Assert.IsType<CcittGroup4Codec>(registry.Get(TiffCompression.CCITTFAX4));

        var created=CcittCodecs.CreateRegistry();
        Assert.True(created.Contains(TiffCompression.CCITTFAX4));
        Assert.True(created.Contains(TiffCompression.LZW));

        Assert.Throws<ArgumentNullException>(()=>CcittCodecs.Register(null!));
    }

    private TiffCodecContext CreateContext(
        int width=64,
        int rows=32,
        int stripIndex=0,
        int fillOrder=1,
        int photometric=(int)TiffPhotoMetric.WhiteIsZero,
        int rowsPerStrip=32,
        int imageLength=32,
        int bitsPerSample=1,
        int samplesPerPixel=1,
        bool includeBlock=true,
        int maxDecodedBytes=0) {

        var tags=new Dictionary<TiffTags,object> {
            [TiffTags.ImageWidth]=width,
            [TiffTags.ImageLength]=imageLength,
            [TiffTags.RowsPerStrip]=rowsPerStrip,
            [TiffTags.BitsPerSample]=new[] { bitsPerSample },
            [TiffTags.SamplesPerPixel]=samplesPerPixel,
            [TiffTags.FillOrder]=fillOrder,
            [TiffTags.PhotometricInterpretation]=photometric
        };

        return includeBlock
            ?new TiffCodecContext(TiffByteOrder.LittleEndian,tags,maxDecodedBytes,new TiffCodecBlockInfo(rows,stripIndex))
            :new TiffCodecContext(TiffByteOrder.LittleEndian,tags,maxDecodedBytes);
    }

    private static (Dictionary<TiffTags,object> Tags,List<TiffHandle> Offsets,List<long> Counts) ReadDirectory(TiffReader reader) {
        reader.ReadHeader();
        reader.ReadImageFileDirectory();

        var tags=new Dictionary<TiffTags,object>();
        var offsets=new List<TiffHandle>();
        ITag? tag;
        while((tag=reader.ReadTag())!=null) {
            if(tag.TagId==TiffTags.StripOffsets) {
                TiffHandle? handle;
                while((handle=reader.ReadHandle())!=null) {
                    offsets.Add(handle);
                }
            } else {
                var values=new List<object>();
                object? value;
                while((value=reader.ReadValue())!=null) {
                    values.Add(value);
                }
                tags[tag.TagId]=values.Count==1?values[0]:values.ToArray();
            }
        }

        var counts=new List<long>();
        var rawCounts=tags[TiffTags.StripByteCounts];
        var countValues=rawCounts is Array array?array:new object[] { rawCounts };
        foreach(var value in countValues) {
            counts.Add(Convert.ToInt64(value));
        }

        return (tags,offsets,counts);
    }

    private static object Single(object value) {
        return value is Array array&&array.Length>0?array.GetValue(0)!:value;
    }

    private static bool EndsWithEofb(byte[] data) {
        var lastBit=-1;
        for(var bit=data.Length*8-1; bit>=0; bit--) {
            if(((data[bit>>3]>>(7-(bit&7)))&1)!=0) {
                lastBit=bit;
                break;
            }
        }
        if(lastBit<23) {
            return false;
        }

        var code=0;
        for(var bit=lastBit-23; bit<=lastBit; bit++) {
            code=(code<<1)|((data[bit>>3]>>(7-(bit&7)))&1);
        }
        return code==0b000000000001000000000001;
    }

    private static byte ReverseBits(byte value) {
        var result=0;
        for(var bit=0; bit<8; bit++) {
            if((value&(1<<bit))!=0) {
                result|=1<<(7-bit);
            }
        }
        return (byte)result;
    }
}
