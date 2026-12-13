using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Encodes and decodes one-dimensional modified Huffman run lengths.
    /// </summary>
    internal static class CcittRunCodec {

        private const int MaxRunCodeBits=13;

        private static readonly CcittCode[] WhiteMakeup=
            Merge(CcittTables.WhiteMakeup,CcittTables.SharedMakeup);

        private static readonly CcittCode[] BlackMakeup=
            Merge(CcittTables.BlackMakeup,CcittTables.SharedMakeup);

        private static readonly CcittCode[] WhiteTerminating=
            ByRunLength(CcittTables.WhiteTerminating);

        private static readonly CcittCode[] BlackTerminating=
            ByRunLength(CcittTables.BlackTerminating);

        internal static int ReadRun(CcittBitReader reader,bool white) {
            var table=white?CcittTables.WhiteLookup:CcittTables.BlackLookup;
            var code=0;
            for(var bits=1; bits<=MaxRunCodeBits; bits++) {
                code=(code<<1)|reader.ReadBit();
                if(table.TryGetValue((bits<<16)|code,out var entry)) {
                    return entry.RunLength;
                }
            }
            throw new TiffFormatException("The CCITT stream contains an invalid run-length code.");
        }

        internal static void WriteRun(CcittBitWriter writer,bool white,int runLength) {
            if(runLength<0) {
                throw new ArgumentOutOfRangeException(nameof(runLength));
            }

            var remaining=runLength;
            while(remaining>=2624) {
                WriteCode(writer,FindMakeup(white,2560));
                remaining-=2560;
            }
            if(remaining>=64) {
                var makeup=FindMakeup(white,remaining);
                WriteCode(writer,makeup);
                remaining-=makeup.RunLength;
            }
            WriteCode(writer,GetTerminating(white,remaining));
        }

        internal static void DecodeLine(CcittBitReader reader,bool[] current,int width) {
            var position=0;
            var white=true;
            while(position<width) {
                var total=0;
                while(true) {
                    var run=ReadRun(reader,white);
                    total+=run;
                    if(total>width-position) {
                        throw new TiffFormatException("The CCITT run length overflows the row.");
                    }
                    if(run<=63) {
                        break;
                    }
                }
                Fill(current,position,position+total,white);
                position+=total;
                white=!white;
            }
        }

        internal static void EncodeLine(CcittBitWriter writer,bool[] current,int width) {
            var position=0;
            var white=true;
            while(position<width) {
                var start=position;
                if(white) {
                    while(position<width&&!current[position]) {
                        position++;
                    }
                } else {
                    while(position<width&&current[position]) {
                        position++;
                    }
                }
                WriteRun(writer,white,position-start);
                white=!white;
            }
        }

        private static void Fill(bool[] row,int start,int end,bool white) {
            var value=!white;
            for(var i=start; i<end; i++) {
                row[i]=value;
            }
        }

        private static void WriteCode(CcittBitWriter writer,CcittCode code) {
            if(code.Bits==0) {
                throw new InvalidOperationException($"No CCITT code for run length {code.RunLength}.");
            }
            writer.WriteBits(code.Code,code.Bits);
        }

        private static CcittCode FindMakeup(bool white,int runLength) {
            var table=white?WhiteMakeup:BlackMakeup;
            var result=default(CcittCode);
            var found=false;
            foreach(var code in table) {
                if(code.RunLength>runLength) {
                    break;
                }
                result=code;
                found=true;
            }
            if(!found) {
                throw new InvalidOperationException($"No CCITT makeup code for run length {runLength}.");
            }
            return result;
        }

        private static CcittCode GetTerminating(bool white,int runLength) {
            var table=white?WhiteTerminating:BlackTerminating;
            if(runLength<0||runLength>=table.Length) {
                throw new InvalidOperationException($"No CCITT terminating code for run length {runLength}.");
            }
            return table[runLength];
        }

        private static CcittCode[] Merge(CcittCode[] first,CcittCode[] second) {
            var result=new CcittCode[first.Length+second.Length];
            Array.Copy(first,0,result,0,first.Length);
            Array.Copy(second,0,result,first.Length,second.Length);
            Array.Sort(result,(left,right)=>left.RunLength.CompareTo(right.RunLength));
            return result;
        }

        private static CcittCode[] ByRunLength(CcittCode[] codes) {
            var result=new CcittCode[64];
            foreach(var code in codes) {
                result[code.RunLength]=code;
            }
            return result;
        }
    }
}
