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
        protected TiffReader(Stream stream,bool leaveOpen) {
            this.BaseStream=stream??throw new ArgumentNullException(nameof(stream));
            this.LeaveOpen=leaveOpen;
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
        /// Gets the underlying stream.
        /// </summary>
        public Stream BaseStream { get; }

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
