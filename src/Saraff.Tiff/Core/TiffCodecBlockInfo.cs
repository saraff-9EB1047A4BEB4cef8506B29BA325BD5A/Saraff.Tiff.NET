using System;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Describes the TIFF data block that a codec is processing.
    /// </summary>
    /// <remarks>
    /// Strip-oriented compression schemes, such as CCITT Group 3 and Group 4, need to
    /// know how many rows the current strip contains and which strip is being processed.
    /// Codecs that do not depend on this information can ignore the value.
    /// </remarks>
    public readonly struct TiffCodecBlockInfo {

        /// <summary>
        /// Gets a block info value that does not describe a specific block.
        /// </summary>
        /// <remarks>
        /// <see cref="RowsInStrip"/> and <see cref="StripIndex"/> are both zero.
        /// </remarks>
        public static TiffCodecBlockInfo Empty => default;

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffCodecBlockInfo"/> structure.
        /// </summary>
        /// <param name="rowsInStrip">The number of rows in the current strip, or 0 when unknown.</param>
        /// <param name="stripIndex">The zero-based index of the current strip.</param>
        public TiffCodecBlockInfo(int rowsInStrip,int stripIndex) {
            if(rowsInStrip<0) {
                throw new ArgumentOutOfRangeException(nameof(rowsInStrip));
            }
            if(stripIndex<0) {
                throw new ArgumentOutOfRangeException(nameof(stripIndex));
            }
            this.RowsInStrip=rowsInStrip;
            this.StripIndex=stripIndex;
        }

        /// <summary>
        /// Gets the number of rows in the current strip, or 0 when unknown.
        /// </summary>
        public int RowsInStrip { get; }

        /// <summary>
        /// Gets the zero-based index of the current strip.
        /// </summary>
        public int StripIndex { get; }
    }
}
