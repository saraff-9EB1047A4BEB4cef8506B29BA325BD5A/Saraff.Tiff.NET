using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Encodes and decodes CCITT Group 3 (T.4) compressed bilevel TIFF strips.
    /// </summary>
    /// <remarks>
    /// The encoder writes one-dimensional lines, or the first line as 1D followed
    /// by 2D lines when <see cref="TiffTags.T4Options"/> requests 2D coding.
    /// Fill bits are skipped when decoding and are not emitted when encoding.
    /// </remarks>
    public sealed class CcittGroup3Codec:ITiffCompressionCodec {

        /// <inheritdoc/>
        public TiffCompression Compression => TiffCompression.CCITTFAX3;

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            var settings=CcittCodecParameters.Resolve(context);
            CcittCodecParameters.ValidateInput(data,settings);

            var t4Options=context.GetInt32(TiffTags.T4Options,0);
            var twoDimensional=(t4Options&(int)TiffGroup4Options._2DENCODING)!=0;
            var fillBits=(t4Options&(int)TiffGroup4Options.FILLBITS)!=0;
            var writer=new CcittBitWriter(settings.LsbFirst);
            var current=new bool[settings.Width];
            var previous=new bool[settings.Width];

            for(var y=0; y<settings.Rows; y++) {
                CcittRaster.UnpackRow(data,y*settings.Stride,current,settings.Width,settings.LsbFirst);
                WriteEol(writer,fillBits);

                if(twoDimensional&&y%2!=0) {
                    writer.WriteBit(0);
                    CcittGroup4Encoder.EncodeLine(writer,current,previous,settings.Width);
                } else {
                    if(twoDimensional) {
                        writer.WriteBit(1);
                    }
                    CcittRunCodec.EncodeLine(writer,current,settings.Width);
                }

                var swap=previous;
                previous=current;
                current=swap;
            }

            return writer.ToArray();
        }

        /// <inheritdoc/>
        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }

            var settings=CcittCodecParameters.Resolve(context);
            CcittCodecParameters.ValidateDecodedLimit(settings,context.MaxDecodedBytes);

            var twoDimensional=(context.GetInt32(TiffTags.T4Options,0)&(int)TiffGroup4Options._2DENCODING)!=0;
            var output=new byte[(int)settings.DecodedLength];
            var reader=new CcittBitReader(data,settings.LsbFirst);
            var twoDimensionalDecoder=new CcittGroup4Decoder(reader,settings.Width);
            var current=new bool[settings.Width];
            var previous=new bool[settings.Width];
            var hasPrevious=false;

            for(var y=0; y<settings.Rows; y++) {
                ReadEol(reader);

                var oneDimensional=true;
                if(twoDimensional) {
                    oneDimensional=reader.ReadBit()!=0;
                    if(!oneDimensional&&!hasPrevious) {
                        throw new TiffFormatException("The first CCITT Group 3 2D line must be coded as 1D.");
                    }
                }

                if(oneDimensional) {
                    CcittRunCodec.DecodeLine(reader,current,settings.Width);
                } else {
                    twoDimensionalDecoder.DecodeRow(current,previous);
                }

                CcittRaster.PackRow(current,output,y*settings.Stride,settings.Width,settings.LsbFirst);
                var swap=previous;
                previous=current;
                current=swap;
                hasPrevious=true;
            }
            return output;
        }

        private static void WriteEol(CcittBitWriter writer,bool fillBits) {
            if(fillBits) {
                while((writer.TotalBits+12)%8!=0) {
                    writer.WriteBit(0);
                }
            }
            writer.WriteBits(1,12);
        }

        private static void ReadEol(CcittBitReader reader) {
            var zeros=0;
            while(true) {
                if(reader.ReadBit()==0) {
                    zeros++;
                    continue;
                }
                if(zeros>=11) {
                    return;
                }
                throw new TiffFormatException("The CCITT Group 3 stream is missing an EOL code.");
            }
        }
    }
}
