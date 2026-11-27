using Saraff.Tiff.Core;

namespace Saraff.Tiff.Automaton.Reader {

    internal sealed class TagState:ReaderStateBase {
        internal const string ToValue="To_Value";
        internal const string ToNextIfd="To_Next_IFD";

        public override ITag? ReadTag() {
            var context=this.Context;
            var reader=context.BinaryReader;

            if(context.TagPosition!=-1) {
                reader.Seek(context.TagPosition);
            }

            if(context.TagCountLeft==0) {
                context.TagPosition=-1;
                context.NextImageFileDirectory=reader.ReadUInt32();
                this.FireEvent(TagState.ToNextIfd);
                return null;
            }

            var entryStart=reader.Position;
            var tag=(TiffTags)reader.ReadUInt16();
            var dataType=(TiffDataType)reader.ReadUInt16();
            var count=reader.ReadUInt32();
            var valueOffset=reader.ReadUInt32();

            var itemSize=TiffTypeTable.Sizeof(dataType,context.Reader.ValueCodecs);
            if(itemSize<=0) {
                throw new TiffFormatException($"Unsupported TIFF data type {(ushort)dataType} for tag {(ushort)tag}.");
            }
            if(count==0) {
                throw new TiffFormatException($"Tag {(ushort)tag} has no values.");
            }

            var total=(long)itemSize*count;
            if(total>int.MaxValue) {
                throw new TiffFormatException($"Tag {(ushort)tag} is too large.");
            }
            if(total>context.Options.MaxValueBytes) {
                throw new TiffFormatException($"Tag {(ushort)tag} exceeds the configured maximum tag value size.");
            }

            context.CurrentTag=new TiffDirEntry(tag,dataType,count,valueOffset);
            context.ValueCountLeft=(int)count;
            context.TagCountLeft--;
            context.TagPosition=entryStart+12;

            byte[] valueData;
            if(total>4) {
                if(valueOffset<8||valueOffset>reader.Length||total>reader.Length-valueOffset) {
                    throw new TiffFormatException($"The value of tag {(ushort)tag} points outside of the stream.");
                }
                valueData=reader.ReadBytesAt(valueOffset,(int)total);
            } else {
                reader.Seek(entryStart+8);
                valueData=reader.ReadBytes((int)total);
                reader.Seek(entryStart+12);
            }

            context.ValueReader=new TiffBinaryReader(valueData,reader.ByteOrder);

            this.FireEvent(TagState.ToValue);
            return new ReadOnlyTag(tag,dataType,TiffTypeTable.Typeof(dataType,context.Reader.ValueCodecs),(int)count);
        }
    }
}
