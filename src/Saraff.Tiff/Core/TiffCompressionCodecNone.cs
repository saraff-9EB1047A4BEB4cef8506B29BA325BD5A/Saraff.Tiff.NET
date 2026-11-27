using System;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// A pass-through codec for <see cref="TiffCompression.NONE"/>.
    /// </summary>
    /// <remarks>
    /// The codec returns the input array without copying it.
    /// </remarks>
    public sealed class TiffCompressionCodecNone:ITiffCompressionCodec {

        /// <inheritdoc/>
        public TiffCompression Compression => TiffCompression.NONE;

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            return Validate(data);
        }

        /// <inheritdoc/>
        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            return Validate(data);
        }

        private static byte[] Validate(byte[] data) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            return data;
        }
    }
}
