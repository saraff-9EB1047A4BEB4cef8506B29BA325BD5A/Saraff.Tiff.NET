using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Reads CCITT code words in stream order, honouring the TIFF FillOrder.
    /// </summary>
    internal sealed class CcittBitReader {

        private readonly byte[] _data;

        private readonly bool _lsbFirst;

        private int _byteIndex;

        private int _bitIndex;

        internal CcittBitReader(byte[] data,bool lsbFirst) {
            this._data=data;
            this._lsbFirst=lsbFirst;
        }

        internal int ReadBit() {
            if(this._byteIndex>=this._data.Length) {
                throw new TiffFormatException("The CCITT Group 4 stream is truncated.");
            }
            var value=this._lsbFirst
                ?(this._data[this._byteIndex]>>this._bitIndex)&1
                :(this._data[this._byteIndex]>>(7-this._bitIndex))&1;
            this._bitIndex++;
            if(this._bitIndex==8) {
                this._bitIndex=0;
                this._byteIndex++;
            }
            return value;
        }

        internal int ReadBits(int count) {
            var value=0;
            for(var i=0; i<count; i++) {
                value=(value<<1)|this.ReadBit();
            }
            return value;
        }

        internal void AlignTo(int boundaryBits) {
            if(boundaryBits<=0) {
                throw new ArgumentOutOfRangeException(nameof(boundaryBits));
            }
            var remainder=(this._byteIndex*8+this._bitIndex)%boundaryBits;
            if(remainder==0) {
                return;
            }
            var padding=boundaryBits-remainder;
            for(var i=0; i<padding; i++) {
                this.ReadBit();
            }
        }
    }
}
