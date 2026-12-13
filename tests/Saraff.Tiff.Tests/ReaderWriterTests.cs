using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class ReaderWriterTests {

    [Fact]
    public void RoundTrip_WritesAndReadsValuesAndMetadata() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(new byte[] { 1,2,3,4 });

        var tags=new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,2),
            Tag<ushort>.Create(TiffTags.ImageLength,2),
            Tag<ushort>.Create(TiffTags.BitsPerSample,8,8,8),
            Tag<TiffCompression>.Create(TiffTags.Compression,TiffCompression.NONE),
            Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation,TiffPhotoMetric.RGB),
            Tag<TiffGroup4Options>.Create(TiffTags.T4Options,TiffGroup4Options._2DENCODING),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle),
            Tag<ushort>.Create(TiffTags.SamplesPerPixel,3),
            Tag<ushort>.Create(TiffTags.RowsPerStrip,2),
            Tag<ushort>.Create(TiffTags.StripByteCounts,4),
            Tag<string>.Create(TiffTags.ImageDescription,"Saraff"),
            Tag<TiffRational>.Create(TiffTags.XResolution,new TiffRational(300,1))
        };

        writer.WriteImageFileDirectory(header,tags);
        writer.Flush();
        stream.Position=0;

        var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(42,reader.TiffVersion);
        Assert.Equal(tags.Count,reader.ReadImageFileDirectory());

        var directory=TiffTestHelper.ReadDirectory(reader);
        Assert.Equal(tags.Count,directory.Count);
        var values=directory.ToDictionary(item=>item.Tag,item=>item.Values);

        Assert.Equal(new object?[] { (ushort)2 },values[TiffTags.ImageWidth]);
        Assert.Equal(new object?[] { (ushort)8,(ushort)8,(ushort)8 },values[TiffTags.BitsPerSample]);
        Assert.Equal(TiffCompression.NONE,Assert.IsType<TiffCompression>(values[TiffTags.Compression][0]));
        Assert.Equal(TiffPhotoMetric.RGB,Assert.IsType<TiffPhotoMetric>(values[TiffTags.PhotometricInterpretation][0]));
        Assert.Equal(TiffGroup4Options._2DENCODING,Assert.IsType<TiffGroup4Options>(values[TiffTags.T4Options][0]));
        Assert.Equal(8u,Assert.IsType<uint>(values[TiffTags.StripOffsets][0]));
        Assert.Equal("Saraff",Assert.IsType<string>(values[TiffTags.ImageDescription][0]));
        var resolution=Assert.IsType<TiffRational>(values[TiffTags.XResolution][0]);
        Assert.Equal(300,resolution.Numerator);
        Assert.Equal(1,resolution.Denominator);

        var bitsInfo=Assert.IsAssignableFrom<ITagInfo>(directory.Single(item=>item.Tag==TiffTags.BitsPerSample).TagObject);
        Assert.Equal(TiffDataType.TIFF_SHORT,bitsInfo.DataType);
        Assert.Equal(typeof(ushort),bitsInfo.ItemType);
        Assert.Equal(3,bitsInfo.Count);

        var descriptionInfo=Assert.IsAssignableFrom<ITagInfo>(directory.Single(item=>item.Tag==TiffTags.ImageDescription).TagObject);
        Assert.Equal(TiffDataType.TIFF_ASCII,descriptionInfo.DataType);
        Assert.Equal(typeof(string),descriptionInfo.ItemType);
        Assert.Equal(7,descriptionInfo.Count);
    }

    [Fact]
    public void RoundTrip_HandlesInlineAndOutOfLineValues() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var tags=new Collection<ITag> {
            Tag<byte>.Create(TiffTags.ImageWidth,1,2,3,4),
            Tag<byte>.Create(TiffTags.ImageLength,1,2,3,4,5),
            Tag<ushort>.Create(TiffTags.BitsPerSample,1,2),
            Tag<ushort>.Create(TiffTags.SamplesPerPixel,1,2,3)
        };
        writer.WriteImageFileDirectory(header,tags);
        writer.Flush();
        stream.Position=0;

        var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(4,reader.ReadImageFileDirectory());
        var values=TiffTestHelper.ReadDirectory(reader).ToDictionary(item=>item.Tag,item=>item.Values);

        Assert.Equal(new object?[] { (byte)1,(byte)2,(byte)3,(byte)4 },values[TiffTags.ImageWidth]);
        Assert.Equal(new object?[] { (byte)1,(byte)2,(byte)3,(byte)4,(byte)5 },values[TiffTags.ImageLength]);
        Assert.Equal(new object?[] { (ushort)1,(ushort)2 },values[TiffTags.BitsPerSample]);
        Assert.Equal(new object?[] { (ushort)1,(ushort)2,(ushort)3 },values[TiffTags.SamplesPerPixel]);
    }

    [Fact]
    public void RoundTrip_ReadsMultiplePages() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();

        var data1=writer.WriteData(new byte[] { 1,2,3,4 });
        var page1=writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,2),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,data1),
            Tag<ushort>.Create(TiffTags.StripByteCounts,4)
        });

        var data2=writer.WriteData(new byte[] { 5,6,7,8 });
        writer.WriteImageFileDirectory(page1,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,2),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,data2),
            Tag<ushort>.Create(TiffTags.StripByteCounts,4)
        });
        writer.Flush();
        stream.Position=0;

        var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(3,reader.ReadImageFileDirectory());
        var first=TiffTestHelper.ReadDirectory(reader);
        Assert.Equal(3,reader.ReadImageFileDirectory());
        var second=TiffTestHelper.ReadDirectory(reader);
        Assert.Equal(0,reader.ReadImageFileDirectory());

        Assert.Equal((ushort)2,first[0].Values[0]);
        Assert.Equal((ushort)2,second[0].Values[0]);
        Assert.NotEqual(first[1].Values[0],second[1].Values[0]);
    }

    [Fact]
    public void ReadHandle_ReturnsDataHandle() {
        var data=new byte[] { 10,20,30,40 };
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(data);
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle),
            Tag<ushort>.Create(TiffTags.StripByteCounts,4)
        });
        writer.Flush();
        stream.Position=0;

        var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        ITag? tag;
        TiffHandle? readHandle=null;
        while((tag=reader.ReadTag())!=null) {
            if(tag.TagId==TiffTags.StripOffsets) {
                readHandle=reader.ReadHandle();
                Assert.Null(reader.ReadValue());
            } else {
                while(reader.ReadValue()!=null) {
                }
            }
        }

        Assert.NotNull(readHandle);
        Assert.Equal(data,reader.ReadData(readHandle!,data.Length));
    }

    [Fact]
    public void Writer_RejectsDuplicateTagsAndNonValueTags() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();

        var duplicate=new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,1),
            Tag<ushort>.Create(TiffTags.ImageWidth,2)
        };
        Assert.Throws<ArgumentException>(()=>writer.WriteImageFileDirectory(header,duplicate));

        var notValues=new Collection<ITag> {
            new TagOnly(TiffTags.ImageWidth)
        };
        Assert.Throws<ArgumentException>(()=>writer.WriteImageFileDirectory(header,notValues));
    }

    [Fact]
    public void Writer_AcceptsCustomTagValues() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            new TestTag(TiffTags.SubIfd,TiffDataType.TIFF_IFD,typeof(uint),8u)
        });
        writer.Flush();
        stream.Position=0;

        var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var directory=TiffTestHelper.ReadDirectory(reader);
        Assert.Single(directory);
        Assert.Equal(TiffTags.SubIfd,directory[0].Tag);
        Assert.Equal(8u,Assert.IsType<uint>(directory[0].Values[0]));
        var info=Assert.IsAssignableFrom<ITagInfo>(directory[0].TagObject);
        Assert.Equal(TiffDataType.TIFF_IFD,info.DataType);
    }

    [Fact]
    public void Tag_ReportsAsciiByteCount() {
        var tag=Tag<string>.Create(TiffTags.ImageDescription,"AB");
        Assert.Equal(3,tag.Count);
        Assert.Equal(TiffDataType.TIFF_ASCII,tag.DataType);
        Assert.Equal(typeof(string),tag.ItemType);
        Assert.Equal(new object[] { "AB" },tag.GetValues());
    }

    [Fact]
    public void RoundTrip_SupportsHandleArraysAndCharAscii() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var first=writer.WriteData(new byte[] { 1 });
        var second=writer.WriteData(new byte[] { 2 });
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,first,second),
            Tag<char>.Create(TiffTags.ImageDescription,'A','B'),
            Tag<ushort>.Create(TiffTags.StripByteCounts,1,1)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var values=TiffTestHelper.ReadDirectory(reader).ToDictionary(item=>item.Tag,item=>item.Values);
        Assert.Equal(2,values[TiffTags.StripOffsets].Count);
        Assert.Equal("AB",values[TiffTags.ImageDescription][0]);
    }

    [Fact]
    public void RoundTrip_SupportsSignedRationalCustomTag() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            new TestTag(TiffTags.XResolution,TiffDataType.TIFF_SRATIONAL,typeof(TiffRational),new TiffRational(-1,2))
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var directory=TiffTestHelper.ReadDirectory(reader);
        Assert.Single(directory);
        Assert.Equal(new TiffRational(-1,2),directory[0].Values[0]);
    }

    [Fact]
    public void ReadImageFileDirectoryAt_ReadsDirectoryByOffset() {
        var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) {
            writer.Write((byte)'I');
            writer.Write((byte)'I');
            writer.Write((ushort)42);
            writer.Write(8u);
            writer.Write((ushort)1);
            writer.Write((ushort)TiffTags.SubIfd);
            writer.Write((ushort)TiffDataType.TIFF_IFD);
            writer.Write(1u);
            writer.Write(26u);
            writer.Write(0u);
            writer.Write((ushort)1);
            writer.Write((ushort)TiffTags.ImageWidth);
            writer.Write((ushort)TiffDataType.TIFF_SHORT);
            writer.Write(1u);
            writer.Write((ushort)99);
            writer.Write((ushort)0);
            writer.Write(0u);
        }
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(1,reader.ReadImageFileDirectory());
        var subIfd=reader.ReadTag();
        Assert.NotNull(subIfd);
        Assert.Equal(TiffTags.SubIfd,subIfd.TagId);
        Assert.Equal(26u,Assert.IsType<uint>(reader.ReadValue()));
        Assert.Null(reader.ReadValue());
        Assert.Null(reader.ReadTag());

        Assert.Equal(1,reader.ReadImageFileDirectoryAt(26));
        var width=reader.ReadTag();
        Assert.NotNull(width);
        Assert.Equal(TiffTags.ImageWidth,width.TagId);
        Assert.Equal((ushort)99,reader.ReadValue());
        Assert.Null(reader.ReadValue());
        Assert.Null(reader.ReadTag());

        Assert.Equal(1,reader.ReadImageFileDirectoryAt(26));
        Assert.Equal(TiffTags.ImageWidth,reader.ReadTag()!.TagId);
    }
}

