using System;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class ValidationTests {

    private static MemoryStream CreateHeader(byte first,byte second,ushort version,uint ifdOffset) {
        var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) {
            writer.Write(first);
            writer.Write(second);
            writer.Write(version);
            writer.Write(ifdOffset);
        }
        stream.Position=0;
        return stream;
    }

    private static MemoryStream WriteByteTagFile(int valueCount) {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var values=new byte[valueCount];
        for(var i=0; i<values.Length; i++) {
            values[i]=(byte)(i+1);
        }
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<byte>.Create(TiffTags.ImageWidth,values)
        });
        writer.Flush();
        stream.Position=0;
        return stream;
    }

    [Fact]
    public void ReadHeader_RejectsInvalidMagic() {
        using var stream=CreateHeader((byte)'X',(byte)'X',42,8);
        using var reader=TiffReader.Create(stream);
        Assert.Throws<TiffFormatException>(()=>reader.ReadHeader());
    }

    [Fact]
    public void ReadHeader_RejectsUnsupportedVersion() {
        using var stream=CreateHeader((byte)'I',(byte)'I',41,8);
        using var reader=TiffReader.Create(stream);
        Assert.Throws<TiffFormatException>(()=>reader.ReadHeader());
    }

    [Fact]
    public void ReadHeader_RejectsBigTiff() {
        using var stream=CreateHeader((byte)'I',(byte)'I',43,16);
        using var reader=TiffReader.Create(stream);
        Assert.Throws<NotSupportedException>(()=>reader.ReadHeader());
    }

    [Fact]
    public void ReadHeader_RejectsEmptyStream() {
        using var stream=new MemoryStream();
        using var reader=TiffReader.Create(stream);
        Assert.Throws<TiffFormatException>(()=>reader.ReadHeader());
    }

    [Fact]
    public void ReadImageFileDirectory_RejectsTruncatedDirectory() {
        using var stream=CreateHeader((byte)'I',(byte)'I',42,8);
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Throws<TiffFormatException>(()=>reader.ReadImageFileDirectory());
    }

    [Fact]
    public void ReadImageFileDirectory_RejectsCyclicChain() {
        var stream=new MemoryStream();
        using(var writer=new BinaryWriter(stream,System.Text.Encoding.UTF8,true)) {
            writer.Write((byte)'I');
            writer.Write((byte)'I');
            writer.Write((ushort)42);
            writer.Write(8u);
            writer.Write((ushort)0);
            writer.Write(8u);
        }
        stream.Position=0;
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(0,reader.ReadImageFileDirectory());
        Assert.Null(reader.ReadTag());
        Assert.Throws<TiffFormatException>(()=>reader.ReadImageFileDirectory());
    }

    [Fact]
    public void ReadTag_RejectsTruncatedOutOfLineValue() {
        using var stream=WriteByteTagFile(5);
        stream.SetLength(26);
        stream.Position=0;
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(1,reader.ReadImageFileDirectory());
        Assert.Throws<TiffFormatException>(()=>reader.ReadTag());
    }

    [Fact]
    public void ReadTag_EnforcesMaxValueBytes() {
        using var stream=WriteByteTagFile(5);
        using var reader=TiffReader.Create(stream,new TiffReaderOptions { MaxValueBytes=4 });
        reader.ReadHeader();
        Assert.Equal(1,reader.ReadImageFileDirectory());
        Assert.Throws<TiffFormatException>(()=>reader.ReadTag());
    }

    [Fact]
    public void ReadImageFileDirectory_EnforcesMaxPages() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var page=writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,1)
        });
        writer.WriteImageFileDirectory(page,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,2)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream,new TiffReaderOptions { MaxPages=1 });
        reader.ReadHeader();
        Assert.Equal(1,reader.ReadImageFileDirectory());
        TiffTestHelper.ReadDirectory(reader);
        Assert.Throws<TiffFormatException>(()=>reader.ReadImageFileDirectory());
    }

    [Fact]
    public void ReadData_ValidatesHandleAndCount() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(new byte[] { 1,2,3,4 });
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle)
        });
        writer.Flush();

        using var reader=TiffReader.Create(stream);
        Assert.Equal(new byte[] { 1,2,3,4 },reader.ReadData(dataHandle,4));
        Assert.Throws<TiffFormatException>(()=>reader.ReadData(dataHandle,100));
        Assert.Throws<ArgumentOutOfRangeException>(()=>reader.ReadData(dataHandle,-1));

        dataHandle.Dispose();
        Assert.Throws<ArgumentException>(()=>reader.ReadData(dataHandle,4));
    }

    [Fact]
    public void ReadImageFileDirectoryAt_ValidatesCallOrderAndOffset() {
        using var stream=WriteByteTagFile(1);
        using var reader=TiffReader.Create(stream);
        Assert.Throws<InvalidOperationException>(()=>reader.ReadImageFileDirectoryAt(8));
        reader.ReadHeader();
        Assert.Throws<ArgumentOutOfRangeException>(()=>reader.ReadImageFileDirectoryAt(-1));
        Assert.Throws<TiffFormatException>(()=>reader.ReadImageFileDirectoryAt(0));
        Assert.Throws<TiffFormatException>(()=>reader.ReadImageFileDirectoryAt(long.MaxValue));
        Assert.Equal(1,reader.ReadImageFileDirectoryAt(8));
    }

    [Fact]
    public void Reader_EnforcesCallOrder() {
        using var stream=WriteByteTagFile(1);
        using var reader=TiffReader.Create(stream);
        Assert.Throws<InvalidOperationException>(()=>reader.ReadTag());
        reader.ReadHeader();
        Assert.Throws<InvalidOperationException>(()=>reader.ReadValue());
        Assert.Equal(1,reader.ReadImageFileDirectory());
        Assert.NotNull(reader.ReadTag());
        Assert.Throws<InvalidOperationException>(()=>reader.ReadTag());
        reader.ReadValue();
        Assert.Null(reader.ReadValue());
        Assert.Null(reader.ReadTag());
    }

    [Fact]
    public void Create_ValidatesArgumentsAndOptions() {
        Assert.Throws<ArgumentNullException>(()=>TiffReader.Create(null!));
        Assert.Throws<ArgumentNullException>(()=>TiffWriter.Create(null!));
        using var stream=new MemoryStream();
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffReader.Create(stream,new TiffReaderOptions { MaxValueBytes=0 }));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffWriter.Create(stream,new TiffWriterOptions { MaxValueBytes=0 }));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffWriter.Create(stream,new TiffWriterOptions { ByteOrder=(TiffByteOrder)999 }));
    }
}
