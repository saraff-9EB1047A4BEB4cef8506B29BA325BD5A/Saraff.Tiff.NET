using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Provides contextual information to codecs that encode or decode TIFF data blocks.
    /// </summary>
    /// <remarks>
    /// TIFF compression schemes often depend on tags such as <see cref="TiffTags.Predictor"/>,
    /// <see cref="TiffTags.BitsPerSample"/>, and <see cref="TiffTags.ImageWidth"/>.
    /// The context carries the values the caller already knows about the image.
    /// </remarks>
    public sealed class TiffCodecContext {

        private static readonly IReadOnlyDictionary<TiffTags,object> NoTags=
            new ReadOnlyDictionary<TiffTags,object>(new Dictionary<TiffTags,object>());

        /// <summary>
        /// Gets an empty context with little-endian byte order.
        /// </summary>
        public static TiffCodecContext Empty { get; }=new TiffCodecContext();

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffCodecContext"/> class
        /// with little-endian byte order and no tag values.
        /// </summary>
        public TiffCodecContext():this(TiffByteOrder.LittleEndian,null,0,TiffCodecBlockInfo.Empty) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffCodecContext"/> class
        /// with the specified byte order and no tag values.
        /// </summary>
        /// <param name="byteOrder">The byte order of the TIFF stream.</param>
        public TiffCodecContext(TiffByteOrder byteOrder):this(byteOrder,null,0,TiffCodecBlockInfo.Empty) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffCodecContext"/> class.
        /// </summary>
        /// <param name="byteOrder">The byte order of the TIFF stream.</param>
        /// <param name="tags">The tag values that describe the data block. Single values are stored as objects; multi-value tags may be stored as arrays.</param>
        public TiffCodecContext(TiffByteOrder byteOrder,IReadOnlyDictionary<TiffTags,object>? tags):this(byteOrder,tags,0,TiffCodecBlockInfo.Empty) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffCodecContext"/> class.
        /// </summary>
        /// <param name="byteOrder">The byte order of the TIFF stream.</param>
        /// <param name="tags">The tag values that describe the data block. Single values are stored as objects; multi-value tags may be stored as arrays.</param>
        /// <param name="maxDecodedBytes">The maximum number of bytes a codec may produce, or 0 for no limit.</param>
        public TiffCodecContext(TiffByteOrder byteOrder,IReadOnlyDictionary<TiffTags,object>? tags,int maxDecodedBytes):this(byteOrder,tags,maxDecodedBytes,TiffCodecBlockInfo.Empty) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffCodecContext"/> class.
        /// </summary>
        /// <param name="byteOrder">The byte order of the TIFF stream.</param>
        /// <param name="tags">The tag values that describe the data block. Single values are stored as objects; multi-value tags may be stored as arrays.</param>
        /// <param name="maxDecodedBytes">The maximum number of bytes a codec may produce, or 0 for no limit.</param>
        /// <param name="blockInfo">The information about the data block that the codec is processing.</param>
        public TiffCodecContext(TiffByteOrder byteOrder,IReadOnlyDictionary<TiffTags,object>? tags,int maxDecodedBytes,TiffCodecBlockInfo blockInfo) {
            if(byteOrder!=TiffByteOrder.LittleEndian&&byteOrder!=TiffByteOrder.BigEndian) {
                throw new ArgumentOutOfRangeException(nameof(byteOrder));
            }
            if(maxDecodedBytes<0) {
                throw new ArgumentOutOfRangeException(nameof(maxDecodedBytes));
            }
            this.ByteOrder=byteOrder;
            this.Tags=tags??NoTags;
            this.MaxDecodedBytes=maxDecodedBytes;
            this.BlockInfo=blockInfo;
        }

        /// <summary>
        /// Gets the byte order of the TIFF stream.
        /// </summary>
        public TiffByteOrder ByteOrder { get; }

        /// <summary>
        /// Gets the tag values that describe the data block.
        /// </summary>
        public IReadOnlyDictionary<TiffTags,object> Tags { get; }

        /// <summary>
        /// Gets the maximum number of bytes a codec may produce, or 0 for no limit.
        /// </summary>
        public int MaxDecodedBytes { get; }

        /// <summary>
        /// Gets the information about the data block that the codec is processing.
        /// </summary>
        /// <remarks>
        /// Strip-oriented codecs use this value to learn the number of rows in the
        /// current strip and the zero-based strip index. The value is
        /// <see cref="TiffCodecBlockInfo.Empty"/> when the caller does not supply it.
        /// </remarks>
        public TiffCodecBlockInfo BlockInfo { get; }

        /// <summary>
        /// Tries to get a tag value.
        /// </summary>
        /// <param name="tag">The tag identifier.</param>
        /// <param name="value">The tag value, if present.</param>
        /// <returns><c>true</c> if the tag value is present; otherwise, <c>false</c>.</returns>
        public bool TryGetValue(TiffTags tag,out object? value) {
            if(this.Tags.TryGetValue(tag,out var result)) {
                value=result;
                return true;
            }
            value=null;
            return false;
        }

        /// <summary>
        /// Gets a tag value, or <c>null</c> when the tag is not present.
        /// </summary>
        /// <param name="tag">The tag identifier.</param>
        /// <returns>The tag value, if present.</returns>
        public object? GetValue(TiffTags tag) {
            return this.TryGetValue(tag,out var value)?value:null;
        }

        /// <summary>
        /// Gets a tag value as a 32-bit signed integer.
        /// </summary>
        /// <param name="tag">The tag identifier.</param>
        /// <param name="defaultValue">The value returned when the tag is missing or cannot be converted.</param>
        /// <returns>The tag value or <paramref name="defaultValue"/>.</returns>
        public int GetInt32(TiffTags tag,int defaultValue) {
            if(!this.TryGetValue(tag,out var value)||value==null) {
                return defaultValue;
            }
            if(value is Array array) {
                if(array.Length==0) {
                    return defaultValue;
                }
                value=array.GetValue(0);
            }
            try {
                return Convert.ToInt32(value,CultureInfo.InvariantCulture);
            } catch(InvalidCastException) {
                return defaultValue;
            } catch(FormatException) {
                return defaultValue;
            } catch(OverflowException) {
                return defaultValue;
            }
        }

        /// <summary>
        /// Gets a tag value as an array of 32-bit signed integers.
        /// </summary>
        /// <param name="tag">The tag identifier.</param>
        /// <returns>The tag values, or an empty array when the tag is missing or cannot be converted.</returns>
        public int[] GetInt32Array(TiffTags tag) {
            if(!this.TryGetValue(tag,out var value)||value==null) {
                return Array.Empty<int>();
            }
            var source=value is Array array?array:new object[] { value };
            var result=new int[source.Length];
            for(var i=0; i<source.Length; i++) {
                try {
                    result[i]=Convert.ToInt32(source.GetValue(i),CultureInfo.InvariantCulture);
                } catch(InvalidCastException) {
                    return Array.Empty<int>();
                } catch(FormatException) {
                    return Array.Empty<int>();
                } catch(OverflowException) {
                    return Array.Empty<int>();
                }
            }
            return result;
        }
    }
}
