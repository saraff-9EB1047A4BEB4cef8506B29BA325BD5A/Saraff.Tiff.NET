using System;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Encodes bilevel rows with the CCITT T.6 two-dimensional coding scheme.
    /// </summary>
    internal static class CcittGroup4Encoder {

        internal static byte[] Encode(byte[] data,int width,int rows,bool lsbFirst) {
            var stride=(width+7)/8;
            var writer=new CcittBitWriter(lsbFirst);
            var current=new bool[width];
            var previous=new bool[width];
            var hasPrevious=false;

            for(var row=0; row<rows; row++) {
                CcittRaster.UnpackRow(data,row*stride,current,width,lsbFirst);
                EncodeLine(writer,current,hasPrevious?previous:null,width);
                var swap=previous;
                previous=current;
                current=swap;
                hasPrevious=true;
            }

            writer.WriteBits(1,12);
            writer.WriteBits(1,12);
            return writer.ToArray();
        }

        internal static void EncodeLine(CcittBitWriter writer,bool[] current,bool[]? reference,int width) {
            var position=0;
            var atStartOfRow=true;
            var penWhite=true;

            while(position<width) {
                var a1=NextChange(current,position,penWhite,width);
                var b1=FindB(reference,position,penWhite,atStartOfRow,false,width);
                var b2=FindB(reference,position,penWhite,atStartOfRow,true,width);

                if(b2>position&&b2<a1) {
                    writer.WriteBits(0b0001,4);
                    position=b2;
                } else {
                    var delta=a1-b1;
                    if(delta>=-3&&delta<=3) {
                        WriteVertical(writer,delta);
                        position=a1;
                        penWhite=!penWhite;
                    } else {
                        var a2=NextChange(current,a1,!penWhite,width);
                        writer.WriteBits(0b001,3);
                        CcittRunCodec.WriteRun(writer,penWhite,a1-position);
                        CcittRunCodec.WriteRun(writer,!penWhite,a2-a1);
                        position=a2;
                    }
                }
                atStartOfRow=false;
            }
        }

        private static int NextChange(bool[] row,int position,bool white,int width) {
            if(white) {
                while(position<width&&!row[position]) {
                    position++;
                }
            } else {
                while(position<width&&row[position]) {
                    position++;
                }
            }
            return position;
        }

        private static int FindB(bool[]? reference,int position,bool penWhite,bool atStartOfRow,bool findB2,int width) {
            if(reference==null) {
                return width;
            }

            var index=position;
            if(atStartOfRow) {
                while(index<width&&!reference[index]) {
                    index++;
                }
                if(findB2) {
                    while(index<width&&reference[index]) {
                        index++;
                    }
                }
                return index;
            }

            var opposite=penWhite;
            while(index<width&&reference[index]==opposite) {
                index++;
            }
            while(index<width&&reference[index]!=opposite) {
                index++;
            }
            if(findB2) {
                while(index<width&&reference[index]==opposite) {
                    index++;
                }
            }
            return index;
        }

        private static void WriteVertical(CcittBitWriter writer,int delta) {
            switch(delta) {
                case 0:
                    writer.WriteBits(0b1,1);
                    break;
                case 1:
                    writer.WriteBits(0b011,3);
                    break;
                case 2:
                    writer.WriteBits(0b000011,6);
                    break;
                case 3:
                    writer.WriteBits(0b0000011,7);
                    break;
                case -1:
                    writer.WriteBits(0b010,3);
                    break;
                case -2:
                    writer.WriteBits(0b000010,6);
                    break;
                case -3:
                    writer.WriteBits(0b0000010,7);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(delta));
            }
        }
    }
}
