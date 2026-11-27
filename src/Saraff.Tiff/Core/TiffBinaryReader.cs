using System;
using System.IO;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Reads TIFF primitives from a seekable stream or an in-memory value buffer
    /// with explicit byte order and bounds checking.
    /// </summary>
    internal sealed class TiffBinaryReader {

        private readonly Stream? _stream;
        private readonly byte[]? _buffer;
        private readonly long _baseOffset;
        private readonly byte[] _scratch=new byte[8];
        private int _bufferPosition;

        internal TiffBinaryReader(Stream stream,TiffByteOrder byteOrder,long baseOffset=0) {
            this._stream=stream??throw new ArgumentNullException(nameof(stream));
            if(baseOffset<0) {
                throw new ArgumentOutOfRangeException(nameof(baseOffset));
            }
            if(stream.Length<baseOffset) {
                throw new ArgumentOutOfRangeException(nameof(baseOffset),"The base offset is outside of the stream.");
            }
            this._baseOffset=baseOffset;
            this.ByteOrder=byteOrder;
            stream.Seek(baseOffset,SeekOrigin.Begin);
        }

        internal TiffBinaryReader(byte[] buffer,TiffByteOrder byteOrder) {
            this._buffer=buffer??throw new ArgumentNullException(nameof(buffer));
            this.ByteOrder=byteOrder;
        }

        internal TiffByteOrder ByteOrder { get; set; }

        internal long Length {
            get {
                if(this._buffer!=null) {
                    return this._buffer.Length;
                }
                var length=this._stream!.Length-this._baseOffset;
                if(length<0) {
                    throw new TiffFormatException("The TIFF data length is negative.");
                }
                return length;
            }
        }

        internal long Position {
            get {
                if(this._buffer!=null) {
                    return this._bufferPosition;
                }
                var position=this._stream!.Position-this._baseOffset;
                if(position<0) {
                    throw new TiffFormatException("The TIFF stream position is before the base offset.");
                }
                return position;
            }
        }

        internal void Seek(long offset) {
            if(offset<0||offset>this.Length) {
                throw new TiffFormatException($"The offset {offset} is outside of the TIFF data (length {this.Length}).");
            }
            if(this._buffer!=null) {
                this._bufferPosition=checked((int)offset);
            } else {
                this._stream!.Seek(this._baseOffset+offset,SeekOrigin.Begin);
            }
        }

        private void EnsureRemaining(long count) {
            var position=this.Position;
            if(count<0||position<0||position>this.Length||count>this.Length-position) {
                throw new TiffFormatException("Unexpected end of TIFF data.");
            }
        }

        internal void ReadExactly(byte[] buffer,int offset,int count) {
            if(buffer==null) {
                throw new ArgumentNullException(nameof(buffer));
            }
            if(offset<0||count<0||offset>buffer.Length-count) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            this.EnsureRemaining(count);
            if(this._buffer!=null) {
                Array.Copy(this._buffer,this._bufferPosition,buffer,offset,count);
                this._bufferPosition+=count;
                return;
            }

            var total=0;
            while(total<count) {
                var read=this._stream!.Read(buffer,offset+total,count-total);
                if(read<=0) {
                    throw new TiffFormatException("Unexpected end of TIFF data.");
                }
                total+=read;
            }
        }

        internal byte ReadByte() {
            this.ReadExactly(this._scratch,0,1);
            return this._scratch[0];
        }

        internal sbyte ReadSByte() {
            return unchecked((sbyte)this.ReadByte());
        }

        internal ushort ReadUInt16() {
            this.ReadExactly(this._scratch,0,2);
            if(this.ByteOrder==TiffByteOrder.LittleEndian) {
                return (ushort)(this._scratch[0]|(this._scratch[1]<<8));
            }
            return (ushort)((this._scratch[0]<<8)|this._scratch[1]);
        }

        internal short ReadInt16() {
            return unchecked((short)this.ReadUInt16());
        }

        internal uint ReadUInt32() {
            this.ReadExactly(this._scratch,0,4);
            if(this.ByteOrder==TiffByteOrder.LittleEndian) {
                return (uint)(this._scratch[0]|(this._scratch[1]<<8)|(this._scratch[2]<<16)|(this._scratch[3]<<24));
            }
            return (uint)((this._scratch[0]<<24)|(this._scratch[1]<<16)|(this._scratch[2]<<8)|this._scratch[3]);
        }

        internal int ReadInt32() {
            return unchecked((int)this.ReadUInt32());
        }

        internal ulong ReadUInt64() {
            if(this.ByteOrder==TiffByteOrder.LittleEndian) {
                var low=this.ReadUInt32();
                var high=this.ReadUInt32();
                return low|((ulong)high<<32);
            } else {
                var high=this.ReadUInt32();
                var low=this.ReadUInt32();
                return low|((ulong)high<<32);
            }
        }

        internal long ReadInt64() {
            return unchecked((long)this.ReadUInt64());
        }

        internal float ReadSingle() {
            this.ReadExactly(this._scratch,0,4);
            if((this.ByteOrder==TiffByteOrder.LittleEndian)!=BitConverter.IsLittleEndian) {
                Array.Reverse(this._scratch,0,4);
            }
            return BitConverter.ToSingle(this._scratch,0);
        }

        internal double ReadDouble() {
            this.ReadExactly(this._scratch,0,8);
            if((this.ByteOrder==TiffByteOrder.LittleEndian)!=BitConverter.IsLittleEndian) {
                Array.Reverse(this._scratch,0,8);
            }
            return BitConverter.ToDouble(this._scratch,0);
        }

        internal TiffRational ReadRational(bool signed) {
            if(signed) {
                var numerator=this.ReadInt32();
                var denominator=this.ReadInt32();
                return new TiffRational(numerator,denominator);
            } else {
                var numerator=this.ReadUInt32();
                var denominator=this.ReadUInt32();
                return new TiffRational(numerator,denominator);
            }
        }

        internal byte[] ReadBytes(int count) {
            if(count<0) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            if(count==0) {
                return Array.Empty<byte>();
            }
            this.EnsureRemaining(count);
            var result=new byte[count];
            this.ReadExactly(result,0,count);
            return result;
        }

        internal byte[] ReadBytesAt(long offset,int count) {
            if(count<0) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            var position=this.Position;
            try {
                this.Seek(offset);
                return this.ReadBytes(count);
            } finally {
                this.Seek(position);
            }
        }

        internal string ReadAscii(int count) {
            var bytes=this.ReadBytes(count);
            var length=bytes.Length;
            for(var i=0; i<bytes.Length; i++) {
                if(bytes[i]==0) {
                    length=i;
                    break;
                }
            }
            var chars=new char[length];
            for(var i=0; i<length; i++) {
                chars[i]=(char)bytes[i];
            }
            return new string(chars);
        }
    }
}
