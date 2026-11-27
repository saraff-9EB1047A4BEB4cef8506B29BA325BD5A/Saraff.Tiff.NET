using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class FuzzTests {

    [Fact]
    public void MutatedFiles_OnlyProduceFormatOrNotSupportedExceptions() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        var data=writer.WriteData(new byte[] { 1,2,3,4,5 });
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            Tag<ushort>.Create(TiffTags.ImageWidth,2),
            Tag<ushort>.Create(TiffTags.BitsPerSample,8,8,8),
            Tag<TiffHandle>.Create(TiffTags.StripOffsets,data),
            Tag<string>.Create(TiffTags.ImageDescription,"sample"),
            Tag<TiffRational>.Create(TiffTags.XResolution,new TiffRational(72,1))
        });
        writer.Flush();
        var original=stream.ToArray();
        var random=new Random(1234567);

        for(var iteration=0; iteration<1000; iteration++) {
            var bytes=(byte[])original.Clone();
            var mutations=random.Next(1,5);
            for(var i=0; i<mutations; i++) {
                bytes[random.Next(bytes.Length)]=(byte)random.Next(256);
            }

            try {
                using var mutated=new MemoryStream(bytes);
                using var reader=TiffReader.Create(mutated,new TiffReaderOptions { MaxValueBytes=4096,MaxPages=8 });
                reader.ReadHeader();
                var count=reader.ReadImageFileDirectory();
                if(count<=0||count>100) {
                    continue;
                }
                for(var i=0; i<count; i++) {
                    var tag=reader.ReadTag();
                    if(tag==null) {
                        break;
                    }
                    if(tag is ITagInfo info&&info.Count>1000) {
                        break;
                    }
                    while(reader.ReadValue()!=null) {
                    }
                }
            } catch(TiffFormatException) {
            } catch(NotSupportedException) {
            }
        }
    }

    [Fact]
    public void RandomBytes_OnlyProduceFormatOrNotSupportedExceptions() {
        var random=new Random(7654321);
        for(var length=0; length<=256; length++) {
            for(var iteration=0; iteration<5; iteration++) {
                var bytes=new byte[length];
                random.NextBytes(bytes);
                try {
                    using var stream=new MemoryStream(bytes);
                    using var reader=TiffReader.Create(stream,new TiffReaderOptions { MaxValueBytes=4096,MaxPages=8 });
                    reader.ReadHeader();
                    ReadFirstDirectory(reader);
                } catch(TiffFormatException) {
                } catch(NotSupportedException) {
                }
            }
        }
    }

    [Fact]
    public void RandomTagSets_RoundTrip() {
        var random=new Random(2468135);
        for(var iteration=0; iteration<200; iteration++) {
            var stream=new MemoryStream();
            var writer=TiffWriter.Create(stream);
            var header=writer.WriteHeader();
            var tags=new Collection<ITag>();
            var expected=new Dictionary<TiffTags,List<ushort>>();
            var tagCount=random.Next(1,15);
            for(var index=0; index<tagCount; index++) {
                var tag=(TiffTags)(1000+index);
                var valueCount=random.Next(1,9);
                var values=new ushort[valueCount];
                for(var valueIndex=0; valueIndex<values.Length; valueIndex++) {
                    values[valueIndex]=(ushort)random.Next(0,ushort.MaxValue+1);
                }
                tags.Add(Tag<ushort>.Create(tag,values));
                expected.Add(tag,values.ToList());
            }
            writer.WriteImageFileDirectory(header,tags);
            writer.Flush();
            stream.Position=0;

            using var reader=TiffReader.Create(stream);
            reader.ReadHeader();
            Assert.Equal(tagCount,reader.ReadImageFileDirectory());
            var actual=TiffTestHelper.ReadDirectory(reader).ToDictionary(item=>item.Tag,item=>item.Values);
            foreach(var pair in expected) {
                Assert.Equal(pair.Value,actual[pair.Key].Select(value=>(ushort)value!).ToList());
            }
        }
    }

    private static void ReadFirstDirectory(TiffReader reader) {
        var count=reader.ReadImageFileDirectory();
        if(count<=0||count>100) {
            return;
        }
        for(var index=0; index<count; index++) {
            var tag=reader.ReadTag();
            if(tag==null) {
                break;
            }
            if(tag is ITagInfo info&&info.Count>1000) {
                break;
            }
            while(reader.ReadValue()!=null) {
            }
        }
    }
}

