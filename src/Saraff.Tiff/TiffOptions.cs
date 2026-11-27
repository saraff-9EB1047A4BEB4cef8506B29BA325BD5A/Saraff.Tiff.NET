using System;

namespace Saraff.Tiff {

    /// <summary>
    /// Options controlling how a <see cref="TiffReader"/> reads TIFF data.
    /// </summary>
    public sealed class TiffReaderOptions {

        /// <summary>
        /// Gets or sets a value indicating whether the source stream is left open when the reader is disposed.
        /// The default is <c>true</c>.
        /// </summary>
        public bool LeaveOpen { get; set; } = true;

        /// <summary>
        /// Gets or sets the maximum size, in bytes, of a single tag value that may be read into memory.
        /// The default is 64 MiB.
        /// </summary>
        public int MaxValueBytes { get; set; } = 64 * 1024 * 1024;

        /// <summary>
        /// Gets or sets the maximum number of image file directories (pages) that may be read.
        /// The default is 1,000,000.
        /// </summary>
        public int MaxPages { get; set; } = 1_000_000;

        /// <summary>
        /// Gets or sets the absolute stream position at which the TIFF header starts.
        /// The default is 0. This allows TIFF data to be embedded into a larger container.
        /// </summary>
        public long BaseOffset { get; set; }

        internal void Validate() {
            if(this.MaxValueBytes<=0) {
                throw new ArgumentOutOfRangeException(nameof(this.MaxValueBytes));
            }
            if(this.MaxPages<=0) {
                throw new ArgumentOutOfRangeException(nameof(this.MaxPages));
            }
            if(this.BaseOffset<0) {
                throw new ArgumentOutOfRangeException(nameof(this.BaseOffset));
            }
        }
    }

    /// <summary>
    /// Options controlling how a <see cref="TiffWriter"/> writes TIFF data.
    /// </summary>
    public sealed class TiffWriterOptions {

        /// <summary>
        /// Gets or sets a value indicating whether the target stream is left open when the writer is disposed.
        /// The default is <c>true</c>.
        /// </summary>
        public bool LeaveOpen { get; set; } = true;

        /// <summary>
        /// Gets or sets the byte order used for the written file.
        /// The default is <see cref="TiffByteOrder.LittleEndian"/>.
        /// </summary>
        public TiffByteOrder ByteOrder { get; set; } = TiffByteOrder.LittleEndian;

        /// <summary>
        /// Gets or sets the maximum size, in bytes, of a single tag value that may be buffered in memory.
        /// The default is 64 MiB.
        /// </summary>
        public int MaxValueBytes { get; set; } = 64 * 1024 * 1024;

        /// <summary>
        /// Gets or sets the absolute stream position at which the TIFF header starts.
        /// The default is 0. This allows TIFF data to be embedded into a larger container.
        /// </summary>
        public long BaseOffset { get; set; }

        internal void Validate() {
            if(this.MaxValueBytes<=0) {
                throw new ArgumentOutOfRangeException(nameof(this.MaxValueBytes));
            }
            if(this.ByteOrder!=TiffByteOrder.LittleEndian&&this.ByteOrder!=TiffByteOrder.BigEndian) {
                throw new ArgumentOutOfRangeException(nameof(this.ByteOrder));
            }
            if(this.BaseOffset<0) {
                throw new ArgumentOutOfRangeException(nameof(this.BaseOffset));
            }
        }
    }
}
