using Saraff.Tiff.Core;

namespace Saraff.Tiff.Automaton.Reader {

    internal sealed class ValueState:ReaderStateBase {
        internal const string ToNextTag="To_Next_Tag";

        public override object? ReadValue() {
            var context=this.Context;
            if(context.ValueCountLeft==0) {
                this.FireEvent(ValueState.ToNextTag);
                return null;
            }

            var reader=context.ValueReader??throw new TiffFormatException("No tag value buffer is available.");
            var tag=context.CurrentTag;
            if(tag.DataType==TiffDataType.TIFF_ASCII) {
                var text=reader.ReadAscii(context.ValueCountLeft);
                context.ValueCountLeft=0;
                return text;
            }

            var value=TiffValueCodec.ReadOne(reader,tag.DataType,context.Reader.ValueCodecs);
            context.ValueCountLeft--;
            return TiffTagRegistry.ToClrType(tag.Tag,value);
        }
    }
}
