using System;

namespace Saraff.Tiff.Automaton.Reader {

    internal abstract class ReaderStateBase:StateBase<IReaderAutomaton>,IReaderAutomaton {

        #region IReaderAutomaton

        public virtual void ReadHeader() {
            throw new InvalidOperationException("The reader is not positioned at the TIFF header.");
        }

        public virtual int ReadImageFileDirectory() {
            throw new InvalidOperationException("ReadImageFileDirectory cannot be called in the current reader state.");
        }

        public virtual ITag? ReadTag() {
            throw new InvalidOperationException("ReadTag cannot be called in the current reader state.");
        }

        public virtual object? ReadValue() {
            throw new InvalidOperationException("ReadValue cannot be called in the current reader state.");
        }

        public byte[] ReadData(TiffHandle handle,long count) {
            if(handle==null) {
                throw new ArgumentNullException(nameof(handle));
            }
            if(!handle.IsOpen) {
                throw new ArgumentException("The TIFF handle is closed.",nameof(handle));
            }
            if(count<0) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            if(count>int.MaxValue) {
                throw new ArgumentOutOfRangeException(nameof(count),"The requested block is too large.");
            }
            var reader=this.Context.BinaryReader;
            if(handle.Offset>reader.Length||count>reader.Length-handle.Offset) {
                throw new TiffFormatException("The TIFF handle points outside of the stream.");
            }
            return reader.ReadBytesAt(handle.Offset,(int)count);
        }

        #endregion

        protected ReaderAutomatonContext Context => (ReaderAutomatonContext)this.Automaton;
    }
}
