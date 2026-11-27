using System;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Describes a tag parsed from a TIFF directory entry.
    /// </summary>
    internal sealed class ReadOnlyTag:ITagInfo {

        internal ReadOnlyTag(TiffTags tagId,TiffDataType dataType,Type itemType,int count) {
            this.TagId=tagId;
            this.DataType=dataType;
            this.ItemType=itemType;
            this.Count=count;
        }

        public TiffTags TagId { get; }

        public TiffDataType DataType { get; }

        public Type ItemType { get; }

        public int Count { get; }
    }
}
