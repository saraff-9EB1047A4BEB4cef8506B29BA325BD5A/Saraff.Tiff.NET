using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Automaton.Reader {

    internal sealed class HeaderState:ReaderStateBase {
        internal const string ToIfd="To_First_IFD";

        #region IReaderAutomaton

        public override void ReadHeader() {
            var reader=this.Context.BinaryReader;
            if(reader.Position!=0) {
                throw new InvalidOperationException("The TIFF header must be read from position 0.");
            }
            var magic=reader.ReadUInt16();
            if(magic==0x4949) {
                reader.ByteOrder=TiffByteOrder.LittleEndian;
            } else if(magic==0x4d4d) {
                reader.ByteOrder=TiffByteOrder.BigEndian;
            } else {
                throw new TiffFormatException($"Invalid TIFF byte-order marker 0x{magic:X4}.");
            }

            var version=reader.ReadUInt16();
            if(version==43) {
                throw new NotSupportedException("BigTIFF is not supported.");
            }
            if(version!=42) {
                throw new TiffFormatException($"Unsupported TIFF version {version}.");
            }

            var dirOffset=reader.ReadUInt32();
            this.Context.Reader.ByteOrder=reader.ByteOrder;
            this.Context.Reader.TiffVersion=version;
            this.Context.NextImageFileDirectory=dirOffset;
            this.Context.VisitedIfdOffsets.Clear();
            this.Context.HeaderRead=true;

            this.FireEvent(HeaderState.ToIfd);
        }

        #endregion
    }
}
