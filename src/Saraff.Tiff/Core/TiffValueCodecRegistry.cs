using System;
using System.Collections.Generic;
using System.Threading;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Maintains a thread-safe set of <see cref="ITiffValueCodec"/> instances that extend
    /// the set of supported TIFF data types.
    /// </summary>
    /// <remarks>
    /// Built-in TIFF data types are handled by the library and do not require a codec.
    /// Use <see cref="Default"/> to register process-wide codecs, or pass a separate
    /// registry through <see cref="TiffReaderOptions.ValueCodecs"/> and
    /// <see cref="TiffWriterOptions.ValueCodecs"/>.
    /// </remarks>
    public sealed class TiffValueCodecRegistry {

        private readonly object _sync=new object();

        private Dictionary<TiffDataType,ITiffValueCodec> _codecs=new Dictionary<TiffDataType,ITiffValueCodec>();

        /// <summary>
        /// Gets the process-wide registry used by default.
        /// </summary>
        public static TiffValueCodecRegistry Default { get; }=new TiffValueCodecRegistry();

        /// <summary>
        /// Registers a value codec.
        /// </summary>
        /// <param name="codec">The codec to register.</param>
        /// <exception cref="ArgumentException">The data type is built in or already registered.</exception>
        public void Register(ITiffValueCodec codec) {
            this.RegisterCore(codec,false);
        }

        /// <summary>
        /// Registers a value codec, replacing an existing codec for the same data type.
        /// </summary>
        /// <param name="codec">The codec to register.</param>
        public void RegisterOrReplace(ITiffValueCodec codec) {
            this.RegisterCore(codec,true);
        }

        private void RegisterCore(ITiffValueCodec codec,bool replace) {
            if(codec==null) {
                throw new ArgumentNullException(nameof(codec));
            }
            if(codec.DataType==TiffDataType.TIFF_NOTYPE) {
                throw new ArgumentException("TIFF_NOTYPE cannot be handled by a value codec.",nameof(codec));
            }
            if(codec.Size<=0) {
                throw new ArgumentException("A value codec must report a positive value size.",nameof(codec));
            }
            if(codec.ClrType==null) {
                throw new ArgumentException("A value codec must report a CLR type.",nameof(codec));
            }
            if(TiffTypeTable.IsBuiltIn(codec.DataType)) {
                throw new ArgumentException(
                    $"The TIFF data type '{(ushort)codec.DataType}' is built in and cannot be overridden.",
                    nameof(codec));
            }

            lock(this._sync) {
                if(!replace&&this._codecs.ContainsKey(codec.DataType)) {
                    throw new ArgumentException(
                        $"A value codec for the TIFF data type '{(ushort)codec.DataType}' is already registered.",
                        nameof(codec));
                }
                var copy=new Dictionary<TiffDataType,ITiffValueCodec>(this._codecs) {
                    [codec.DataType]=codec
                };
                Volatile.Write(ref this._codecs,copy);
            }
        }

        /// <summary>
        /// Tries to get the codec registered for the specified TIFF data type.
        /// </summary>
        /// <param name="dataType">The TIFF data type.</param>
        /// <param name="codec">The registered codec, if any.</param>
        /// <returns><c>true</c> if a codec is registered; otherwise, <c>false</c>.</returns>
        public bool TryGet(TiffDataType dataType,out ITiffValueCodec? codec) {
            return Volatile.Read(ref this._codecs).TryGetValue(dataType,out codec);
        }

        /// <summary>
        /// Gets the codec registered for the specified TIFF data type.
        /// </summary>
        /// <param name="dataType">The TIFF data type.</param>
        /// <returns>The registered codec.</returns>
        /// <exception cref="NotSupportedException">No codec is registered for the data type.</exception>
        public ITiffValueCodec Get(TiffDataType dataType) {
            if(this.TryGet(dataType,out var codec)) {
                return codec!;
            }
            throw new NotSupportedException($"No value codec is registered for TIFF data type '{(ushort)dataType}'.");
        }

        /// <summary>
        /// Determines whether a codec is registered for the specified TIFF data type.
        /// </summary>
        /// <param name="dataType">The TIFF data type.</param>
        /// <returns><c>true</c> if a codec is registered; otherwise, <c>false</c>.</returns>
        public bool Contains(TiffDataType dataType) {
            return Volatile.Read(ref this._codecs).ContainsKey(dataType);
        }
    }
}
