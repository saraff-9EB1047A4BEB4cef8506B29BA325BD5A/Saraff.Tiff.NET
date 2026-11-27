using System;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// A bounded growable byte buffer used by decoders.
    /// </summary>
    internal sealed class DecodedBuffer {

        private byte[] _buffer;

        private int _length;

        private readonly int _maxLength;

        internal DecodedBuffer(int initialCapacity,int maxLength) {
            if(initialCapacity<0) {
                throw new ArgumentOutOfRangeException(nameof(initialCapacity));
            }
            if(maxLength<0) {
                throw new ArgumentOutOfRangeException(nameof(maxLength));
            }
            if(maxLength>0&&initialCapacity>maxLength) {
                initialCapacity=maxLength;
            }
            this._buffer=new byte[initialCapacity];
            this._maxLength=maxLength;
        }

        internal int Length => this._length;

        internal void WriteByte(byte value) {
            this.EnsureCapacity(1);
            this._buffer[this._length++]=value;
        }

        internal void Write(byte[] source,int offset,int count) {
            if(source==null) {
                throw new ArgumentNullException(nameof(source));
            }
            if(offset<0||count<0||offset>source.Length-count) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            this.EnsureCapacity(count);
            Array.Copy(source,offset,this._buffer,this._length,count);
            this._length+=count;
        }

        internal void WriteRepeated(byte value,int count) {
            if(count<0) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            this.EnsureCapacity(count);
            for(var i=0; i<count; i++) {
                this._buffer[this._length+i]=value;
            }
            this._length+=count;
        }

        internal byte[] ToArray() {
            if(this._length==this._buffer.Length) {
                return this._buffer;
            }
            var result=new byte[this._length];
            Array.Copy(this._buffer,result,this._length);
            return result;
        }

        private void EnsureCapacity(int additional) {
            if(additional<0) {
                throw new ArgumentOutOfRangeException(nameof(additional));
            }
            var required=(long)this._length+additional;
            if(this._maxLength>0&&required>this._maxLength) {
                throw new TiffFormatException("The decompressed data exceeds the configured maximum size.");
            }
            if(required<=this._buffer.Length) {
                return;
            }
            var capacity=this._buffer.Length==0?256:this._buffer.Length;
            while(capacity<required) {
                capacity=capacity>int.MaxValue/2?int.MaxValue:capacity*2;
                if(capacity==int.MaxValue&&capacity<required) {
                    throw new TiffFormatException("The decompressed data is too large.");
                }
            }
            if(this._maxLength>0&&capacity>this._maxLength) {
                capacity=this._maxLength;
            }
            var replacement=new byte[capacity];
            Array.Copy(this._buffer,replacement,this._length);
            this._buffer=replacement;
        }
    }
}
