using System;
using System.IO;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Writes TIFF primitives to a seekable stream with explicit byte order.
    /// </summary>
    internal sealed class TiffBinaryWriter {

        private readonly Stream _stream;
        private readonly long _baseOffset;
        private readonly byte[] _scratch=new byte[8];

        internal TiffBinaryWriter(Stream stream,TiffByteOrder byteOrder,long baseOffset=0) {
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

        internal TiffByteOrder ByteOrder { get; }

        internal long Length {
            get {
                var length=this._stream.Length-this._baseOffset;
                return length<0?0:length;
            }
        }

        internal long Position {
            get {
                return this._stream.Position-this._baseOffset;
            }
        }

        internal void Seek(long offset) {
            if(offset<0) {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }
            this._stream.Seek(this._baseOffset+offset,SeekOrigin.Begin);
        }

        internal void WriteByte(byte value) {
            this._stream.WriteByte(value);
        }

        internal void WriteSByte(sbyte value) {
            this.WriteByte(unchecked((byte)value));
        }

        internal void WriteUInt16(ushort value) {
            if(this.ByteOrder==TiffByteOrder.LittleEndian) {
                this._scratch[0]=(byte)value;
                this._scratch[1]=(byte)(value>>8);
            } else {
                this._scratch[0]=(byte)(value>>8);
                this._scratch[1]=(byte)value;
            }
            this._stream.Write(this._scratch,0,2);
        }

        internal void WriteInt16(short value) {
            this.WriteUInt16(unchecked((ushort)value));
        }

        internal void WriteUInt32(uint value) {
            if(this.ByteOrder==TiffByteOrder.LittleEndian) {
                this._scratch[0]=(byte)value;
                this._scratch[1]=(byte)(value>>8);
                this._scratch[2]=(byte)(value>>16);
                this._scratch[3]=(byte)(value>>24);
            } else {
                this._scratch[0]=(byte)(value>>24);
                this._scratch[1]=(byte)(value>>16);
                this._scratch[2]=(byte)(value>>8);
                this._scratch[3]=(byte)value;
            }
            this._stream.Write(this._scratch,0,4);
        }

        internal void WriteInt32(int value) {
            this.WriteUInt32(unchecked((uint)value));
        }

        internal void WriteUInt64(ulong value) {
            if(this.ByteOrder==TiffByteOrder.LittleEndian) {
                this.WriteUInt32((uint)value);
                this.WriteUInt32((uint)(value>>32));
            } else {
                this.WriteUInt32((uint)(value>>32));
                this.WriteUInt32((uint)value);
            }
        }

        internal void WriteInt64(long value) {
            this.WriteUInt64(unchecked((ulong)value));
        }

        internal void WriteSingle(float value) {
            var bytes=BitConverter.GetBytes(value);
            if((this.ByteOrder==TiffByteOrder.LittleEndian)!=BitConverter.IsLittleEndian) {
                Array.Reverse(bytes);
            }
            this._stream.Write(bytes,0,bytes.Length);
        }

        internal void WriteDouble(double value) {
            var bytes=BitConverter.GetBytes(value);
            if((this.ByteOrder==TiffByteOrder.LittleEndian)!=BitConverter.IsLittleEndian) {
                Array.Reverse(bytes);
            }
            this._stream.Write(bytes,0,bytes.Length);
        }

        internal void WriteRational(TiffRational value,bool signed) {
            if(signed) {
                this.WriteInt32(checked((int)value.Numerator));
                this.WriteInt32(checked((int)value.Denominator));
            } else {
                this.WriteUInt32(checked((uint)value.Numerator));
                this.WriteUInt32(checked((uint)value.Denominator));
            }
        }

        internal void WriteBytes(byte[] data) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            this._stream.Write(data,0,data.Length);
        }

        internal void WriteBytes(byte[] data,int offset,int count) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            this._stream.Write(data,offset,count);
        }

        internal void Flush() {
            this._stream.Flush();
        }
    }
}
