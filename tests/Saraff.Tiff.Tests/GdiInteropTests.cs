#if NET48
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Compression;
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

    [Fact]
    public void LzwEncoder_IsReadableByGdiPlus() {
        const int width=64;
        const int height=64;
        var pixels=new byte[width*height*3];
        var random=new Random(7);
        random.NextBytes(pixels);

        var codec=new LzwCodec();
        var compressed=codec.Compress(pixels,TiffCodecContext.Empty);

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var dataHandle=writer.WriteData(compressed);
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,width),
            Tag<ushort>.Create(TiffTags.ImageLength,height),
            Tag<ushort>.Create(TiffTags.BitsPerSample,8,8,8),
            Tag<TiffCompression>.Create(TiffTags.Compression,TiffCompression.LZW),
            Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation,TiffPhotoMetric.RGB),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,dataHandle),
            Tag<ushort>.Create(TiffTags.SamplesPerPixel,3),
            Tag<ushort>.Create(TiffTags.RowsPerStrip,height),
            Tag<uint>.Create(TiffTags.StripByteCounts,(uint)compressed.Length),
            Tag<ushort>.Create(TiffTags.PlanarConfiguration,1),
            Tag<TiffRational>.Create(TiffTags.XResolution,new TiffRational(72,1)),
            Tag<TiffRational>.Create(TiffTags.YResolution,new TiffRational(72,1)),
            Tag<TiffResolutionUnit>.Create(TiffTags.ResolutionUnit,TiffResolutionUnit.INCH)
        });
        writer.Flush();
        stream.Position=0;

        using var bitmap=new Bitmap(stream);
        Assert.Equal(width,bitmap.Width);
        Assert.Equal(height,bitmap.Height);
        for(var y=0; y<height; y++) {
            for(var x=0; x<width; x++) {
                var expectedOffset=(y*width+x)*3;
                var color=bitmap.GetPixel(x,y);
                Assert.Equal(pixels[expectedOffset],color.R);
                Assert.Equal(pixels[expectedOffset+1],color.G);
                Assert.Equal(pixels[expectedOffset+2],color.B);
            }
        }
    }

    [Fact]
    public void LzwDecoder_ReadsGdiPlusFile() {
        const int width=64;
        const int height=64;
        var expected=new byte[width*height*3];
        using(var bitmap=new Bitmap(width,height,PixelFormat.Format24bppRgb)) {
            var random=new Random(11);
            for(var y=0; y<height; y++) {
                for(var x=0; x<width; x++) {
                    var color=Color.FromArgb(random.Next(256),random.Next(256),random.Next(256));
                    bitmap.SetPixel(x,y,color);
                    var offset=(y*width+x)*3;
                    expected[offset]=color.R;
                    expected[offset+1]=color.G;
                    expected[offset+2]=color.B;
                }
            }

            using var source=new MemoryStream();
            var encoder=ImageCodecInfo.GetImageEncoders().First(item=>item.FormatID==ImageFormat.Tiff.Guid);
            using(var parameters=new EncoderParameters(1)) {
                parameters.Param[0]=new EncoderParameter(Encoder.Compression,(long)EncoderValue.CompressionLZW);
                bitmap.Save(source,encoder,parameters);
            }
            source.Position=0;

            using var reader=TiffReader.Create(source);
            reader.ReadHeader();
            reader.ReadImageFileDirectory();
            var values=new Dictionary<TiffTags,List<object>>();
            var stripHandles=new List<TiffHandle>();
            ITag? tag;
            while((tag=reader.ReadTag())!=null) {
                if(tag.TagId==TiffTags.StripOffsets) {
                    TiffHandle? handle;
                    while((handle=reader.ReadHandle())!=null) {
                        stripHandles.Add(handle);
                    }
                } else {
                    var list=new List<object>();
                    object? value;
                    while((value=reader.ReadValue())!=null) {
                        list.Add(value);
                    }
                    values[tag.TagId]=list;
                }
            }

            Assert.Equal(TiffCompression.LZW,Assert.IsType<TiffCompression>(values[TiffTags.Compression][0]));
            Assert.Equal(width,Convert.ToInt32(values[TiffTags.ImageWidth][0]));
            Assert.Equal(height,Convert.ToInt32(values[TiffTags.ImageLength][0]));
            Assert.Equal(3,Convert.ToInt32(values[TiffTags.SamplesPerPixel][0]));

            var contextTags=new Dictionary<TiffTags,object>();
            foreach(var entry in values) {
                contextTags[entry.Key]=entry.Value.ToArray();
            }
            var context=new TiffCodecContext(TiffByteOrder.LittleEndian,contextTags);
            var codec=new LzwCodec();
            var decoded=new List<byte>();
            var counts=values[TiffTags.StripByteCounts];
            for(var i=0; i<stripHandles.Count; i++) {
                var count=Convert.ToInt32(counts[i]);
                decoded.AddRange(codec.Decompress(reader.ReadData(stripHandles[i],count),context));
            }

            Assert.Equal(expected,decoded.Take(expected.Length).ToArray());
        }
    }
}
#endif
