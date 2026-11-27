using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class GoldenFileTests {

    private static void WriteEntry(BinaryWriter writer,ushort tag,ushort type,uint count,uint valueOrOffset) {
        writer.Write(tag);
        writer.Write(type);
        writer.Write(count);
        writer.Write(valueOrOffset);
    }

    private static byte[] CreateLittleEndianGoldenFile(out byte[] pixels) {
        pixels=Enumerable.Range(0,12).Select(value=>(byte)value).ToArray();
        var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) {
            writer.Write((byte)'I');
            writer.Write((byte)'I');
            writer.Write((ushort)42);
            writer.Write(8u);

            writer.Write((ushort)9);
            WriteEntry(writer,256,3,1,2);          // ImageWidth
            WriteEntry(writer,257,3,1,2);          // ImageLength
            WriteEntry(writer,258,3,3,122);        // BitsPerSample -> offset 122
            WriteEntry(writer,259,3,1,1);          // Compression = NONE
            WriteEntry(writer,262,3,1,2);          // Photometric = RGB
            WriteEntry(writer,273,4,1,128);        // StripOffsets -> pixel data at 128
            WriteEntry(writer,277,3,1,3);          // SamplesPerPixel
            WriteEntry(writer,278,3,1,2);          // RowsPerStrip
            WriteEntry(writer,279,4,1,12);         // StripByteCounts
            writer.Write(0u);                      // next IFD

            writer.Write((ushort)8);               // BitsPerSample values at 122
            writer.Write((ushort)8);
            writer.Write((ushort)8);
            writer.Write(pixels);                  // pixel data at 128
        }
        return stream.ToArray();
    }

    private static byte[] CreateBigEndianGoldenFile() {
        var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) {
            writer.Write((byte)'M');
            writer.Write((byte)'M');
            writer.Write(new byte[] { 0x00,0x2a });
            writer.Write(new byte[] { 0x00,0x00,0x00,0x08 });

            writer.Write(new byte[] { 0x00,0x02 });
            // ImageWidth (256), SHORT, 1, value 0x0102
            writer.Write(new byte[] { 0x01,0x00 });
            writer.Write(new byte[] { 0x00,0x03 });
            writer.Write(new byte[] { 0x00,0x00,0x00,0x01 });
            writer.Write(new byte[] { 0x01,0x02,0x00,0x00 });
            // ImageLength (257), SHORT, 1, value 0x0304
            writer.Write(new byte[] { 0x01,0x01 });
            writer.Write(new byte[] { 0x00,0x03 });
            writer.Write(new byte[] { 0x00,0x00,0x00,0x01 });
            writer.Write(new byte[] { 0x03,0x04,0x00,0x00 });
            writer.Write(new byte[] { 0x00,0x00,0x00,0x00 });
        }
        return stream.ToArray();
    }

    [Fact]
    public void ReadsHandBuiltLittleEndianFile() {
        var bytes=CreateLittleEndianGoldenFile(out var pixels);
        using var stream=new MemoryStream(bytes);
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(42,reader.TiffVersion);
        Assert.Equal(9,reader.ReadImageFileDirectory());

        var directory=TiffTestHelper.ReadDirectory(reader);
        var values=directory.ToDictionary(item=>item.Tag,item=>item.Values);
        Assert.Equal(new object?[] { (ushort)2 },values[TiffTags.ImageWidth]);
        Assert.Equal(new object?[] { (ushort)2 },values[TiffTags.ImageLength]);
        Assert.Equal(new object?[] { (ushort)8,(ushort)8,(ushort)8 },values[TiffTags.BitsPerSample]);
        Assert.Equal(TiffCompression.NONE,values[TiffTags.Compression][0]);
        Assert.Equal(TiffPhotoMetric.RGB,values[TiffTags.PhotometricInterpretation][0]);
        Assert.Equal(128u,values[TiffTags.StripOffsets][0]);
        Assert.Equal((ushort)3,values[TiffTags.SamplesPerPixel][0]);
        Assert.Equal((ushort)2,values[TiffTags.RowsPerStrip][0]);
        Assert.Equal(12u,values[TiffTags.StripByteCounts][0]);

        var bitsInfo=Assert.IsAssignableFrom<ITagInfo>(directory.Single(item=>item.Tag==TiffTags.BitsPerSample).TagObject);
        Assert.Equal(TiffDataType.TIFF_SHORT,bitsInfo.DataType);
        Assert.Equal(3,bitsInfo.Count);
    }

    [Fact]
    public void ReadsHandBuiltBigEndianFile() {
        var bytes=CreateBigEndianGoldenFile();
        using var stream=new MemoryStream(bytes);
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(42,reader.TiffVersion);
        Assert.Equal(2,reader.ReadImageFileDirectory());
        var values=TiffTestHelper.ReadDirectory(reader).ToDictionary(item=>item.Tag,item=>item.Values);
        Assert.Equal((ushort)0x0102,values[TiffTags.ImageWidth][0]);
        Assert.Equal((ushort)0x0304,values[TiffTags.ImageLength][0]);
    }

    [Fact]
    public void ReadsHandBuiltFileDataByOffset() {
        var bytes=CreateLittleEndianGoldenFile(out var pixels);
        using var stream=new MemoryStream(bytes);
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        TiffHandle? handle=null;
        ITag? tag;
        while((tag=reader.ReadTag())!=null) {
            if(tag.TagId==TiffTags.StripOffsets) {
                handle=reader.ReadHandle();
                Assert.Null(reader.ReadValue());
            } else {
                while(reader.ReadValue()!=null) {
                }
            }
        }
        Assert.NotNull(handle);
        Assert.Equal(pixels,reader.ReadData(handle!,pixels.Length));
    }
}
