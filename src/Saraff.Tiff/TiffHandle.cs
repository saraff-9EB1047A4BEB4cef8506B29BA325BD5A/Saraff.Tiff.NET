using System;
using System.Diagnostics;
using Saraff.Tiff.Core;

namespace Saraff.Tiff {

    /// <summary>
    /// Represents a handle to a location inside a TIFF file.
    /// </summary>
    [DebuggerDisplay("{Offset}; IsOpen = {IsOpen};")]
    public sealed class TiffHandle:IDisposable {

        private TiffHandle() {
        }

        internal static TiffHandle Create(long offset) {
            if(offset<0) {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }
            return new TiffHandle {
                Offset=offset,
                IsOpen=true
            };
        }

        /// <summary>
        /// Gets the absolute byte offset referenced by this handle.
        /// </summary>
        internal long Offset {
            get;
            private set;
        }

        /// <summary>
        /// Gets a value indicating whether the handle is open.
        /// </summary>
        internal bool IsOpen {
            get;
            private set;
        }

        /// <summary>
        /// Writes a 32-bit offset at the location referenced by this handle without closing the handle.
        /// </summary>
        /// <param name="writer">The writer used to patch the file.</param>
        /// <param name="value">The offset value to write.</param>
        internal void WriteOffset(TiffBinaryWriter writer,uint value) {
            if(writer==null) {
                throw new ArgumentNullException(nameof(writer));
            }
            if(this.Offset>writer.Length-4) {
                throw new TiffFormatException("The TIFF handle points outside of the target stream.");
            }
            var position=writer.Position;
            try {
                writer.Seek(this.Offset);
                writer.WriteUInt32(value);
            } finally {
                writer.Seek(position);
            }
        }

        /// <summary>
        /// Closes the handle. The handle remains usable as a reference to its offset,
        /// but it can no longer be passed to <see cref="TiffReader.ReadData(TiffHandle,long)"/>.
        /// </summary>
        public void Dispose() {
            this.IsOpen=false;
        }

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>The hexadecimal offset of the handle.</returns>
        public override string ToString() {
            return string.Format("{0:X8}",this.Offset);
        }
    }
}
