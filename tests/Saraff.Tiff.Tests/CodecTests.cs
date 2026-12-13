using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class CodecTests {

    private const TiffDataType CustomDataType=(TiffDataType)16;

    private sealed class XorCompressionCodec:ITiffCompressionCodec {

        private readonly byte _mask;

        internal XorCompressionCodec(byte mask=0x5A) {
            this._mask=mask;
        }

        public TiffCompression Compression => TiffCompression.PACKBITS;

        public byte[] Compress(byte[] data,TiffCodecContext context) {
            return Transform(data,this._mask);
        }

        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            return Transform(data,this._mask);
        }

        private static byte[] Transform(byte[] data,byte mask) {
            var result=new byte[data.Length];
            for(var i=0; i<data.Length; i++) {
                result[i]=(byte)(data[i]^mask);
            }
            return result;
        }
    }

    private sealed class UInt24Codec:ITiffValueCodec {

        public TiffDataType DataType => CustomDataType;

        public int Size => 3;

        public Type ClrType => typeof(uint);

        public object Read(byte[] data,int offset,TiffByteOrder byteOrder) {
            if(byteOrder==TiffByteOrder.LittleEndian) {
                return (uint)(data[offset]|(data[offset+1]<<8)|(data[offset+2]<<16));
            }
            return (uint)((data[offset]<<16)|(data[offset+1]<<8)|data[offset+2]);
        }

        public void Write(byte[] data,int offset,object value,TiffByteOrder byteOrder) {
            var raw=Convert.ToUInt32(value);
            if(byteOrder==TiffByteOrder.LittleEndian) {
                data[offset]=(byte)raw;
                data[offset+1]=(byte)(raw>>8);
                data[offset+2]=(byte)(raw>>16);
            } else {
                data[offset]=(byte)(raw>>16);
                data[offset+1]=(byte)(raw>>8);
                data[offset+2]=(byte)raw;
            }
        }
    }

    [Fact]
    public void CompressionCodec_RoundTripsRegisteredCodec() {
        var codecs=TiffCodecRegistry.CreateEmpty();
        codecs.Register(new XorCompressionCodec());

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { Codecs=codecs });
        var original=new byte[] { 1,2,3,4,5 };
        var handle=writer.WriteData(original,TiffCompression.PACKBITS);
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream,new TiffReaderOptions { Codecs=codecs });
        Assert.Equal(original,reader.ReadData(handle,original.Length,TiffCompression.PACKBITS));
    }

    [Fact]
    public void CompressionCodec_NoneIsPassThrough() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var original=new byte[] { 9,8,7,6 };
        var handle=writer.WriteData(original,TiffCompression.NONE);
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        Assert.Equal(original,reader.ReadData(handle,original.Length,TiffCompression.NONE));
    }

    [Fact]
    public void CompressionCodec_UnregisteredCompressionThrows() {
        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream);
        var handle=writer.WriteData(new byte[] { 1,2 });
        writer.Flush();
        stream.Position=0;

        Assert.Throws<NotSupportedException>(()=>writer.WriteData(new byte[] { 1,2 },TiffCompression.JPEG));

        using var reader=TiffReader.Create(stream);
        Assert.Throws<NotSupportedException>(()=>reader.ReadData(handle,2,TiffCompression.JPEG));
    }

    [Fact]
    public void CompressionCodec_RegistryRejectsDuplicatesAndSupportsReplacement() {
        var codecs=new TiffCodecRegistry();
        Assert.Throws<ArgumentException>(()=>codecs.Register(new TiffCompressionCodecNone()));

        codecs.RegisterOrReplace(new XorCompressionCodec(0xFF));
        Assert.True(codecs.Contains(TiffCompression.PACKBITS));
        Assert.NotNull(codecs.Get(TiffCompression.PACKBITS));
        Assert.Throws<NotSupportedException>(()=>codecs.Get(TiffCompression.JPEG));
    }

    [Fact]
    public void CompressionCodec_ReceivesContext() {
        var codecs=TiffCodecRegistry.CreateEmpty();
        var codec=new ContextCapturingCodec();
        codecs.Register(codec);

        var tags=new Dictionary<TiffTags,object> {
            [TiffTags.ImageWidth]=16
        };
        var context=new TiffCodecContext(TiffByteOrder.BigEndian,tags);

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { Codecs=codecs });
        writer.WriteData(new byte[] { 1,2,3 },TiffCompression.PACKBITS,context);

        Assert.Same(context,codec.LastContext);
        Assert.Equal(16,codec.LastContext!.GetInt32(TiffTags.ImageWidth,-1));
        Assert.Equal(TiffByteOrder.BigEndian,codec.LastContext.ByteOrder);
    }

    [Fact]
    public void CompressionCodec_ReceivesStricterReaderLimit() {
        var codecs=TiffCodecRegistry.CreateEmpty();
        var codec=new ContextCapturingCodec();
        codecs.Register(codec);

        var stream=new MemoryStream();
        using(var writer=TiffWriter.Create(stream,new TiffWriterOptions { Codecs=codecs })) {
            var handle=writer.WriteData(
                new byte[] { 1,2,3 },
                TiffCompression.PACKBITS,
                new TiffCodecContext(TiffByteOrder.LittleEndian,null,0));
            writer.Flush();

            stream.Position=0;
            using var reader=TiffReader.Create(stream,new TiffReaderOptions { Codecs=codecs, MaxDecodedBytes=123 });
            reader.ReadData(handle,3,TiffCompression.PACKBITS,new TiffCodecContext(TiffByteOrder.LittleEndian,null,0));
            Assert.Equal(123,codec.LastContext!.MaxDecodedBytes);

            reader.ReadData(handle,3,TiffCompression.PACKBITS,new TiffCodecContext(TiffByteOrder.LittleEndian,null,50));
            Assert.Equal(50,codec.LastContext!.MaxDecodedBytes);
        }
    }

    private sealed class ContextCapturingCodec:ITiffCompressionCodec {

        internal TiffCodecContext? LastContext { get; private set; }

        public TiffCompression Compression => TiffCompression.PACKBITS;

        public byte[] Compress(byte[] data,TiffCodecContext context) {
            this.LastContext=context;
            return data;
        }

        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            this.LastContext=context;
            return data;
        }
    }

    [Fact]
    public void ValueCodec_RoundTripsCustomDataType() {
        var codecs=new TiffValueCodecRegistry();
        codecs.Register(new UInt24Codec());

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { ValueCodecs=codecs });
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            new TestTag(TiffTags.OpiImageId,CustomDataType,typeof(uint),0x010203u)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream,new TiffReaderOptions { ValueCodecs=codecs });
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var directory=TiffTestHelper.ReadDirectory(reader);

        Assert.Single(directory);
        Assert.Equal(0x010203u,Assert.IsType<uint>(directory[0].Values[0]));
        var info=Assert.IsAssignableFrom<ITagInfo>(directory[0].TagObject);
        Assert.Equal(CustomDataType,info.DataType);
        Assert.Equal(typeof(uint),info.ItemType);
    }

    [Fact]
    public void ValueCodec_UsesStreamByteOrder() {
        var codecs=new TiffValueCodecRegistry();
        codecs.Register(new UInt24Codec());

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { ByteOrder=TiffByteOrder.BigEndian,ValueCodecs=codecs });
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            new TestTag(TiffTags.OpiImageId,CustomDataType,typeof(uint),0x010203u)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream,new TiffReaderOptions { ValueCodecs=codecs });
        reader.ReadHeader();
        reader.ReadImageFileDirectory();
        var directory=TiffTestHelper.ReadDirectory(reader);

        Assert.Equal(0x010203u,Assert.IsType<uint>(directory[0].Values[0]));
    }

    [Fact]
    public void ValueCodec_UnknownDataTypeWithoutRegistryThrows() {
        var codecs=new TiffValueCodecRegistry();
        codecs.Register(new UInt24Codec());

        var stream=new MemoryStream();
        var writer=TiffWriter.Create(stream,new TiffWriterOptions { ValueCodecs=codecs });
        var header=writer.WriteHeader();
        writer.WriteImageFileDirectory(header,new Collection<ITag> {
            new TestTag(TiffTags.OpiImageId,CustomDataType,typeof(uint),0x010203u)
        });
        writer.Flush();
        stream.Position=0;

        using var reader=TiffReader.Create(stream);
        reader.ReadHeader();
        Assert.Equal(1,reader.ReadImageFileDirectory());
        Assert.Throws<TiffFormatException>(()=>reader.ReadTag());
    }

    [Fact]
    public void ValueCodec_RegistryValidatesCodecs() {
        var codecs=new TiffValueCodecRegistry();
        Assert.Throws<ArgumentNullException>(()=>codecs.Register(null!));
        Assert.Throws<ArgumentException>(()=>codecs.Register(new InvalidSizeCodec()));
        Assert.Throws<ArgumentException>(()=>codecs.Register(new BuiltInCodec()));

        codecs.Register(new UInt24Codec());
        Assert.Throws<ArgumentException>(()=>codecs.Register(new UInt24Codec()));
        codecs.RegisterOrReplace(new UInt24Codec());
        Assert.True(codecs.Contains(CustomDataType));
        Assert.Equal(CustomDataType,codecs.Get(CustomDataType).DataType);
    }

    private sealed class InvalidSizeCodec:ITiffValueCodec {

        public TiffDataType DataType => CustomDataType;

        public int Size => 0;

        public Type ClrType => typeof(uint);

        public object Read(byte[] data,int offset,TiffByteOrder byteOrder) => 0u;

        public void Write(byte[] data,int offset,object value,TiffByteOrder byteOrder) {
        }
    }

    private sealed class BuiltInCodec:ITiffValueCodec {

        public TiffDataType DataType => TiffDataType.TIFF_SHORT;

        public int Size => 2;

        public Type ClrType => typeof(ushort);

        public object Read(byte[] data,int offset,TiffByteOrder byteOrder) => (ushort)0;

        public void Write(byte[] data,int offset,object value,TiffByteOrder byteOrder) {
        }
    }
}
