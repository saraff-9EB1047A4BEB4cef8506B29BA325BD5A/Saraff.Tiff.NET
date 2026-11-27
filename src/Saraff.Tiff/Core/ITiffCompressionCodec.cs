using System;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Encodes and decodes TIFF data blocks for a compression scheme.
    /// </summary>
    /// <remarks>
    /// Register an implementation with <see cref="TiffCodecRegistry"/> to support a
    /// compression scheme that is not built into the library. The library itself does
    /// not implement any compression scheme other than <see cref="TiffCompression.NONE"/>.
    /// Implementations should be stateless or create per-call state, because a single
    /// codec instance may be used concurrently.
    /// </remarks>
    public interface ITiffCompressionCodec {

        /// <summary>
        /// Gets the compression scheme handled by this codec.
        /// </summary>
        TiffCompression Compression { get; }

        /// <summary>
        /// Compresses a data block.
        /// </summary>
        /// <param name="data">The uncompressed data.</param>
        /// <param name="context">The context that describes the data block.</param>
        /// <returns>The compressed data.</returns>
        byte[] Compress(byte[] data,TiffCodecContext context);

        /// <summary>
        /// Decompresses a data block.
        /// </summary>
        /// <param name="data">The compressed data.</param>
        /// <param name="context">The context that describes the data block.</param>
        /// <returns>The uncompressed data.</returns>
        byte[] Decompress(byte[] data,TiffCodecContext context);
    }
}
