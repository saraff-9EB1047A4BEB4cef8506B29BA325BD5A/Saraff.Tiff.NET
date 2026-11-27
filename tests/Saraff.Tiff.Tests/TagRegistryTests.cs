using System;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

[TiffTag(TiffTags.PIXAR_FOVCOT)]
internal enum CustomPixarEnum:ushort {
    First=1,
    Second=2
}

internal enum UnannotatedEnum:ushort {
    First=1
}

public class TagRegistryTests {

    [Fact]
    public void TagRegistry_RegistersAnnotatedEnum() {
        TiffTagRegistry.Register(typeof(CustomPixarEnum));

        Assert.Equal(typeof(CustomPixarEnum),TiffTagRegistry.GetEnumType(TiffTags.PIXAR_FOVCOT));
        Assert.True(TiffTagRegistry.TryGetEnumType(TiffTags.PIXAR_FOVCOT,out var enumType));
        Assert.Equal(typeof(CustomPixarEnum),enumType);

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            new TestTag(TiffTags.PIXAR_FOVCOT,TiffDataType.TIFF_SHORT,typeof(ushort),(ushort)2)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var directory=TiffTestHelper.ReadDirectory(reader);

        Assert.Single(directory);
        Assert.Equal(CustomPixarEnum.Second,Assert.IsType<CustomPixarEnum>(directory[0].Values[0]));
    }

    [Fact]
    public void TagRegistry_ExposesBuiltInMappings() {
        Assert.Equal(typeof(TiffCompression),TiffTagRegistry.GetEnumType(TiffTags.Compression));
        Assert.Null(TiffTagRegistry.GetEnumType(TiffTags.OpiImageId));
    }

    [Fact]
    public void TagRegistry_RejectsConflictingAndInvalidMappings() {
        Assert.Throws<ArgumentException>(()=>TiffTagRegistry.Register(TiffTags.Compression,typeof(CustomPixarEnum)));
        Assert.Throws<ArgumentException>(()=>TiffTagRegistry.Register(typeof(string)));
        Assert.Throws<ArgumentException>(()=>TiffTagRegistry.Register(typeof(UnannotatedEnum)));
        Assert.Throws<ArgumentNullException>(()=>TiffTagRegistry.Register(null!));
    }
}
