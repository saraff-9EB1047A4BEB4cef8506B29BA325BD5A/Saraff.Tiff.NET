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
        protected TiffWriter(Stream stream,bool leaveOpen) {
            this.BaseStream=stream??throw new ArgumentNullException(nameof(stream));
            this.LeaveOpen=leaveOpen;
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
        /// Gets the underlying stream.
        /// </summary>
        public Stream BaseStream { get; }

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
