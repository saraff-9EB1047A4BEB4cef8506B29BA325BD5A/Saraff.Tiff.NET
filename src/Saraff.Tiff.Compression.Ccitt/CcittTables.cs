using System;
using System.Collections.Generic;

namespace Saraff.Tiff.Compression.Ccitt {

    internal readonly struct CcittCode {

        internal CcittCode(int runLength,int code,int bits) {
            this.RunLength=runLength;
            this.Code=code;
            this.Bits=bits;
        }

        internal int RunLength { get; }

        internal int Code { get; }

        internal int Bits { get; }
    }

    /// <summary>
    /// Modified Huffman run-length tables from ITU-T Recommendations T.4 and T.6.
    /// </summary>
    internal static class CcittTables {

        internal static readonly CcittCode[] WhiteTerminating = {
            new CcittCode(0,0b00110101,8),
            new CcittCode(1,0b000111,6),
            new CcittCode(2,0b0111,4),
            new CcittCode(3,0b1000,4),
            new CcittCode(4,0b1011,4),
            new CcittCode(5,0b1100,4),
            new CcittCode(6,0b1110,4),
            new CcittCode(7,0b1111,4),
            new CcittCode(8,0b10011,5),
            new CcittCode(9,0b10100,5),
            new CcittCode(10,0b00111,5),
            new CcittCode(11,0b01000,5),
            new CcittCode(12,0b001000,6),
            new CcittCode(13,0b000011,6),
            new CcittCode(14,0b110100,6),
            new CcittCode(15,0b110101,6),
            new CcittCode(16,0b101010,6),
            new CcittCode(17,0b101011,6),
            new CcittCode(18,0b0100111,7),
            new CcittCode(19,0b0001100,7),
            new CcittCode(20,0b0001000,7),
            new CcittCode(21,0b0010111,7),
            new CcittCode(22,0b0000011,7),
            new CcittCode(23,0b0000100,7),
            new CcittCode(24,0b0101000,7),
            new CcittCode(25,0b0101011,7),
            new CcittCode(26,0b0010011,7),
            new CcittCode(27,0b0100100,7),
            new CcittCode(28,0b0011000,7),
            new CcittCode(29,0b00000010,8),
            new CcittCode(30,0b00000011,8),
            new CcittCode(31,0b00011010,8),
            new CcittCode(32,0b00011011,8),
            new CcittCode(33,0b00010010,8),
            new CcittCode(34,0b00010011,8),
            new CcittCode(35,0b00010100,8),
            new CcittCode(36,0b00010101,8),
            new CcittCode(37,0b00010110,8),
            new CcittCode(38,0b00010111,8),
            new CcittCode(39,0b00101000,8),
            new CcittCode(40,0b00101001,8),
            new CcittCode(41,0b00101010,8),
            new CcittCode(42,0b00101011,8),
            new CcittCode(43,0b00101100,8),
            new CcittCode(44,0b00101101,8),
            new CcittCode(45,0b00000100,8),
            new CcittCode(46,0b00000101,8),
            new CcittCode(47,0b00001010,8),
            new CcittCode(48,0b00001011,8),
            new CcittCode(49,0b01010010,8),
            new CcittCode(50,0b01010011,8),
            new CcittCode(51,0b01010100,8),
            new CcittCode(52,0b01010101,8),
            new CcittCode(53,0b00100100,8),
            new CcittCode(54,0b00100101,8),
            new CcittCode(55,0b01011000,8),
            new CcittCode(56,0b01011001,8),
            new CcittCode(57,0b01011010,8),
            new CcittCode(58,0b01011011,8),
            new CcittCode(59,0b01001010,8),
            new CcittCode(60,0b01001011,8),
            new CcittCode(61,0b00110010,8),
            new CcittCode(62,0b00110011,8),
            new CcittCode(63,0b00110100,8)
        };

        internal static readonly CcittCode[] WhiteMakeup = {
            new CcittCode(64,0b11011,5),
            new CcittCode(128,0b10010,5),
            new CcittCode(192,0b010111,6),
            new CcittCode(256,0b0110111,7),
            new CcittCode(320,0b00110110,8),
            new CcittCode(384,0b00110111,8),
            new CcittCode(448,0b01100100,8),
            new CcittCode(512,0b01100101,8),
            new CcittCode(576,0b01101000,8),
            new CcittCode(640,0b01100111,8),
            new CcittCode(704,0b011001100,9),
            new CcittCode(768,0b011001101,9),
            new CcittCode(832,0b011010010,9),
            new CcittCode(896,0b011010011,9),
            new CcittCode(960,0b011010100,9),
            new CcittCode(1024,0b011010101,9),
            new CcittCode(1088,0b011010110,9),
            new CcittCode(1152,0b011010111,9),
            new CcittCode(1216,0b011011000,9),
            new CcittCode(1280,0b011011001,9),
            new CcittCode(1344,0b011011010,9),
            new CcittCode(1408,0b011011011,9),
            new CcittCode(1472,0b010011000,9),
            new CcittCode(1536,0b010011001,9),
            new CcittCode(1600,0b010011010,9),
            new CcittCode(1664,0b011000,6),
            new CcittCode(1728,0b010011011,9)
        };

        internal static readonly CcittCode[] BlackTerminating = {
            new CcittCode(0,0b0000110111,10),
            new CcittCode(1,0b010,3),
            new CcittCode(2,0b11,2),
            new CcittCode(3,0b10,2),
            new CcittCode(4,0b011,3),
            new CcittCode(5,0b0011,4),
            new CcittCode(6,0b0010,4),
            new CcittCode(7,0b00011,5),
            new CcittCode(8,0b000101,6),
            new CcittCode(9,0b000100,6),
            new CcittCode(10,0b0000100,7),
            new CcittCode(11,0b0000101,7),
            new CcittCode(12,0b0000111,7),
            new CcittCode(13,0b00000100,8),
            new CcittCode(14,0b00000111,8),
            new CcittCode(15,0b000011000,9),
            new CcittCode(16,0b0000010111,10),
            new CcittCode(17,0b0000011000,10),
            new CcittCode(18,0b0000001000,10),
            new CcittCode(19,0b00001100111,11),
            new CcittCode(20,0b00001101000,11),
            new CcittCode(21,0b00001101100,11),
            new CcittCode(22,0b00000110111,11),
            new CcittCode(23,0b00000101000,11),
            new CcittCode(24,0b00000010111,11),
            new CcittCode(25,0b00000011000,11),
            new CcittCode(26,0b000011001010,12),
            new CcittCode(27,0b000011001011,12),
            new CcittCode(28,0b000011001100,12),
            new CcittCode(29,0b000011001101,12),
            new CcittCode(30,0b000001101000,12),
            new CcittCode(31,0b000001101001,12),
            new CcittCode(32,0b000001101010,12),
            new CcittCode(33,0b000001101011,12),
            new CcittCode(34,0b000011010010,12),
            new CcittCode(35,0b000011010011,12),
            new CcittCode(36,0b000011010100,12),
            new CcittCode(37,0b000011010101,12),
            new CcittCode(38,0b000011010110,12),
            new CcittCode(39,0b000011010111,12),
            new CcittCode(40,0b000001101100,12),
            new CcittCode(41,0b000001101101,12),
            new CcittCode(42,0b000011011010,12),
            new CcittCode(43,0b000011011011,12),
            new CcittCode(44,0b000001010100,12),
            new CcittCode(45,0b000001010101,12),
            new CcittCode(46,0b000001010110,12),
            new CcittCode(47,0b000001010111,12),
            new CcittCode(48,0b000001100100,12),
            new CcittCode(49,0b000001100101,12),
            new CcittCode(50,0b000001010010,12),
            new CcittCode(51,0b000001010011,12),
            new CcittCode(52,0b000000100100,12),
            new CcittCode(53,0b000000110111,12),
            new CcittCode(54,0b000000111000,12),
            new CcittCode(55,0b000000100111,12),
            new CcittCode(56,0b000000101000,12),
            new CcittCode(57,0b000001011000,12),
            new CcittCode(58,0b000001011001,12),
            new CcittCode(59,0b000000101011,12),
            new CcittCode(60,0b000000101100,12),
            new CcittCode(61,0b000001011010,12),
            new CcittCode(62,0b000001100110,12),
            new CcittCode(63,0b000001100111,12)
        };

        internal static readonly CcittCode[] BlackMakeup = {
            new CcittCode(64,0b0000001111,10),
            new CcittCode(128,0b000011001000,12),
            new CcittCode(192,0b000011001001,12),
            new CcittCode(256,0b000001011011,12),
            new CcittCode(320,0b000000110011,12),
            new CcittCode(384,0b000000110100,12),
            new CcittCode(448,0b000000110101,12),
            new CcittCode(512,0b0000001101100,13),
            new CcittCode(576,0b0000001101101,13),
            new CcittCode(640,0b0000001001010,13),
            new CcittCode(704,0b0000001001011,13),
            new CcittCode(768,0b0000001001100,13),
            new CcittCode(832,0b0000001001101,13),
            new CcittCode(896,0b0000001110010,13),
            new CcittCode(960,0b0000001110011,13),
            new CcittCode(1024,0b0000001110100,13),
            new CcittCode(1088,0b0000001110101,13),
            new CcittCode(1152,0b0000001110110,13),
            new CcittCode(1216,0b0000001110111,13),
            new CcittCode(1280,0b0000001010010,13),
            new CcittCode(1344,0b0000001010011,13),
            new CcittCode(1408,0b0000001010100,13),
            new CcittCode(1472,0b0000001010101,13),
            new CcittCode(1536,0b0000001011010,13),
            new CcittCode(1600,0b0000001011011,13),
            new CcittCode(1664,0b0000001100100,13),
            new CcittCode(1728,0b0000001100101,13)
        };

        internal static readonly CcittCode[] SharedMakeup = {
            new CcittCode(1792,0b00000001000,11),
            new CcittCode(1856,0b00000001100,11),
            new CcittCode(1920,0b00000001101,11),
            new CcittCode(1984,0b000000010010,12),
            new CcittCode(2048,0b000000010011,12),
            new CcittCode(2112,0b000000010100,12),
            new CcittCode(2176,0b000000010101,12),
            new CcittCode(2240,0b000000010110,12),
            new CcittCode(2304,0b000000010111,12),
            new CcittCode(2368,0b000000011100,12),
            new CcittCode(2432,0b000000011101,12),
            new CcittCode(2496,0b000000011110,12),
            new CcittCode(2560,0b000000011111,12)
        };

        internal static readonly Dictionary<int,CcittCode> WhiteLookup=
            Build(WhiteTerminating,WhiteMakeup,SharedMakeup);

        internal static readonly Dictionary<int,CcittCode> BlackLookup=
            Build(BlackTerminating,BlackMakeup,SharedMakeup);

        private static Dictionary<int,CcittCode> Build(params CcittCode[][] groups) {
            var result=new Dictionary<int,CcittCode>();
            foreach(var group in groups) {
                foreach(var code in group) {
                    var key=(code.Bits<<16)|code.Code;
                    if(result.ContainsKey(key)) {
                        throw new InvalidOperationException($"Duplicate CCITT code 0b{code.Code:X} with {code.Bits} bits.");
                    }
                    result.Add(key,code);
                }
            }
            return result;
        }
    }
}
