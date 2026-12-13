using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Saraff.Tiff.Compression.Ccitt;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt.Fuzz;

internal static class Program {

    private const int Width=256;

    private const int Height=64;

    private static int Main(string[] args) {
        if(Array.IndexOf(args,"--help")>=0||Array.IndexOf(args,"-h")>=0) {
            Console.WriteLine("Usage: Saraff.Tiff.Compression.Ccitt.Fuzz [--seconds N] [--seed N] [--output DIR]");
            return 0;
        }

        var seconds=GetInt(args,"--seconds",30);
        var seed=GetInt(args,"--seed",1);
        var output=GetString(args,"--output","fuzz-artifacts")??"fuzz-artifacts";
        if(seconds<=0) {
            Console.Error.WriteLine("--seconds must be positive.");
            return 2;
        }

        Directory.CreateDirectory(output);
        var random=new Random(seed);
        var seeds=CreateSeeds();
        var stopwatch=Stopwatch.StartNew();
        long iterations=0;
        long allowed=0;
        long decoded=0;

        while(stopwatch.Elapsed.TotalSeconds<seconds) {
            var item=seeds[random.Next(seeds.Count)];
            var data=random.Next(10)==0?RandomBytes(random):Mutate(item.Data,random);
            try {
                item.Codec.Decompress(data,item.Context);
                decoded++;
            } catch(TiffFormatException) {
                allowed++;
            } catch(NotSupportedException) {
                allowed++;
            } catch(Exception exception) {
                var path=Path.Combine(output,$"crash-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{iterations}.bin");
                File.WriteAllBytes(path,data);
                Console.Error.WriteLine($"Unexpected {exception.GetType().Name} for {item.Name} at iteration {iterations}: {exception.Message}");
                Console.Error.WriteLine($"Input written to {path}");
                return 1;
            }

            iterations++;
            if(iterations%10000==0) {
                Console.WriteLine($"iterations={iterations}, decoded={decoded}, allowed={allowed}, elapsed={stopwatch.Elapsed.TotalSeconds:F1}s");
            }
        }

        Console.WriteLine(
            $"Fuzz completed: iterations={iterations}, decoded={decoded}, allowed={allowed}, " +
            $"seconds={stopwatch.Elapsed.TotalSeconds:F1}, rate={iterations/stopwatch.Elapsed.TotalSeconds:F0}/s");
        return 0;
    }

    private static List<SeedCase> CreateSeeds() {
        var raw=CreateRaw();
        var result=new List<SeedCase>();

        var g4=new CcittGroup4Codec();
        AddSeeds(result,g4,TiffCompression.CCITTFAX4,raw,0);

        var g3=new CcittGroup3Codec();
        AddSeeds(result,g3,TiffCompression.CCITTFAX3,raw,0);
        AddSeeds(result,g3,TiffCompression.CCITTFAX3,raw,1);

        var rle=new CcittRleCodec(TiffCompression.CCITTRLE);
        AddSeeds(result,rle,TiffCompression.CCITTRLE,raw,0);

        var rleW=new CcittRleCodec(TiffCompression.CCITTRLEW);
        AddSeeds(result,rleW,TiffCompression.CCITTRLEW,raw,0);

        return result;
    }

    private static void AddSeeds(List<SeedCase> result,ITiffCompressionCodec codec,TiffCompression compression,byte[] raw,int t4Options) {
        foreach(var fillOrder in new[] { 1,2 }) {
            foreach(var photometric in new[] { 0,1 }) {
                var context=CreateContext(compression,t4Options,fillOrder,photometric);
                var encoded=codec.Compress(raw,context);
                if(!codec.Decompress(encoded,context).SequenceEqual(raw)) {
                    throw new InvalidOperationException(
                        $"Seed round-trip failed for {compression}, FillOrder={fillOrder}, PhotometricInterpretation={photometric}.");
                }
                result.Add(new SeedCase(
                    $"{compression} ({codec.GetType().Name}) fill={fillOrder} photo={photometric}",
                    codec,
                    encoded,
                    context));
            }
        }
    }

    private static TiffCodecContext CreateContext(TiffCompression compression,int t4Options,int fillOrder,int photometric) {
        var tags=new Dictionary<TiffTags,object> {
            [TiffTags.ImageWidth]=Width,
            [TiffTags.ImageLength]=Height,
            [TiffTags.RowsPerStrip]=Height,
            [TiffTags.BitsPerSample]=new[] { 1 },
            [TiffTags.SamplesPerPixel]=1,
            [TiffTags.FillOrder]=fillOrder,
            [TiffTags.PhotometricInterpretation]=photometric,
            [TiffTags.T4Options]=t4Options
        };
        return new TiffCodecContext(TiffByteOrder.LittleEndian,tags,0,new TiffCodecBlockInfo(Height,0));
    }

    private static byte[] CreateRaw() {
        var stride=(Width+7)/8;
        var raw=new byte[stride*Height];
        for(var y=0; y<Height; y++) {
            for(var x=0; x<Width; x++) {
                if(((x/8)+(y/8))%2==0||(x+y)%17<3||(x%31<2&&y%5<3)) {
                    raw[y*stride+(x>>3)]|=(byte)(0x80>>(x&7));
                }
            }
        }
        return raw;
    }

    private static byte[] RandomBytes(Random random) {
        var data=new byte[random.Next(0,160)];
        random.NextBytes(data);
        return data;
    }

    private static byte[] Mutate(byte[] seed,Random random) {
        var data=(byte[])seed.Clone();
        var mutations=random.Next(1,9);
        for(var mutation=0; mutation<mutations; mutation++) {
            switch(random.Next(7)) {
                case 0:
                    if(data.Length>0) {
                        Array.Resize(ref data,random.Next(0,data.Length));
                    }
                    break;
                case 1:
                    if(data.Length>0) {
                        data[random.Next(data.Length)]^=(byte)(1<<random.Next(8));
                    }
                    break;
                case 2:
                    if(data.Length>0) {
                        data[random.Next(data.Length)]=(byte)random.Next(256);
                    }
                    break;
                case 3:
                    var insert=random.Next(0,data.Length+1);
                    var inserted=new byte[data.Length+1];
                    Array.Copy(data,0,inserted,0,insert);
                    inserted[insert]=(byte)random.Next(256);
                    Array.Copy(data,insert,inserted,insert+1,data.Length-insert);
                    data=inserted;
                    break;
                case 4:
                    if(data.Length>0) {
                        var index=random.Next(data.Length);
                        var deleted=new byte[data.Length-1];
                        Array.Copy(data,0,deleted,0,index);
                        Array.Copy(data,index+1,deleted,index,data.Length-index-1);
                        data=deleted;
                    }
                    break;
                case 5:
                    if(data.Length>0) {
                        var start=random.Next(data.Length);
                        var length=random.Next(1,Math.Min(32,data.Length-start)+1);
                        Array.Clear(data,start,length);
                    }
                    break;
                case 6:
                    var append=random.Next(1,9);
                    var appended=new byte[data.Length+append];
                    Array.Copy(data,0,appended,0,data.Length);
                    for(var i=0; i<append; i++) {
                        appended[data.Length+i]=(byte)random.Next(256);
                    }
                    data=appended;
                    break;
            }
        }
        return data;
    }

    private static int GetInt(string[] args,string name,int defaultValue) {
        var value=GetString(args,name,null);
        return value==null?defaultValue:int.Parse(value);
    }

    private static string? GetString(string[] args,string name,string? defaultValue) {
        for(var i=0; i<args.Length-1; i++) {
            if(args[i]==name) {
                return args[i+1];
            }
        }
        return defaultValue;
    }

    private sealed class SeedCase {

        internal SeedCase(string name,ITiffCompressionCodec codec,byte[] data,TiffCodecContext context) {
            this.Name=name;
            this.Codec=codec;
            this.Data=data;
            this.Context=context;
        }

        internal string Name { get; }

        internal ITiffCompressionCodec Codec { get; }

        internal byte[] Data { get; }

        internal TiffCodecContext Context { get; }
    }
}
