using System;
using System.IO;
using Saraff.Tiff.Core;

namespace Saraff.Tiff {

    /// <summary>
    /// Provides a reader that gives fast, non-cached, forward-only access to TIFF data.
    /// </summary>
    public abstract class TiffReader:IDisposable {

        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffReader"/> class.
        /// </summary>
        /// <param name="stream">The stream containing TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the reader is disposed.</param>
        protected TiffReader(Stream stream,bool leaveOpen):this(stream,leaveOpen,TiffCodecRegistry.Default,TiffValueCodecRegistry.Default) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffReader"/> class.
        /// </summary>
        /// <param name="stream">The stream containing TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the reader is disposed.</param>
        /// <param name="codecs">The registry of compression codecs used to decode data blocks.</param>
        protected TiffReader(Stream stream,bool leaveOpen,TiffCodecRegistry codecs):this(stream,leaveOpen,codecs,TiffValueCodecRegistry.Default) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffReader"/> class.
        /// </summary>
        /// <param name="stream">The stream containing TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the reader is disposed.</param>
        /// <param name="codecs">The registry of compression codecs used to decode data blocks.</param>
        /// <param name="valueCodecs">The registry of value codecs used to read custom TIFF data types.</param>
        protected TiffReader(Stream stream,bool leaveOpen,TiffCodecRegistry codecs,TiffValueCodecRegistry valueCodecs):this(stream,leaveOpen,codecs,valueCodecs,0) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffReader"/> class.
        /// </summary>
        /// <param name="stream">The stream containing TIFF data.</param>
        /// <param name="leaveOpen">A value indicating whether the stream is left open when the reader is disposed.</param>
        /// <param name="codecs">The registry of compression codecs used to decode data blocks.</param>
        /// <param name="valueCodecs">The registry of value codecs used to read custom TIFF data types.</param>
        /// <param name="maxDecodedBytes">The maximum number of bytes a codec may produce, or 0 for no limit.</param>
        protected TiffReader(Stream stream,bool leaveOpen,TiffCodecRegistry codecs,TiffValueCodecRegistry valueCodecs,int maxDecodedBytes) {
            if(maxDecodedBytes<0) {
                throw new ArgumentOutOfRangeException(nameof(maxDecodedBytes));
            }
            this.BaseStream=stream??throw new ArgumentNullException(nameof(stream));
            this.LeaveOpen=leaveOpen;
            this.Codecs=codecs??throw new ArgumentNullException(nameof(codecs));
            this.ValueCodecs=valueCodecs??throw new ArgumentNullException(nameof(valueCodecs));
            this.MaxDecodedBytes=maxDecodedBytes;
        }

        /// <summary>
        /// Creates a new <see cref="TiffReader"/> instance using the specified stream.
        /// </summary>
        /// <param name="stream">The stream containing TIFF data.</param>
        /// <returns>A reader for the specified stream.</returns>
        public static TiffReader Create(Stream stream) {
            return TiffReader.Create(stream,new TiffReaderOptions());
        }

        /// <summary>
        /// Creates a new <see cref="TiffReader"/> instance using the specified stream and options.
        /// </summary>
        /// <param name="stream">The stream containing TIFF data.</param>
        /// <param name="options">The reader options.</param>
        /// <returns>A reader for the specified stream.</returns>
        public static TiffReader Create(Stream stream,TiffReaderOptions options) {
            if(stream==null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if(options==null) {
                throw new ArgumentNullException(nameof(options));
            }
            if(!stream.CanRead||!stream.CanSeek) {
                throw new ArgumentException("The stream must be readable and seekable.",nameof(stream));
            }
            options.Validate();
            if(options.BaseOffset>stream.Length) {
                throw new ArgumentOutOfRangeException(nameof(options.BaseOffset),"The base offset is outside of the stream.");
            }
            return new _TiffReaderCore(stream,options);
        }

        /// <summary>
        /// Reads the TIFF file header.
        /// </summary>
        public abstract void ReadHeader();

        /// <summary>
        /// Reads the next image file directory (IFD).
        /// </summary>
        /// <returns>The number of tags in the directory, or 0 if there are no more directories.</returns>
        public abstract int ReadImageFileDirectory();

        /// <summary>
        /// Reads the image file directory (IFD) at the specified offset.
        /// </summary>
        /// <param name="offset">The offset of the IFD relative to the TIFF header.</param>
        /// <returns>The number of tags in the directory.</returns>
        /// <remarks>
        /// Use this method to read a directory that is not part of the sequential IFD chain,
        /// such as a directory referenced by the SubIFD or EXIF tags. The call starts a new
        /// directory chain at <paramref name="offset"/>; any tags and values that have not
        /// been read from the previous directory are abandoned.
        /// </remarks>
        /// <exception cref="NotSupportedException">The reader does not support reading a directory by offset.</exception>
        public virtual int ReadImageFileDirectoryAt(long offset) {
            throw new NotSupportedException("The reader does not support reading an image file directory by offset.");
        }

        /// <summary>
        /// Reads the next tag in the current directory.
        /// </summary>
        /// <returns>The tag, or <c>null</c> if all tags have been read.</returns>
        public abstract ITag? ReadTag();

        /// <summary>
        /// Reads the next tag value.
        /// ASCII tags return a <see cref="string"/>; RATIONAL and SRATIONAL tags return a <see cref="TiffRational"/>.
        /// </summary>
        /// <returns>The value, or <c>null</c> if all values of the current tag have been read.</returns>
        public abstract object? ReadValue();

        /// <summary>
        /// Reads the next tag value as a TIFF offset handle.
        /// </summary>
        /// <returns>The handle, or <c>null</c> if all values of the current tag have been read.</returns>
        public abstract TiffHandle? ReadHandle();

        /// <summary>
        /// Reads the specified number of bytes starting at the location referenced by the handle.
        /// </summary>
        /// <param name="handle">The TIFF handle.</param>
        /// <param name="count">The number of bytes to read.</param>
        /// <returns>The binary data.</returns>
        public abstract byte[] ReadData(TiffHandle handle,long count);

        /// <summary>
        /// Reads and decompresses the specified number of bytes starting at the location referenced by the handle.
        /// </summary>
        /// <param name="handle">The TIFF handle.</param>
        /// <param name="count">The number of compressed bytes to read.</param>
        /// <param name="compression">The compression scheme of the data.</param>
        /// <returns>The decompressed binary data.</returns>
        /// <exception cref="NotSupportedException">No codec is registered for the compression scheme.</exception>
        public byte[] ReadData(TiffHandle handle,long count,TiffCompression compression) {
            return this.ReadData(handle,count,compression,new TiffCodecContext(this.ByteOrder,null,this.MaxDecodedBytes));
        }

        /// <summary>
        /// Reads and decompresses the specified number of bytes starting at the location referenced by the handle.
        /// </summary>
        /// <param name="handle">The TIFF handle.</param>
        /// <param name="count">The number of compressed bytes to read.</param>
        /// <param name="compression">The compression scheme of the data.</param>
        /// <param name="context">The context that describes the data block.</param>
        /// <returns>The decompressed binary data.</returns>
        /// <exception cref="NotSupportedException">No codec is registered for the compression scheme.</exception>
        public byte[] ReadData(TiffHandle handle,long count,TiffCompression compression,TiffCodecContext context) {
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }
            var data=this.ReadData(handle,count);
            var limit=this.MaxDecodedBytes;
            if(context.MaxDecodedBytes>0&&(limit==0||context.MaxDecodedBytes<limit)) {
                limit=context.MaxDecodedBytes;
            }
            var codecContext=limit==context.MaxDecodedBytes
                ?context
                :new TiffCodecContext(context.ByteOrder,context.Tags,limit,context.BlockInfo);
            var result=this.Codecs.Get(compression).Decompress(data,codecContext);
            if(result==null) {
                throw new InvalidOperationException($"The codec for compression '{(ushort)compression}' returned null.");
            }
            if(this.MaxDecodedBytes>0&&result.Length>this.MaxDecodedBytes) {
                throw new TiffFormatException("The decompressed data exceeds the configured maximum size.");
            }
            return result;
        }

        /// <summary>
        /// Gets the underlying stream.
        /// </summary>
        public Stream BaseStream { get; }

        /// <summary>
        /// Gets the registry of compression codecs used to decode data blocks.
        /// </summary>
        public TiffCodecRegistry Codecs { get; }

        /// <summary>
        /// Gets the registry of value codecs used to read custom TIFF data types.
        /// </summary>
        public TiffValueCodecRegistry ValueCodecs { get; }

        /// <summary>
        /// Gets the maximum number of bytes a codec may produce, or 0 for no limit.
        /// </summary>
        public int MaxDecodedBytes { get; }

        /// <summary>
        /// Gets the byte order read from the TIFF header.
        /// </summary>
        public TiffByteOrder ByteOrder {
            get;
            internal set;
        } = TiffByteOrder.LittleEndian;

        /// <summary>
        /// Gets a value indicating whether the underlying stream is left open when the reader is disposed.
        /// </summary>
        public bool LeaveOpen { get; }

        /// <summary>
        /// Gets the TIFF version from the file header.
        /// </summary>
        public ushort TiffVersion {
            get;
            internal set;
        }

        /// <summary>
        /// Releases resources used by the reader.
        /// </summary>
        public void Dispose() {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases resources used by the reader.
        /// </summary>
        /// <param name="disposing">A value indicating whether managed resources should be disposed.</param>
        protected virtual void Dispose(bool disposing) {
            if(this._disposed) {
                return;
            }
            this._disposed=true;
            if(disposing&&!this.LeaveOpen) {
                this.BaseStream.Dispose();
            }
        }

        /// <summary>
        /// Throws an exception when the reader has already been disposed.
        /// </summary>
        protected void ThrowIfDisposed() {
            if(this._disposed) {
                throw new ObjectDisposedException(this.GetType().Name);
            }
        }
    }
}
