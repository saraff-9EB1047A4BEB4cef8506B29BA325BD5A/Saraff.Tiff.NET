using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Maps TIFF tags to CLR enumeration types and allows additional mappings to be registered.
    /// </summary>
    /// <remarks>
    /// The registry is process-wide and thread-safe. It is initialized from the
    /// <see cref="TiffTagAttribute"/> declarations in the Saraff.Tiff assembly, and
    /// external assemblies may register their own annotated enumerations.
    /// </remarks>
    public static class TiffTagRegistry {

        private static readonly object Sync=new object();

        private static Dictionary<TiffTags,Type> _tagTypes=CreateInitialTagTypes();

        private static Dictionary<TiffTags,Type> CreateInitialTagTypes() {
            var result=new Dictionary<TiffTags,Type>();
            ScanAssembly(typeof(TiffTags).GetTypeInfo().Assembly,result,false);
            return result;
        }

        private static void ScanAssembly(Assembly assembly,Dictionary<TiffTags,Type> result,bool failOnConflict) {
            foreach(var type in assembly.GetTypes()) {
                if(!type.GetTypeInfo().IsEnum) {
                    continue;
                }
                foreach(var attribute in type.GetTypeInfo().GetCustomAttributes(typeof(TiffTagAttribute),false)) {
                    var tagAttribute=(TiffTagAttribute)attribute;
                    Add(result,tagAttribute.Tag,type,failOnConflict);
                }
            }
        }

        private static void Add(Dictionary<TiffTags,Type> result,TiffTags tag,Type enumType,bool failOnConflict) {
            if(result.TryGetValue(tag,out var existing)) {
                if(existing==enumType) {
                    return;
                }
                if(failOnConflict) {
                    throw new ArgumentException(
                        $"The tag 0x{(ushort)tag:X4} is already mapped to the type '{existing.FullName}'.",
                        nameof(enumType));
                }
                return;
            }
            result.Add(tag,enumType);
        }

        private static void ValidateEnumType(Type enumType,string parameterName) {
            if(enumType==null) {
                throw new ArgumentNullException(parameterName);
            }
            if(!enumType.GetTypeInfo().IsEnum) {
                throw new ArgumentException($"The type '{enumType}' is not an enumeration.",parameterName);
            }
        }

        /// <summary>
        /// Registers an enumeration type for the specified TIFF tag.
        /// </summary>
        /// <param name="tag">The TIFF tag identifier.</param>
        /// <param name="enumType">The enumeration type used to represent values of the tag.</param>
        public static void Register(TiffTags tag,Type enumType) {
            ValidateEnumType(enumType,nameof(enumType));
            lock(Sync) {
                var result=new Dictionary<TiffTags,Type>(_tagTypes);
                Add(result,tag,enumType,true);
                _tagTypes=result;
            }
        }

        /// <summary>
        /// Registers all TIFF tag mappings declared with <see cref="TiffTagAttribute"/>
        /// on the specified enumeration type.
        /// </summary>
        /// <param name="enumType">The annotated enumeration type.</param>
        public static void Register(Type enumType) {
            ValidateEnumType(enumType,nameof(enumType));

            var mappings=new Dictionary<TiffTags,Type>();
            ScanEnum(enumType,mappings);
            if(mappings.Count==0) {
                throw new ArgumentException(
                    $"The enumeration type '{enumType}' does not declare any {nameof(TiffTagAttribute)} instances.",
                    nameof(enumType));
            }

            lock(Sync) {
                var result=new Dictionary<TiffTags,Type>(_tagTypes);
                foreach(var mapping in mappings) {
                    Add(result,mapping.Key,mapping.Value,true);
                }
                _tagTypes=result;
            }
        }

        private static void ScanEnum(Type enumType,Dictionary<TiffTags,Type> result) {
            foreach(var attribute in enumType.GetTypeInfo().GetCustomAttributes(typeof(TiffTagAttribute),false)) {
                var tagAttribute=(TiffTagAttribute)attribute;
                Add(result,tagAttribute.Tag,enumType,true);
            }
        }

        /// <summary>
        /// Tries to get the enumeration type registered for the specified TIFF tag.
        /// </summary>
        /// <param name="tag">The TIFF tag identifier.</param>
        /// <param name="enumType">The registered enumeration type, if any.</param>
        /// <returns><c>true</c> if a mapping exists; otherwise, <c>false</c>.</returns>
        public static bool TryGetEnumType(TiffTags tag,out Type? enumType) {
            return Volatile.Read(ref _tagTypes).TryGetValue(tag,out enumType);
        }

        /// <summary>
        /// Gets the enumeration type registered for the specified TIFF tag, if any.
        /// </summary>
        /// <param name="tag">The TIFF tag identifier.</param>
        /// <returns>The registered enumeration type, or <c>null</c> when the tag is not mapped.</returns>
        public static Type? GetEnumType(TiffTags tag) {
            return Volatile.Read(ref _tagTypes).TryGetValue(tag,out var enumType)?enumType:null;
        }

        internal static object? ToClrType(TiffTags tag,object? value) {
            if(value==null) {
                return null;
            }
            if(value is string||value is TiffRational||value is char) {
                return value;
            }
            if(!Volatile.Read(ref _tagTypes).TryGetValue(tag,out var enumType)) {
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
