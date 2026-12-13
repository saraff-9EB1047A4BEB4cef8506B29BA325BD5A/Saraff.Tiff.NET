using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Encodes and decodes CCITT modified Huffman RLE (compression 2) and its
    /// word-aligned variant (compression 32771).
    /// </summary>
    public sealed class CcittRleCodec:ITiffCompressionCodec {

        private readonly TiffCompression _compression;

        private readonly bool _wordAlign;

        /// <summary>
        /// Initializes a new instance of the <see cref="CcittRleCodec"/> class.
        /// </summary>
        /// <param name="compression">Either <see cref="TiffCompression.CCITTRLE"/> or <see cref="TiffCompression.CCITTRLEW"/>.</param>
        public CcittRleCodec(TiffCompression compression) {
            if(compression!=TiffCompression.CCITTRLE&&compression!=TiffCompression.CCITTRLEW) {
                throw new ArgumentException(
                    "The CCITT RLE codec supports only CCITTRLE and CCITTRLEW.",
                    nameof(compression));
            }
            this._compression=compression;
            this._wordAlign=compression==TiffCompression.CCITTRLEW;
        }

        /// <inheritdoc/>
        public TiffCompression Compression => this._compression;

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            var settings=CcittCodecParameters.Resolve(context);
            CcittCodecParameters.ValidateInput(data,settings);

            var writer=new CcittBitWriter(settings.LsbFirst);
            var row=new bool[settings.Width];
            var boundary=this._wordAlign?16:8;
            for(var y=0; y<settings.Rows; y++) {
                CcittRaster.UnpackRow(data,y*settings.Stride,row,settings.Width,settings.LsbFirst);
                CcittRunCodec.EncodeLine(writer,row,settings.Width);
                writer.AlignTo(boundary);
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

            var output=new byte[(int)settings.DecodedLength];
            var reader=new CcittBitReader(data,settings.LsbFirst);
            var row=new bool[settings.Width];
            var boundary=this._wordAlign?16:8;
            for(var y=0; y<settings.Rows; y++) {
                CcittRunCodec.DecodeLine(reader,row,settings.Width);
                CcittRaster.PackRow(row,output,y*settings.Stride,settings.Width,settings.LsbFirst);
                if(y<settings.Rows-1) {
                    reader.AlignTo(boundary);
                }
            }
            return output;
        }
    }
}
