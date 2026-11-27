using Saraff.Tiff.Core;

namespace Saraff.Tiff.Automaton.Reader {

    internal sealed class ImageFileDirectoryState:ReaderStateBase {
        internal const string ToEnd="To_End";
        internal const string ToFirstTag="To_First_Tag";

        public override int ReadImageFileDirectory() {
            var next=this.Context.NextImageFileDirectory;
            if(next==0) {
                this.FireEvent(ImageFileDirectoryState.ToEnd);
                return 0;
            }

            var reader=this.Context.BinaryReader;
            if(next<8||next>reader.Length-2) {
                throw new TiffFormatException($"The IFD offset {next} is outside of the stream.");
            }
            if(!this.Context.VisitedIfdOffsets.Add(next)) {
                throw new TiffFormatException($"Cyclic IFD chain detected at offset {next}.");
            }
            if(this.Context.VisitedIfdOffsets.Count>this.Context.Options.MaxPages) {
                throw new TiffFormatException("The maximum number of IFDs has been exceeded.");
            }

            reader.Seek(next);
            var tagCount=reader.ReadUInt16();
            var entriesEnd=next+2+(long)tagCount*12;
            if(entriesEnd+4>reader.Length) {
                throw new TiffFormatException("The IFD does not fit into the stream.");
            }

            this.Context.TagCountLeft=tagCount;
            this.Context.TagPosition=-1;
            this.FireEvent(ImageFileDirectoryState.ToFirstTag);
            return tagCount;
        }
    }
}
