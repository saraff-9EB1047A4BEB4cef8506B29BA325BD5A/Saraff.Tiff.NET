using System;
using System.Collections.ObjectModel;
using System.IO;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Saraff.Tiff;
using Saraff.Tiff.Compression;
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
        BenchmarkRunner.Run<CodecBenchmarks>(args:args);
    }
}

[MemoryDiagnoser]
public class CodecBenchmarks {

    private const int Width=1024;
    private const int Height=1024;

    private byte[] _pixels=null!;

    private PackBitsCodec _packBits=null!;

    private LzwCodec _lzw=null!;

    private DeflateCodec _deflate=null!;

    private byte[] _packBitsData=null!;

    private byte[] _lzwData=null!;

    private byte[] _deflateData=null!;

    [GlobalSetup]
    public void Setup() {
        this._pixels=new byte[Width*Height];
        for(var y=0; y<Height; y++) {
            for(var x=0; x<Width; x++) {
                this._pixels[y*Width+x]=(byte)((x+y)&0xFF);
            }
        }

        this._packBits=new PackBitsCodec();
        this._lzw=new LzwCodec();
        this._deflate=new DeflateCodec();
        this._packBitsData=this._packBits.Compress(this._pixels,TiffCodecContext.Empty);
        this._lzwData=this._lzw.Compress(this._pixels,TiffCodecContext.Empty);
        this._deflateData=this._deflate.Compress(this._pixels,TiffCodecContext.Empty);
    }

    [Benchmark]
    public byte[] PackBitsCompress() => this._packBits.Compress(this._pixels,TiffCodecContext.Empty);

    [Benchmark]
    public byte[] PackBitsDecompress() => this._packBits.Decompress(this._packBitsData,TiffCodecContext.Empty);

    [Benchmark]
    public byte[] LzwCompress() => this._lzw.Compress(this._pixels,TiffCodecContext.Empty);

    [Benchmark]
    public byte[] LzwDecompress() => this._lzw.Decompress(this._lzwData,TiffCodecContext.Empty);

    [Benchmark]
    public byte[] DeflateCompress() => this._deflate.Compress(this._pixels,TiffCodecContext.Empty);

    [Benchmark]
    public byte[] DeflateDecompress() => this._deflate.Decompress(this._deflateData,TiffCodecContext.Empty);
}
