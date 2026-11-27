using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class FormatTests {

    [Fact]
    public void T4AndT6OptionsHaveDistinctTagIds() {
        Assert.Equal(292,(int)TiffTags.T4Options);
        Assert.Equal(293,(int)TiffTags.T6Options);
        Assert.NotEqual(TiffTags.T4Options,TiffTags.T6Options);
    }

    [Fact]
    public void Group6Options_RoundTripsAsEnum() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<TiffGroup6Options>.Create(TiffTags.T6Options,TiffGroup6Options.UNCOMPRESSED)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var directory=TiffTestHelper.ReadDirectory(reader);
        Assert.Single(directory);
        Assert.Equal(TiffTags.T6Options,directory[0].Tag);
        Assert.Equal(TiffGroup6Options.UNCOMPRESSED,Assert.IsType<TiffGroup6Options>(directory[0].Values[0]));
    }

    [Fact]
    public void Writer_EnforcesMaxValueBytes() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { MaxValueBytes=4 });
        var header=writer.WriteHeader();
        Assert.Throws<ArgumentException>(()=>writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<byte>.Create(TiffTags.ImageWidth,1,2,3,4,5)
        }));
    }
}
