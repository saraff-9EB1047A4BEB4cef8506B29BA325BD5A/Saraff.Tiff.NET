using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class EndiannessTests {

    [Fact]
    public void BigEndian_RoundTripsInlineAndOutOfLineValues() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { ByteOrder=TiffByteOrder.BigEndian });
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(new byte[] { 1,2,3,4 });
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,(ushort)0x1234),
            Tag<ushort>.Create(TiffTags.BitsPerSample,(ushort)8,(ushort)8,(ushort)8),
            Tag<string>.Create(TiffTags.ImageDescription,"AB"),
            Tag<TiffRational>.Create(TiffTags.XResolution,new TiffRational(300,1)),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle),
            Tag<ushort>.Create(TiffTags.StripByteCounts,4)
        });
        writer.Flush();

        var bytes=stream.ToArray();
        Assert.Equal((byte)'M',bytes[0]);
        Assert.Equal((byte)'M',bytes[1]);
        Assert.Equal((byte)0,bytes[2]);
        Assert.Equal((byte)42,bytes[3]);

        stream.Position=0;
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(42,reader.TiffVersion);
        Assert.Equal(6,reader.ReadImageFileDirectory());
        var values=TiffTestHelper.ReadDirectory(reader).ToDictionary(item=>item.Tag,item=>item.Values);

        Assert.Equal((ushort)0x1234,values[TiffTags.ImageWidth][0]);
        Assert.Equal(new object?[] { (ushort)8,(ushort)8,(ushort)8 },values[TiffTags.BitsPerSample]);
        Assert.Equal("AB",values[TiffTags.ImageDescription][0]);
        Assert.Equal(new TiffRational(300,1),values[TiffTags.XResolution][0]);
        Assert.Equal(8u,values[TiffTags.StripOffsets][0]);
    }

    [Fact]
    public void LittleEndian_RoundTripsInlineValues() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,(ushort)0x1234),
            Tag<string>.Create(TiffTags.ImageDescription,"AB")
        });
        writer.Flush();

        var bytes=stream.ToArray();
        Assert.Equal((byte)'I',bytes[0]);
        Assert.Equal((byte)'I',bytes[1]);
        Assert.Equal((byte)42,bytes[2]);
        Assert.Equal((byte)0,bytes[3]);

        stream.Position=0;
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var values=TiffTestHelper.ReadDirectory(reader).ToDictionary(item=>item.Tag,item=>item.Values);
        Assert.Equal((ushort)0x1234,values[TiffTags.ImageWidth][0]);
        Assert.Equal("AB",values[TiffTags.ImageDescription][0]);
    }
}
