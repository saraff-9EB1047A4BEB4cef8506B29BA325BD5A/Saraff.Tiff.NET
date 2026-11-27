using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Provides a cached mapping from TIFF tags to CLR enum types.
    /// </summary>
    internal static class TiffTagRegistry {

        private static readonly Lazy<IReadOnlyDictionary<TiffTags,Type>> TagTypes=new Lazy<IReadOnlyDictionary<TiffTags,Type>>(CreateTagTypes);

        private static IReadOnlyDictionary<TiffTags,Type> CreateTagTypes() {
            var result=new Dictionary<TiffTags,Type>();
            foreach(var type in typeof(TiffTags).GetTypeInfo().Assembly.GetTypes()) {
                if(!type.GetTypeInfo().IsEnum) {
                    continue;
                }
                foreach(var attribute in type.GetTypeInfo().GetCustomAttributes(typeof(TiffTagAttribute),false)) {
                    var tagAttribute=(TiffTagAttribute)attribute;
                    if(!result.ContainsKey(tagAttribute.Tag)) {
                        result.Add(tagAttribute.Tag,type);
                    }
                }
            }
            return result;
        }

        internal static object? ToClrType(TiffTags tag,object? value) {
            if(value==null) {
                return null;
            }
            if(value is string||value is TiffRational||value is char) {
                return value;
            }
            if(!TagTypes.Value.TryGetValue(tag,out var enumType)) {
                return value;
            }
            try {
                var underlyingType=Enum.GetUnderlyingType(enumType);
                var converted=Convert.ChangeType(value,underlyingType,CultureInfo.InvariantCulture);
                return Enum.ToObject(enumType,converted);
            } catch(InvalidCastException) {
                return value;
            } catch(FormatException) {
                return value;
            } catch(OverflowException) {
                return value;
            }
        }
    }
}
