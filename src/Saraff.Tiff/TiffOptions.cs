using System;
using Saraff.Tiff.Core;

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

        /// <summary>
        /// Gets or sets the maximum size, in bytes, of a decompressed data block.
        /// The default is 256 MiB. A value of 0 disables the limit.
        /// </summary>
        public int MaxDecodedBytes { get; set; } = 256 * 1024 * 1024;

        /// <summary>
        /// Gets or sets the registry of compression codecs used by <see cref="TiffReader.ReadData(TiffHandle,long,TiffCompression)"/>.
        /// The default is <see cref="TiffCodecRegistry.Default"/>.
        /// </summary>
        public TiffCodecRegistry Codecs { get; set; } = TiffCodecRegistry.Default;

        /// <summary>
        /// Gets or sets the registry of value codecs used to read custom TIFF data types.
        /// The default is <see cref="TiffValueCodecRegistry.Default"/>.
        /// </summary>
        public TiffValueCodecRegistry ValueCodecs { get; set; } = TiffValueCodecRegistry.Default;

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
            if(this.MaxDecodedBytes<0) {
                throw new ArgumentOutOfRangeException(nameof(this.MaxDecodedBytes));
            }
            if(this.Codecs==null) {
                throw new ArgumentNullException(nameof(this.Codecs));
            }
            if(this.ValueCodecs==null) {
                throw new ArgumentNullException(nameof(this.ValueCodecs));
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

        /// <summary>
        /// Gets or sets the registry of compression codecs used by <see cref="TiffWriter.WriteData(byte[],TiffCompression)"/>.
        /// The default is <see cref="TiffCodecRegistry.Default"/>.
        /// </summary>
        public TiffCodecRegistry Codecs { get; set; } = TiffCodecRegistry.Default;

        /// <summary>
        /// Gets or sets the registry of value codecs used to write custom TIFF data types.
        /// The default is <see cref="TiffValueCodecRegistry.Default"/>.
        /// </summary>
        public TiffValueCodecRegistry ValueCodecs { get; set; } = TiffValueCodecRegistry.Default;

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
            if(this.Codecs==null) {
                throw new ArgumentNullException(nameof(this.Codecs));
            }
            if(this.ValueCodecs==null) {
                throw new ArgumentNullException(nameof(this.ValueCodecs));
            }
        }
    }
}
