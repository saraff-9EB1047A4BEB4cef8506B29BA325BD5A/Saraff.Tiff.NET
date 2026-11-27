using System;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Reads and writes a single value of a custom TIFF data type.
    /// </summary>
    /// <remarks>
    /// Register an implementation with <see cref="TiffValueCodecRegistry"/> to support
    /// TIFF data types that are not built into the library, such as vendor-specific types.
    /// Built-in TIFF data types are handled by the library and cannot be overridden.
    /// </remarks>
    public interface ITiffValueCodec {

        /// <summary>
        /// Gets the TIFF data type handled by this codec.
        /// </summary>
        TiffDataType DataType { get; }

        /// <summary>
        /// Gets the size, in bytes, of a single encoded value.
        /// </summary>
        int Size { get; }

        /// <summary>
        /// Gets the CLR type of a decoded value.
        /// </summary>
        Type ClrType { get; }

        /// <summary>
        /// Decodes a single value.
        /// </summary>
        /// <param name="data">The buffer containing the encoded value.</param>
        /// <param name="offset">The offset of the value within <paramref name="data"/>.</param>
        /// <param name="byteOrder">The byte order of the TIFF stream.</param>
        /// <returns>The decoded value.</returns>
        object Read(byte[] data,int offset,TiffByteOrder byteOrder);

        /// <summary>
        /// Encodes a single value.
        /// </summary>
        /// <param name="data">The buffer that receives the encoded value. The buffer contains at least <see cref="Size"/> bytes starting at <paramref name="offset"/>.</param>
        /// <param name="offset">The offset at which the value is written.</param>
        /// <param name="value">The value to encode.</param>
        /// <param name="byteOrder">The byte order of the TIFF stream.</param>
        void Write(byte[] data,int offset,object value,TiffByteOrder byteOrder);
    }
}
