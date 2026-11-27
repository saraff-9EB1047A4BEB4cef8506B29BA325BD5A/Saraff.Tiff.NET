using System;
using System.IO.Compression;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// Implements TIFF Deflate compression using the zlib container format.
    /// </summary>
    /// <remarks>
    /// Both <see cref="TiffCompression.ADOBE_DEFLATE"/> and
    /// <see cref="TiffCompression.DEFLATE"/> use the same wire format.
    /// </remarks>
    public sealed class DeflateCodec:ITiffCompressionCodec {

        private readonly CompressionLevel _level;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeflateCodec"/> class
        /// for <see cref="TiffCompression.ADOBE_DEFLATE"/>.
        /// </summary>
        public DeflateCodec():this(TiffCompression.ADOBE_DEFLATE,CompressionLevel.Optimal) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DeflateCodec"/> class.
        /// </summary>
        /// <param name="compression">The compression identifier handled by this codec.</param>
        public DeflateCodec(TiffCompression compression):this(compression,CompressionLevel.Optimal) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DeflateCodec"/> class.
        /// </summary>
        /// <param name="compression">The compression identifier handled by this codec.</param>
        /// <param name="level">The Deflate compression level.</param>
        public DeflateCodec(TiffCompression compression,CompressionLevel level) {
            if(compression!=TiffCompression.ADOBE_DEFLATE&&compression!=TiffCompression.DEFLATE) {
                throw new ArgumentException(
                    $"The Deflate codec cannot handle compression '{(ushort)compression}'.",
                    nameof(compression));
            }
            this.Compression=compression;
            this._level=level;
        }

        /// <inheritdoc/>
        public TiffCompression Compression { get; }

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }
            return ZlibContainer.Compress(TiffPredictor.Encode(data,context),this._level);
        }

        /// <inheritdoc/>
        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }
            return TiffPredictor.Decode(ZlibContainer.Decompress(data,context.MaxDecodedBytes),context);
        }
    }
}
