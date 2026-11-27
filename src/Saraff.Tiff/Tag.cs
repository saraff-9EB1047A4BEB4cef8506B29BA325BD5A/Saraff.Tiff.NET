using System;
using System.Collections.Generic;
using System.Diagnostics;
using Saraff.Tiff.Core;

namespace Saraff.Tiff {

    /// <summary>
    /// Represents a typed TIFF tag used when writing a file.
    /// </summary>
    /// <typeparam name="T">The type of a single tag value.</typeparam>
    [DebuggerDisplay("{TagId}; TiffDataType = {DataType}; Count = {Count};")]
    public sealed class Tag<T>:ITagValues {

        private Tag() {
            this.TagId=default;
            this.Values=Array.Empty<T>();
        }

        /// <summary>
        /// Creates a new tag with the specified identifier and values.
        /// </summary>
        /// <param name="tagId">The tag identifier.</param>
        /// <param name="values">The values of the tag.</param>
        /// <returns>A new <see cref="Tag{T}"/> instance.</returns>
        public static Tag<T> Create(TiffTags tagId,params T[] values) {
            if(values==null) {
                throw new ArgumentNullException(nameof(values));
            }
            if(values.Length==0) {
                throw new ArgumentException("A tag must contain at least one value.",nameof(values));
            }
            TiffTypeTable.TiffDataTypeof(typeof(T));
            if(typeof(T)==typeof(string)) {
                foreach(var value in (string[])(object)values) {
                    if(value==null) {
                        throw new ArgumentException("Tag values cannot contain null strings.",nameof(values));
                    }
                }
            }
            return new Tag<T> {
                TagId=tagId,
                Values=(T[])values.Clone()
            };
        }

        /// <inheritdoc/>
        public TiffTags TagId { get; private set; }

        /// <summary>
        /// Gets the values of the tag.
        /// </summary>
        public T[] Values { get; private set; }

        /// <inheritdoc/>
        public TiffDataType DataType => TiffTypeTable.TiffDataTypeof(typeof(T));

        /// <inheritdoc/>
        public Type ItemType => typeof(T);

        /// <inheritdoc/>
        public int Count {
            get {
                if(typeof(T)!=typeof(string)) {
                    return this.Values.Length;
                }
                var count=0;
                foreach(var value in (string[])(object)this.Values) {
                    count=checked(count+value.Length+1);
                }
                return count;
            }
        }

        /// <inheritdoc/>
        public object GetValue(int index) {
            return this.Values[index]!;
        }

        /// <inheritdoc/>
        public IEnumerable<object> GetValues() {
            foreach(var value in this.Values) {
                yield return value!;
            }
        }
    }
}
