using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Saraff.Tiff.Core;

namespace Saraff.Tiff {

    /// <summary>
    /// Provides a writer that gives fast, non-cached, forward-only access to TIFF data.
    /// </summary>
    public abstract class TiffWriter:IDisposable {

        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffWriter"/> class.
        /// </summary>
        /// <param name="stream">The stream that receives TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the writer is disposed.</param>
        protected TiffWriter(Stream stream,bool leaveOpen):this(stream,leaveOpen,TiffCodecRegistry.Default,TiffValueCodecRegistry.Default) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffWriter"/> class.
        /// </summary>
        /// <param name="stream">The stream that receives TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the writer is disposed.</param>
        /// <param name="codecs">The registry of compression codecs used to encode data blocks.</param>
        protected TiffWriter(Stream stream,bool leaveOpen,TiffCodecRegistry codecs):this(stream,leaveOpen,codecs,TiffValueCodecRegistry.Default) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffWriter"/> class.
        /// </summary>
        /// <param name="stream">The stream that receives TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the writer is disposed.</param>
        /// <param name="codecs">The registry of compression codecs used to encode data blocks.</param>
        /// <param name="valueCodecs">The registry of value codecs used to write custom TIFF data types.</param>
        protected TiffWriter(Stream stream,bool leaveOpen,TiffCodecRegistry codecs,TiffValueCodecRegistry valueCodecs) {
            this.BaseStream=stream??throw new ArgumentNullException(nameof(stream));
            this.LeaveOpen=leaveOpen;
            this.Codecs=codecs??throw new ArgumentNullException(nameof(codecs));
            this.ValueCodecs=valueCodecs??throw new ArgumentNullException(nameof(valueCodecs));
        }

        /// <summary>
        /// Creates a new <see cref="TiffWriter"/> instance using the specified stream.
        /// </summary>
        /// <param name="stream">The stream that receives TIFF data.</param>
        /// <returns>A writer for the specified stream.</returns>
        public static TiffWriter Create(Stream stream) {
            return TiffWriter.Create(stream,new TiffWriterOptions());
        }

        /// <summary>
        /// Creates a new <see cref="TiffWriter"/> instance using the specified stream and options.
        /// </summary>
        /// <param name="stream">The stream that receives TIFF data.</param>
        /// <param name="options">The writer options.</param>
        /// <returns>A writer for the specified stream.</returns>
        public static TiffWriter Create(Stream stream,TiffWriterOptions options) {
            if(stream==null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if(options==null) {
                throw new ArgumentNullException(nameof(options));
            }
            if(!stream.CanWrite||!stream.CanSeek) {
                throw new ArgumentException("The stream must be writable and seekable.",nameof(stream));
            }
            options.Validate();
            if(options.BaseOffset>stream.Length) {
                throw new ArgumentOutOfRangeException(nameof(options.BaseOffset),"The base offset is outside of the stream.");
            }
            return new _TiffWriterCore(stream,options);
        }

        /// <summary>
        /// Flushes buffered data to the underlying stream.
        /// </summary>
        public abstract void Flush();

        /// <summary>
        /// Writes the TIFF file header.
        /// </summary>
        /// <returns>A handle to the first IFD offset field.</returns>
        public abstract TiffHandle WriteHeader();

        /// <summary>
        /// Writes an image file directory (IFD).
        /// </summary>
        /// <param name="owner">The handle that receives the offset of the new IFD.</param>
        /// <param name="tags">The tags of the directory.</param>
        /// <returns>A handle to the next IFD offset field of the new directory.</returns>
        public abstract TiffHandle WriteImageFileDirectory(TiffHandle owner,Collection<ITag> tags);

        /// <summary>
        /// Writes an image file directory (IFD).
        /// </summary>
        /// <param name="owner">The handle that receives the offset of the new IFD.</param>
        /// <param name="tags">The tags of the directory.</param>
        /// <returns>A handle to the next IFD offset field of the new directory.</returns>
        public TiffHandle WriteImageFileDirectory(TiffHandle owner,IEnumerable<ITag> tags) {
            if(tags==null) {
                throw new ArgumentNullException(nameof(tags));
            }
            return this.WriteImageFileDirectory(owner,new Collection<ITag>(new List<ITag>(tags)));
        }

        /// <summary>
        /// Writes arbitrary binary data.
        /// </summary>
        /// <param name="data">The binary data.</param>
        /// <returns>A handle to the written data.</returns>
        public abstract TiffHandle WriteData(byte[] data);

        /// <summary>
        /// Compresses and writes arbitrary binary data.
        /// </summary>
        /// <param name="data">The uncompressed binary data.</param>
        /// <param name="compression">The compression scheme to use.</param>
        /// <returns>A handle to the written data.</returns>
        /// <exception cref="NotSupportedException">No codec is registered for the compression scheme.</exception>
        public TiffHandle WriteData(byte[] data,TiffCompression compression) {
            return this.WriteData(data,compression,new TiffCodecContext(this.ByteOrder));
        }

        /// <summary>
        /// Compresses and writes arbitrary binary data.
        /// </summary>
        /// <param name="data">The uncompressed binary data.</param>
        /// <param name="compression">The compression scheme to use.</param>
        /// <param name="context">The context that describes the data block.</param>
        /// <returns>A handle to the written data.</returns>
        /// <exception cref="NotSupportedException">No codec is registered for the compression scheme.</exception>
        public TiffHandle WriteData(byte[] data,TiffCompression compression,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }
            var compressed=this.Codecs.Get(compression).Compress(data,context);
            if(compressed==null) {
                throw new InvalidOperationException($"The codec for compression '{(ushort)compression}' returned null.");
            }
            return this.WriteData(compressed);
        }

        /// <summary>
        /// Gets the underlying stream.
        /// </summary>
        public Stream BaseStream { get; }

        /// <summary>
        /// Gets the registry of compression codecs used to encode data blocks.
        /// </summary>
        public TiffCodecRegistry Codecs { get; }

        /// <summary>
        /// Gets the registry of value codecs used to write custom TIFF data types.
        /// </summary>
        public TiffValueCodecRegistry ValueCodecs { get; }

        /// <summary>
        /// Gets the byte order used for the written file.
        /// </summary>
        public TiffByteOrder ByteOrder {
            get;
            internal set;
        } = TiffByteOrder.LittleEndian;

        /// <summary>
        /// Gets a value indicating whether the underlying stream is left open when the writer is disposed.
        /// </summary>
        public bool LeaveOpen { get; }

        /// <summary>
        /// Throws an exception when the writer has already been disposed.
        /// </summary>
        protected void ThrowIfDisposed() {
            if(this._disposed) {
                throw new ObjectDisposedException(this.GetType().Name);
            }
        }

        /// <summary>
        /// Releases resources used by the writer.
        /// </summary>
        public void Dispose() {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases resources used by the writer.
        /// </summary>
        /// <param name="disposing">A value indicating whether managed resources should be disposed.</param>
        protected virtual void Dispose(bool disposing) {
            if(this._disposed) {
                return;
            }
            this._disposed=true;
            if(!disposing) {
                return;
            }
            try {
                this.Flush();
            } finally {
                if(!this.LeaveOpen) {
                    this.BaseStream.Dispose();
                }
            }
        }
    }
}
