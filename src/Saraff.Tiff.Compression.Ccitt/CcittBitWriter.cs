using System;
using System.IO;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Writes CCITT code words in stream order, honouring the TIFF FillOrder.
    /// </summary>
    internal sealed class CcittBitWriter {

        private readonly MemoryStream _output=new MemoryStream();

        private readonly bool _lsbFirst;

        private byte _current;

        private int _bitCount;

        private int _totalBits;

        internal CcittBitWriter(bool lsbFirst) {
            this._lsbFirst=lsbFirst;
        }

        internal int TotalBits => this._totalBits;

        internal void WriteBit(int bit) {
            if(this._lsbFirst) {
                this._current|=(byte)((bit&1)<<this._bitCount);
            } else {
                this._current|=(byte)((bit&1)<<(7-this._bitCount));
            }
            this._bitCount++;
            this._totalBits++;
            if(this._bitCount==8) {
                this._output.WriteByte(this._current);
                this._current=0;
                this._bitCount=0;
            }
        }

        internal void WriteBits(int value,int count) {
            if(count<0||count>31) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            for(var i=count-1; i>=0; i--) {
                this.WriteBit((value>>i)&1);
            }
        }

        internal void AlignTo(int boundaryBits) {
            if(boundaryBits<=0) {
                throw new ArgumentOutOfRangeException(nameof(boundaryBits));
            }
            var remainder=this._totalBits%boundaryBits;
            if(remainder==0) {
                return;
            }
            var padding=boundaryBits-remainder;
            for(var i=0; i<padding; i++) {
                this.WriteBit(0);
            }
        }

        internal byte[] ToArray() {
            if(this._bitCount>0) {
                this._output.WriteByte(this._current);
                this._current=0;
                this._bitCount=0;
            }
            return this._output.ToArray();
        }
    }
}
