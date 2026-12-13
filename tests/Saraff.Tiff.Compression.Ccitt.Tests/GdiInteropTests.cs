#if NET48
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Saraff.Tiff;
using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt.Tests;

public class GdiInteropTests {

    private const int Width=64;

    private const int Height=32;

    [Fact]
    public void Group4EncoderAndDecoderInteropWithGdiPlus() {
        using var bitmap=CreateBitmap();
        var gdiTiff=SaveTiff(bitmap,EncoderValue.CompressionCCITT4);
        using var gdiBitmap=new Bitmap(new MemoryStream(gdiTiff));

        var raw=DecodeTiff(gdiTiff,new CcittGroup4Codec());
        Assert.Equal(0,CountMismatches(raw,gdiBitmap));

        var context=CreateContext(gdiTiff);
        var compressed=new CcittGroup4Codec().Compress(raw,context);
        var ourTiff=WriteTiff(compressed,TiffCompression.CCITTFAX4,0);
        using var ourBitmap=new Bitmap(new MemoryStream(ourTiff));
        Assert.Equal(0,CountMismatches(raw,ourBitmap));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Group3EncoderInteropWithGdiPlus(int t4Options) {
        using var bitmap=CreateBitmap();
        var gdiTiff=SaveTiff(bitmap,EncoderValue.CompressionCCITT4);
        using var gdiBitmap=new Bitmap(new MemoryStream(gdiTiff));

        var raw=DecodeTiff(gdiTiff,new CcittGroup4Codec());
        var context=CreateContext(gdiTiff,t4Options);
        var compressed=new CcittGroup3Codec().Compress(raw,context);
        var ourTiff=WriteTiff(compressed,TiffCompression.CCITTFAX3,t4Options);
        using var ourBitmap=new Bitmap(new MemoryStream(ourTiff));
        Assert.Equal(0,CountMismatches(raw,ourBitmap));
    }

    [Fact]
    public void Group3DecoderInteropWithGdiPlus() {
        using var bitmap=CreateBitmap();
        var gdiTiff=SaveTiff(bitmap,EncoderValue.CompressionCCITT3);
        using var gdiBitmap=new Bitmap(new MemoryStream(gdiTiff));

        var raw=DecodeTiff(gdiTiff,new CcittGroup3Codec());
        Assert.Equal(0,CountMismatches(raw,gdiBitmap));
    }

    private static Bitmap CreateBitmap() {
        var bitmap=new Bitmap(Width,Height,PixelFormat.Format1bppIndexed);
        var palette=bitmap.Palette;
        palette.Entries[0]=Color.White;
        palette.Entries[1]=Color.Black;
        bitmap.Palette=palette;

        var bits=bitmap.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format1bppIndexed);
        try {
            var buffer=new byte[bits.Stride*Height];
            for(var y=0; y<Height; y++) {
                for(var x=0; x<Width; x++) {
                    if(((x/8)+(y/8))%2==0||x==y||(x+y==63)||(y<4&&x>20&&x<44)) {
                        buffer[y*bits.Stride+(x>>3)]|=(byte)(0x80>>(x&7));
                    }
                }
            }
            Marshal.Copy(buffer,0,bits.Scan0,buffer.Length);
        } finally {
            bitmap.UnlockBits(bits);
        }
        return bitmap;
    }

    private static byte[] SaveTiff(Bitmap bitmap,EncoderValue compression) {
        using var stream=new MemoryStream();
        var encoder=ImageCodecInfo.GetImageEncoders().First(info=>info.FormatID==ImageFormat.Tiff.Guid);
        using var parameters=new EncoderParameters(1);
        parameters.Param[0]=new EncoderParameter(Encoder.Compression,(long)compression);
        bitmap.Save(stream,encoder,parameters);
        return stream.ToArray();
    }

    private static byte[] WriteTiff(byte[] compressed,TiffCompression compression,int t4Options) {
        var stream=new MemoryStream();
        using(var writer=TiffWriter.Create(stream)) {
            var header=writer.WriteHeader();
            var data=writer.WriteData(compressed);
            var tags=new List<ITag> {
                Tag<ushort>.Create(TiffTags.ImageWidth,(ushort)Width),
                Tag<ushort>.Create(TiffTags.ImageLength,(ushort)Height),
                Tag<ushort>.Create(TiffTags.BitsPerSample,(ushort)1),
                Tag<TiffCompression>.Create(TiffTags.Compression,compression),
                Tag<TiffPhotoMetric>.Create(TiffTags.PhotometricInterpretation,TiffPhotoMetric.WhiteIsZero),
                Tag<TiffHandle>.Create(TiffTags.StripOffsets,data),
                Tag<ushort>.Create(TiffTags.SamplesPerPixel,(ushort)1),
                Tag<ushort>.Create(TiffTags.RowsPerStrip,(ushort)Height),
                Tag<uint>.Create(TiffTags.StripByteCounts,(uint)compressed.Length)
            };
            if(compression==TiffCompression.CCITTFAX3) {
                tags.Add(Tag<TiffGroup4Options>.Create(TiffTags.T4Options,(TiffGroup4Options)t4Options));
            }
            writer.WriteImageFileDirectory(header,new Collection<ITag>(tags));
            writer.Flush();
        }
        return stream.ToArray();
    }

    private static byte[] DecodeTiff(byte[] tiff,ITiffCompressionCodec codec) {
        using var stream=new MemoryStream(tiff);
        using var reader=TiffReader.Create(stream);
        var (tags,offsets,counts)=ReadDirectory(reader);

        var rowsPerStrip=Convert.ToInt32(Single(tags[TiffTags.RowsPerStrip]));
        var imageLength=Convert.ToInt32(Single(tags[TiffTags.ImageLength]));
        var decoded=new List<byte>();
        for(var i=0; i<offsets.Count; i++) {
            var rows=Math.Min(rowsPerStrip,imageLength-i*rowsPerStrip);
            var context=new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(rows,i));
            decoded.AddRange(codec.Decompress(reader.ReadData(offsets[i],counts[i]),context));
        }
        return decoded.ToArray();
    }

    private static TiffCodecContext CreateContext(byte[] tiff,int t4Options=0) {
        using var stream=new MemoryStream(tiff);
        using var reader=TiffReader.Create(stream);
        var (tags,_,_)=ReadDirectory(reader);
        tags[TiffTags.T4Options]=t4Options;
        return new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(Height,0));
    }

    private static (Dictionary<TiffTags,object> Tags,List<TiffHandle> Offsets,List<long> Counts) ReadDirectory(TiffReader reader) {
        reader.ReadHeader();
        reader.ReadImageFileDirectory();

        var tags=new Dictionary<TiffTags,object>();
        var offsets=new List<TiffHandle>();
        ITag? tag;
        while((tag=reader.ReadTag())!=null) {
            if(tag.TagId==TiffTags.StripOffsets) {
                TiffHandle? handle;
                while((handle=reader.ReadHandle())!=null) {
                    offsets.Add(handle);
                }
            } else {
                var values=new List<object>();
                object? value;
                while((value=reader.ReadValue())!=null) {
                    values.Add(value);
                }
                tags[tag.TagId]=values.Count==1?values[0]:values.ToArray();
            }
        }

        var counts=new List<long>();
        var rawCounts=tags[TiffTags.StripByteCounts];
        var countValues=rawCounts is Array array?array:new object[] { rawCounts };
        foreach(var value in countValues) {
            counts.Add(Convert.ToInt64(value));
        }
        return (tags,offsets,counts);
    }

    private static object Single(object value) {
        return value is Array array&&array.Length>0?array.GetValue(0)!:value;
    }

    private static int CountMismatches(byte[] raw,Bitmap bitmap) {
        var stride=(Width+7)/8;
        var mismatches=0;
        for(var y=0; y<Height; y++) {
            for(var x=0; x<Width; x++) {
                var decodedBlack=(raw[y*stride+(x>>3)]&(0x80>>(x&7)))!=0;
                var bitmapBlack=bitmap.GetPixel(x,y).GetBrightness()<0.5;
                if(decodedBlack!=bitmapBlack) {
                    mismatches++;
                }
            }
        }
        return mismatches;
    }
}
#endif
