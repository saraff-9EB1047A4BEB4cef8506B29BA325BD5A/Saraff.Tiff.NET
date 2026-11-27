using System;
using System.Collections.Generic;
using System.Threading;
using Saraff.Tiff.Compression;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Maintains a thread-safe set of <see cref="ITiffCompressionCodec"/> instances.
    /// </summary>
    /// <remarks>
    /// A new registry contains the codecs built into the library: <c>NONE</c>,
    /// <c>PackBits</c>, <c>Deflate</c> (both identifiers), and <c>LZW</c>.
    /// Use <see cref="Default"/> to register process-wide codecs, or pass a separate
    /// registry through <see cref="TiffReaderOptions.Codecs"/> and
    /// <see cref="TiffWriterOptions.Codecs"/>.
    /// </remarks>
    public sealed class TiffCodecRegistry {

        private readonly object _sync=new object();

        private Dictionary<TiffCompression,ITiffCompressionCodec> _codecs;

        /// <summary>
        /// Gets the process-wide registry used by default.
        /// </summary>
        public static TiffCodecRegistry Default { get; }=new TiffCodecRegistry();

        /// <summary>
        /// Initializes a new registry that contains the built-in codecs.
        /// </summary>
        public TiffCodecRegistry():this(true) {
        }

        private TiffCodecRegistry(bool includeBuiltInCodecs) {
            this._codecs=new Dictionary<TiffCompression,ITiffCompressionCodec>();
            if(includeBuiltInCodecs) {
                TiffBuiltInCodecs.Register(this);
            }
        }

        /// <summary>
        /// Creates a registry without any codecs.
        /// </summary>
        /// <returns>An empty registry.</returns>
        public static TiffCodecRegistry CreateEmpty() {
            return new TiffCodecRegistry(false);
        }

        /// <summary>
        /// Registers a compression codec.
        /// </summary>
        /// <param name="codec">The codec to register.</param>
        /// <exception cref="ArgumentException">A codec for the compression scheme is already registered.</exception>
        public void Register(ITiffCompressionCodec codec) {
            this.RegisterCore(codec,false);
        }

        /// <summary>
        /// Registers a compression codec, replacing an existing codec for the same scheme.
        /// </summary>
        /// <param name="codec">The codec to register.</param>
        public void RegisterOrReplace(ITiffCompressionCodec codec) {
            this.RegisterCore(codec,true);
        }

        private void RegisterCore(ITiffCompressionCodec codec,bool replace) {
            if(codec==null) {
                throw new ArgumentNullException(nameof(codec));
            }
            lock(this._sync) {
                if(!replace&&this._codecs.ContainsKey(codec.Compression)) {
                    throw new ArgumentException(
                        $"A codec for compression '{(ushort)codec.Compression}' is already registered.",
                        nameof(codec));
                }
                var copy=new Dictionary<TiffCompression,ITiffCompressionCodec>(this._codecs) {
                    [codec.Compression]=codec
                };
                Volatile.Write(ref this._codecs,copy);
            }
        }

        /// <summary>
        /// Tries to get the codec registered for the specified compression scheme.
        /// </summary>
        /// <param name="compression">The compression scheme.</param>
        /// <param name="codec">The registered codec, if any.</param>
        /// <returns><c>true</c> if a codec is registered; otherwise, <c>false</c>.</returns>
        public bool TryGet(TiffCompression compression,out ITiffCompressionCodec? codec) {
            return Volatile.Read(ref this._codecs).TryGetValue(compression,out codec);
        }

        /// <summary>
        /// Gets the codec registered for the specified compression scheme.
        /// </summary>
        /// <param name="compression">The compression scheme.</param>
        /// <returns>The registered codec.</returns>
        /// <exception cref="NotSupportedException">No codec is registered for the compression scheme.</exception>
        public ITiffCompressionCodec Get(TiffCompression compression) {
            if(this.TryGet(compression,out var codec)) {
                return codec!;
            }
            throw new NotSupportedException($"No codec is registered for compression '{(ushort)compression}'.");
        }

        /// <summary>
        /// Determines whether a codec is registered for the specified compression scheme.
        /// </summary>
        /// <param name="compression">The compression scheme.</param>
        /// <returns><c>true</c> if a codec is registered; otherwise, <c>false</c>.</returns>
        public bool Contains(TiffCompression compression) {
            return Volatile.Read(ref this._codecs).ContainsKey(compression);
        }
    }
}
