using System;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class OwnershipTests {

    [Fact]
    public void Reader_LeaveOpenDefaultsToTrue() {
        var stream=new MemoryStream(new byte[] { 0x49,0x49,0x2a,0x00,0,0,0,0 });
        using(var reader=TiffReader.Create(stream)) {
            reader.ReadHeader();
        }
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void Reader_LeaveOpenFalseDisposesStream() {
        var stream=new MemoryStream(new byte[] { 0x49,0x49,0x2a,0x00,0,0,0,0 });
        using(var reader=TiffReader.Create(stream,new TiffReaderOptions { LeaveOpen=false })) {
            reader.ReadHeader();
        }
        Assert.False(stream.CanRead);
    }

    [Fact]
    public void Writer_LeaveOpenDefaultsToTrue() {
        var stream=new MemoryStream();
        using(var writer=TiffWriter.Create(stream)) {
            writer.WriteHeader();
        }
        Assert.True(stream.CanWrite);
    }

    [Fact]
    public void Writer_LeaveOpenFalseDisposesStream() {
        var stream=new MemoryStream();
        using(var writer=TiffWriter.Create(stream,new TiffWriterOptions { LeaveOpen=false })) {
            writer.WriteHeader();
        }
        Assert.False(stream.CanWrite);
    }

    [Fact]
    public void Writer_DoesNotDisposeTagHandles() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(new byte[] { 1,2,3,4 });
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle)
        });
        writer.Dispose();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        Assert.Equal(new byte[] { 1,2,3,4 },reader.ReadData(dataHandle,4));
    }

    [Fact]
    public void DisposedReader_ThrowsObjectDisposedException() {
        var stream=new MemoryStream(new byte[] { 0x49,0x49,0x2a,0x00,0,0,0,0 });
        var reader=TiffReader.Create(stream);
        reader.Dispose();
        Assert.Throws<ObjectDisposedException>(()=>reader.ReadHeader());
    }

    [Fact]
    public void DisposedWriter_ThrowsObjectDisposedException() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        writer.Dispose();
        Assert.Throws<ObjectDisposedException>(()=>writer.WriteHeader());
    }
}
