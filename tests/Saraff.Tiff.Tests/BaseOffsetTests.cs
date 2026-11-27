using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class BaseOffsetTests {

    [Fact]
    public void WriterAndReader_UseBaseOffset() {
        var prefix=Enumerable.Range(1,16).Select(value=>(byte)value).ToArray();
        var data=new byte[] { 9,8,7,6 };
        var stream=new MemoryStream();
        stream.Write(prefix,0,prefix.Length);

        var writer=TiffWriter.Create(stream,new TiffWriterOptions { BaseOffset=prefix.Length });
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(data);
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,2),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle),
            Tag<ushort>.Create(TiffTags.StripByteCounts,4)
        });
        writer.Flush();

        Assert.Equal(prefix,stream.ToArray().Take(prefix.Length).ToArray());

        stream.Position=0;
        using var reader=TiffReader.Create(stream,new TiffReaderOptions { BaseOffset=prefix.Length });
        reader.ReadHeader();
        Assert.Equal(42,reader.TiffVersion);
        Assert.Equal(3,reader.ReadImageFileDirectory());

        TiffHandle? readHandle=null;
        ITag? tag;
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
        Assert.Equal("00000008",readHandle!.ToString());
        Assert.Equal(data,reader.ReadData(readHandle,data.Length));
    }

    [Fact]
    public void Create_ValidatesBaseOffset() {
        using var empty=new MemoryStream();
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffReader.Create(empty,new TiffReaderOptions { BaseOffset=4 }));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffWriter.Create(empty,new TiffWriterOptions { BaseOffset=4 }));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffReader.Create(empty,new TiffReaderOptions { BaseOffset=-1 }));
        Assert.Throws<ArgumentOutOfRangeException>(()=>TiffWriter.Create(empty,new TiffWriterOptions { BaseOffset=-1 }));
    }
}
