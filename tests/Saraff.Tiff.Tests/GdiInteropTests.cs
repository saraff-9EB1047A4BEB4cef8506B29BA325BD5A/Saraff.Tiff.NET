#if NET48
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class GdiInteropTests {

    [Fact]
    public void ReadsTiffProducedByGdiPlus() {
        using var bitmap=new Bitmap(4,3);
        using(var graphics=Graphics.FromImage(bitmap)) {
            graphics.Clear(Color.Red);
        }

        using var stream=new MemoryStream();
        bitmap.Save(stream,ImageFormat.Tiff);
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(42,reader.TiffVersion);
        Assert.True(reader.ReadImageFileDirectory()>0);
        var directory=TiffTestHelper.ReadDirectory(reader);
        var values=directory.ToDictionary(item=>item.Tag,item=>item.Values);

        Assert.Equal(4u,Convert.ToUInt32(values[TiffTags.ImageWidth][0]));
        Assert.Equal(3u,Convert.ToUInt32(values[TiffTags.ImageLength][0]));
        Assert.Equal(4u,Convert.ToUInt32(values[TiffTags.SamplesPerPixel][0]));
        Assert.Equal(2u,Convert.ToUInt32(values[TiffTags.PhotometricInterpretation][0]));
    }
}
#endif
