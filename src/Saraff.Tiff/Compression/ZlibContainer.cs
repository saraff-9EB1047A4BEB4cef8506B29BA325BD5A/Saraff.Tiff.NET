using System;
using System.IO;
using System.IO.Compression;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// Implements the zlib wrapper (RFC 1950) around raw Deflate (RFC 1951).
    /// </summary>
    internal static class ZlibContainer {

        internal static byte[] Compress(byte[] data,CompressionLevel level) {
            using(var output=new MemoryStream()) {
                output.WriteByte(0x78);
                output.WriteByte(0x9C);
                using(var deflate=new DeflateStream(output,level,true)) {
                    deflate.Write(data,0,data.Length);
                }
                var adler=Adler32(data);
                output.WriteByte((byte)(adler>>24));
                output.WriteByte((byte)(adler>>16));
                output.WriteByte((byte)(adler>>8));
                output.WriteByte((byte)adler);
                return output.ToArray();
            }
        }

        internal static byte[] Decompress(byte[] data,int maxDecodedBytes) {
            if(data.Length<6) {
                throw new TiffFormatException("The zlib stream is truncated.");
            }

            var cmf=data[0];
            var flg=data[1];
            if((cmf&0x0F)!=8) {
                throw new TiffFormatException("The zlib stream does not use the Deflate compression method.");
            }
            if((cmf>>4)>7) {
                throw new TiffFormatException("The zlib stream has an invalid window size.");
            }
            if(((cmf<<8)|flg)%31!=0) {
                throw new TiffFormatException("The zlib stream header checksum is invalid.");
            }
            if((flg&0x20)!=0) {
                throw new NotSupportedException("zlib preset dictionaries are not supported.");
            }

            var expectedAdler=ReadUInt32BigEndian(data,data.Length-4);
            var output=new DecodedBuffer((int)Math.Min((long)data.Length*4,1024*1024),maxDecodedBytes);
            try {
                using(var input=new MemoryStream(data,2,data.Length-6,false))
                using(var deflate=new DeflateStream(input,CompressionMode.Decompress)) {
                    var buffer=new byte[8192];
                    int read;
                    while((read=deflate.Read(buffer,0,buffer.Length))>0) {
                        output.Write(buffer,0,read);
                    }
                }
            } catch(InvalidDataException exception) {
                throw new TiffFormatException("The Deflate stream is invalid.",exception);
            }

            var result=output.ToArray();
            if(Adler32(result)!=expectedAdler) {
                throw new TiffFormatException("The zlib stream checksum is invalid.");
            }
            return result;
        }

        private static uint ReadUInt32BigEndian(byte[] data,int offset) {
            return (uint)((data[offset]<<24)|(data[offset+1]<<16)|(data[offset+2]<<8)|data[offset+3]);
        }

        internal static uint Adler32(byte[] data) {
            const uint Mod=65521;
            uint a=1;
            uint b=0;
            var position=0;
            while(position<data.Length) {
                var count=Math.Min(5552,data.Length-position);
                for(var i=0; i<count; i++) {
                    a+=data[position+i];
                    b+=a;
                }
                position+=count;
                a%=Mod;
                b%=Mod;
            }
            return (b<<16)|a;
        }
    }
}
