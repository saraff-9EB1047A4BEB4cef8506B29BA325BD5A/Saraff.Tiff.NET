using System;
using System.Collections.Generic;
using Saraff.Tiff.Core;

namespace Saraff.Tiff {

    /// <summary>
    /// Represents a tag of a TIFF file.
    /// </summary>
    public interface ITag {

        /// <summary>
        /// Gets the tag identifier.
        /// </summary>
        TiffTags TagId { get; }
    }

    /// <summary>
    /// Exposes the structure of a TIFF tag.
    /// </summary>
    public interface ITagInfo:ITag {

        /// <summary>
        /// Gets the TIFF data type of the tag value.
        /// </summary>
        TiffDataType DataType { get; }

        /// <summary>
        /// Gets the CLR type of a single tag value.
        /// </summary>
        Type ItemType { get; }

        /// <summary>
        /// Gets the number of values stored by the tag as defined by the TIFF entry.
        /// For ASCII tags this is the number of bytes including string terminators.
        /// </summary>
        int Count { get; }
    }

    /// <summary>
    /// Represents a TIFF tag that can provide its values for writing.
    /// </summary>
    public interface ITagValues:ITagInfo {

        /// <summary>
        /// Gets the value at the specified index.
        /// </summary>
        /// <param name="index">The zero-based index of the value.</param>
        /// <returns>The value.</returns>
        object GetValue(int index);

        /// <summary>
        /// Enumerates the CLR values of the tag.
        /// </summary>
        /// <returns>The tag values.</returns>
        IEnumerable<object> GetValues();
    }
}
