using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Decodes a single CCITT Group 4 (T.6) strip into packed bilevel rows.
    /// </summary>
    internal sealed class CcittGroup4Decoder {

        internal const int MaxWidth=1<<20;

        private readonly CcittBitReader _reader;

        private readonly int _width;

        internal CcittGroup4Decoder(byte[] data,int width,bool lsbFirst)
            :this(new CcittBitReader(data,lsbFirst),width) {
        }

        internal CcittGroup4Decoder(CcittBitReader reader,int width) {
            this._reader=reader;
            this._width=width;
        }

        internal static byte[] Decode(byte[] data,int width,int rows,bool lsbFirst,int maxDecodedBytes) {
            var stride=(width+7)/8;
            var total=(long)stride*rows;
            if(maxDecodedBytes>0&&total>maxDecodedBytes) {
                throw new TiffFormatException("The decompressed data exceeds the configured maximum size.");
            }
            if(total>int.MaxValue) {
                throw new TiffFormatException("The decompressed data is too large.");
            }

            var output=new byte[(int)total];
            var decoder=new CcittGroup4Decoder(data,width,lsbFirst);
            var current=new bool[width];
            var previous=new bool[width];
            var hasPrevious=false;

            for(var row=0; row<rows; row++) {
                decoder.DecodeRow(current,hasPrevious?previous:null);
                CcittRaster.PackRow(current,output,row*stride,width,lsbFirst);
                var swap=previous;
                previous=current;
                current=swap;
                hasPrevious=true;
            }
            return output;
        }

        internal void DecodeRow(bool[] current,bool[]? previous) {
            var position=0;
            var atStartOfRow=true;
            var penWhite=true;

            while(position<this._width) {
                var mode=this.ReadMode();
                switch(mode) {
                    case CcittMode.Pass: {
                        var b2=this.FindB(previous,position,penWhite,atStartOfRow,true);
                        this.ValidateOffset(b2,position);
                        Fill(current,position,b2,penWhite);
                        position=b2;
                        break;
                    }
                    case CcittMode.Horizontal:
                        this.DecodeRun(current,ref position,ref penWhite);
                        this.DecodeRun(current,ref position,ref penWhite);
                        break;
                    default: {
                        var b1=this.FindB(previous,position,penWhite,atStartOfRow,false);
                        var a1=b1+GetDelta(mode);
                        this.ValidateOffset(a1,position);
                        Fill(current,position,a1,penWhite);
                        position=a1;
                        penWhite=!penWhite;
                        break;
                    }
                }
                atStartOfRow=false;
            }
        }

        private void DecodeRun(bool[] current,ref int position,ref bool penWhite) {
            var total=0;
            while(true) {
                var run=CcittRunCodec.ReadRun(this._reader,penWhite);
                total+=run;
                if(total<0||total>this._width-position) {
                    throw new TiffFormatException("The CCITT Group 4 run length overflows the row.");
                }
                if(run<=63) {
                    break;
                }
            }
            Fill(current,position,position+total,penWhite);
            position+=total;
            penWhite=!penWhite;
        }

        private CcittMode ReadMode() {
            var code=0;
            for(var bits=1; bits<=7; bits++) {
                code=(code<<1)|this._reader.ReadBit();
                switch(bits) {
                    case 1:
                        if(code==0b1) {
                            return CcittMode.Vertical0;
                        }
                        break;
                    case 3:
                        if(code==0b011) {
                            return CcittMode.VerticalR1;
                        }
                        if(code==0b010) {
                            return CcittMode.VerticalL1;
                        }
                        if(code==0b001) {
                            return CcittMode.Horizontal;
                        }
                        break;
                    case 4:
                        if(code==0b0001) {
                            return CcittMode.Pass;
                        }
                        break;
                    case 6:
                        if(code==0b000011) {
                            return CcittMode.VerticalR2;
                        }
                        if(code==0b000010) {
                            return CcittMode.VerticalL2;
                        }
                        break;
                    case 7:
                        if(code==0b0000011) {
                            return CcittMode.VerticalR3;
                        }
                        if(code==0b0000010) {
                            return CcittMode.VerticalL3;
                        }
                        if(code==0b0000001) {
                            var extension=this._reader.ReadBits(3);
                            throw new NotSupportedException($"The CCITT Group 4 extension mode 0b{extension:000} is not supported.");
                        }
                        break;
                }
            }
            throw new TiffFormatException("The CCITT Group 4 stream contains an invalid mode code.");
        }

        private int FindB(bool[]? previous,int position,bool penWhite,bool atStartOfRow,bool findB2) {
            if(previous==null) {
                return this._width;
            }

            var index=position;
            if(atStartOfRow) {
                while(index<this._width&&!previous[index]) {
                    index++;
                }
                if(findB2) {
                    while(index<this._width&&previous[index]) {
                        index++;
                    }
                }
                return index;
            }

            var opposite=penWhite;
            while(index<this._width&&previous[index]==opposite) {
                index++;
            }
            while(index<this._width&&previous[index]!=opposite) {
                index++;
            }
            if(findB2) {
                while(index<this._width&&previous[index]==opposite) {
                    index++;
                }
            }
            return index;
        }

        private void ValidateOffset(int value,int position) {
            if(value<position||value>this._width) {
                throw new TiffFormatException("The CCITT Group 4 stream contains an invalid changing-element offset.");
            }
        }

        private static void Fill(bool[] row,int start,int end,bool white) {
            var value=!white;
            for(var i=start; i<end; i++) {
                row[i]=value;
            }
        }

        private static int GetDelta(CcittMode mode) {
            switch(mode) {
                case CcittMode.Vertical0:
                    return 0;
                case CcittMode.VerticalR1:
                    return 1;
                case CcittMode.VerticalR2:
                    return 2;
                case CcittMode.VerticalR3:
                    return 3;
                case CcittMode.VerticalL1:
                    return -1;
                case CcittMode.VerticalL2:
                    return -2;
                case CcittMode.VerticalL3:
                    return -3;
                default:
                    throw new InvalidOperationException($"Mode {mode} is not a vertical mode.");
            }
        }

        private enum CcittMode {
            Pass,
            Horizontal,
            Vertical0,
            VerticalR1,
            VerticalR2,
            VerticalR3,
            VerticalL1,
            VerticalL2,
            VerticalL3
        }
    }
}
