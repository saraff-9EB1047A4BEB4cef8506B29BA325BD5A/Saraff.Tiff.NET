using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Encodes and decodes CCITT Group 4 (T.6) compressed bilevel TIFF strips.
    /// </summary>
    public sealed class CcittGroup4Codec:ITiffCompressionCodec {

        /// <inheritdoc/>
        public TiffCompression Compression => TiffCompression.CCITTFAX4;

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            var settings=CcittCodecParameters.Resolve(context);
            CcittCodecParameters.ValidateInput(data,settings);
            return CcittGroup4Encoder.Encode(data,settings.Width,settings.Rows,settings.LsbFirst);
        }

        /// <inheritdoc/>
        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            var settings=CcittCodecParameters.Resolve(context);
            return CcittGroup4Decoder.Decode(
                data,
                settings.Width,
                settings.Rows,
                settings.LsbFirst,
                context.MaxDecodedBytes);
        }
    }
}
