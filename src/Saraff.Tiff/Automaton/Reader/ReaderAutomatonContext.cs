using System;
using System.Collections.Generic;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Automaton.Reader {

    internal sealed class ReaderAutomatonContext:AutomatonBase<IReaderAutomaton>,IReaderAutomaton {

        internal ReaderAutomatonContext(TiffReader reader,TiffBinaryReader binaryReader,TiffReaderOptions options) {
            this.Reader=reader??throw new ArgumentNullException(nameof(reader));
            this.BinaryReader=binaryReader??throw new ArgumentNullException(nameof(binaryReader));
            this.Options=options??throw new ArgumentNullException(nameof(options));

            this.HeaderState.AddEdge(HeaderState.ToIfd,this.ImageFileDirectoryState);

            this.ImageFileDirectoryState.AddEdge(ImageFileDirectoryState.ToFirstTag,this.TagState);
            this.ImageFileDirectoryState.AddEdge(ImageFileDirectoryState.ToEnd,this.HeaderState);

            this.TagState.AddEdge(TagState.ToValue,this.ValueState);
            this.TagState.AddEdge(TagState.ToNextIfd,this.ImageFileDirectoryState);

            this.ValueState.AddEdge(ValueState.ToNextTag,this.TagState);

            this.Current=this.HeaderState;
        }

        #region IReaderAutomaton

        public void ReadHeader() {
            this.Current.ReadHeader();
        }

        public int ReadImageFileDirectory() {
            return this.Current.ReadImageFileDirectory();
        }

        public int ReadImageFileDirectoryAt(long offset) {
            if(!this.HeaderRead) {
                throw new InvalidOperationException("The TIFF header must be read before an image file directory can be read.");
            }
            if(offset<0) {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }
            if(offset<8) {
                throw new TiffFormatException($"The IFD offset {offset} is outside of the stream.");
            }

            this.VisitedIfdOffsets.Clear();
            this.NextImageFileDirectory=offset;
            this.Current=this.ImageFileDirectoryState;
            return this.Current.ReadImageFileDirectory();
        }

        public ITag? ReadTag() {
            return this.Current.ReadTag();
        }

        public object? ReadValue() {
            return this.Current.ReadValue();
        }

        public byte[] ReadData(TiffHandle handle,long count) {
            return this.Current.ReadData(handle,count);
        }

        #endregion

        #region States

        private HeaderState HeaderState => this.GetState<HeaderState>();

        private ImageFileDirectoryState ImageFileDirectoryState => this.GetState<ImageFileDirectoryState>();

        private TagState TagState => this.GetState<TagState>();

        private ValueState ValueState => this.GetState<ValueState>();

        #endregion

        internal TiffReader Reader { get; }

        internal TiffBinaryReader BinaryReader { get; }

        internal TiffReaderOptions Options { get; }

        internal bool HeaderRead { get; set; }

        internal HashSet<long> VisitedIfdOffsets { get; }=new HashSet<long>();

        internal long NextImageFileDirectory { get; set; }

        internal int TagCountLeft { get; set; }

        internal long TagPosition { get; set; }=-1;

        internal TiffDirEntry CurrentTag { get; set; }

        internal TiffBinaryReader? ValueReader { get; set; }

        internal int ValueCountLeft { get; set; }
    }
}
