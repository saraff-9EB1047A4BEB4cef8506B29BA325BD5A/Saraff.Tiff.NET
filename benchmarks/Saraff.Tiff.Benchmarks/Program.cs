using System;
using System.Collections.ObjectModel;
using System.IO;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Benchmarks;

[MemoryDiagnoser]
public class TiffBenchmarks {

    private byte[] _file=null!;
    private ITag[] _tags=null!;

    [GlobalSetup]
    public void Setup() {
        this._tags=CreateTags(1000);
        this._file=CreateFile(this._tags);
    }

    [Benchmark]
    public int ReadTags() {
        using var stream=new MemoryStream(this._file,false);
        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        reader.ReadImageFileDirectory();

        var values=0;
        ITag? tag;
        while((tag=reader.ReadTag())!=null) {
            while(reader.ReadValue()!=null) {
                values++;
            }
        }
        return values;
    }

    [Benchmark]
    public long WriteTags() {
        using var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag>(this._tags));
        writer.Flush();
        return stream.Length;
    }

    private static ITag[] CreateTags(int count) {
        var tags=new ITag[count];
        for(var index=0; index<tags.Length; index++) {
            tags[index]=Tag<ushort>.Create((TiffTags)(1000+index),(ushort)index);
        }
        return tags;
    }

    private static byte[] CreateFile(ITag[] tags) {
        using var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag>(tags));
        writer.Flush();
        return stream.ToArray();
    }
}

public static class Program {

    public static void Main(string[] args) {
        BenchmarkRunner.Run<TiffBenchmarks>(args:args);
    }
}
