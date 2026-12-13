using System;
using System.Globalization;
using System.IO;
using Saraff.Tiff.Automaton.Reader;

namespace Saraff.Tiff.Core {

    internal sealed class _TiffReaderCore:TiffReader {

        private readonly ReaderAutomatonContext _context;

        internal _TiffReaderCore(Stream stream,TiffReaderOptions options):base(stream,options.LeaveOpen,options.Codecs,options.ValueCodecs,options.MaxDecodedBytes) {
            var binaryReader=new TiffBinaryReader(stream,TiffByteOrder.LittleEndian,options.BaseOffset);
            this._context=new ReaderAutomatonContext(this,binaryReader,options);
        }

        public override void ReadHeader() {
            this.ThrowIfDisposed();
            this._context.ReadHeader();
        }

        public override int ReadImageFileDirectory() {
            this.ThrowIfDisposed();
            return this._context.ReadImageFileDirectory();
        }

        public override int ReadImageFileDirectoryAt(long offset) {
            this.ThrowIfDisposed();
            return this._context.ReadImageFileDirectoryAt(offset);
        }

        public override ITag? ReadTag() {
            this.ThrowIfDisposed();
            return this._context.ReadTag();
        }

        public override object? ReadValue() {
            this.ThrowIfDisposed();
            return this._context.ReadValue();
        }

        public override TiffHandle? ReadHandle() {
            this.ThrowIfDisposed();
            var value=this._context.ReadValue();
            if(value==null) {
                return null;
            }

            long offset;
            try {
                offset=Convert.ToInt64(value,CultureInfo.InvariantCulture);
            } catch(InvalidCastException exception) {
                throw new TiffFormatException("The current tag value is not a TIFF offset.",exception);
            } catch(FormatException exception) {
                throw new TiffFormatException("The current tag value is not a TIFF offset.",exception);
            } catch(OverflowException exception) {
                throw new TiffFormatException("The current tag value is not a valid TIFF offset.",exception);
            }

            if(offset<0||offset>uint.MaxValue) {
                throw new TiffFormatException("The current tag value is not a valid TIFF offset.");
            }
            return TiffHandle.Create(offset);
        }

        public override byte[] ReadData(TiffHandle handle,long count) {
            this.ThrowIfDisposed();
            return this._context.ReadData(handle,count);
        }
    }
}
