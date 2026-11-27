using System;
using System.Collections.Generic;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Describes the size and CLR representation of a TIFF data type.
    /// </summary>
    internal readonly struct TiffTypeInfo {

        internal TiffTypeInfo(int size,Type clrType) {
            this.Size=size;
            this.ClrType=clrType;
        }

        internal int Size { get; }

        internal Type ClrType { get; }
    }

    /// <summary>
    /// Provides cached information about TIFF data types.
    /// </summary>
    internal static class TiffTypeTable {

        private static readonly IReadOnlyDictionary<TiffDataType,TiffTypeInfo> Types=CreateTypes();

        private static readonly IReadOnlyDictionary<Type,TiffDataType> ClrTypes=CreateClrTypes();

        private static IReadOnlyDictionary<TiffDataType,TiffTypeInfo> CreateTypes() {
            return new Dictionary<TiffDataType,TiffTypeInfo> {
                {TiffDataType.TIFF_NOTYPE,new TiffTypeInfo(0,typeof(object))},
                {TiffDataType.TIFF_BYTE,new TiffTypeInfo(1,typeof(byte))},
                {TiffDataType.TIFF_ASCII,new TiffTypeInfo(1,typeof(string))},
                {TiffDataType.TIFF_SHORT,new TiffTypeInfo(2,typeof(ushort))},
                {TiffDataType.TIFF_LONG,new TiffTypeInfo(4,typeof(uint))},
                {TiffDataType.TIFF_RATIONAL,new TiffTypeInfo(8,typeof(TiffRational))},
                {TiffDataType.TIFF_SBYTE,new TiffTypeInfo(1,typeof(sbyte))},
                {TiffDataType.TIFF_UNDEFINED,new TiffTypeInfo(1,typeof(byte))},
                {TiffDataType.TIFF_SSHORT,new TiffTypeInfo(2,typeof(short))},
                {TiffDataType.TIFF_SLONG,new TiffTypeInfo(4,typeof(int))},
                {TiffDataType.TIFF_SRATIONAL,new TiffTypeInfo(8,typeof(TiffRational))},
                {TiffDataType.TIFF_FLOAT,new TiffTypeInfo(4,typeof(float))},
                {TiffDataType.TIFF_DOUBLE,new TiffTypeInfo(8,typeof(double))},
                {TiffDataType.TIFF_IFD,new TiffTypeInfo(4,typeof(uint))}
            };
        }

        private static IReadOnlyDictionary<Type,TiffDataType> CreateClrTypes() {
            return new Dictionary<Type,TiffDataType> {
                {typeof(byte),TiffDataType.TIFF_BYTE},
                {typeof(sbyte),TiffDataType.TIFF_SBYTE},
                {typeof(char),TiffDataType.TIFF_ASCII},
                {typeof(string),TiffDataType.TIFF_ASCII},
                {typeof(short),TiffDataType.TIFF_SSHORT},
                {typeof(ushort),TiffDataType.TIFF_SHORT},
                {typeof(int),TiffDataType.TIFF_SLONG},
                {typeof(uint),TiffDataType.TIFF_LONG},
                {typeof(long),TiffDataType.TIFF_SRATIONAL},
                {typeof(ulong),TiffDataType.TIFF_RATIONAL},
                {typeof(float),TiffDataType.TIFF_FLOAT},
                {typeof(double),TiffDataType.TIFF_DOUBLE},
                {typeof(TiffRational),TiffDataType.TIFF_RATIONAL},
                {typeof(TiffHandle),TiffDataType.TIFF_LONG}
            };
        }

        internal static bool IsBuiltIn(TiffDataType type) {
            return Types.ContainsKey(type);
        }

        internal static int Sizeof(TiffDataType type) {
            return Sizeof(type,null);
        }

        internal static int Sizeof(TiffDataType type,TiffValueCodecRegistry? codecs) {
            if(Types.TryGetValue(type,out var info)) {
                return info.Size;
            }
            return codecs!=null&&codecs.TryGet(type,out var codec)?codec!.Size:0;
        }

        internal static Type Typeof(TiffDataType type) {
            return Typeof(type,null);
        }

        internal static Type Typeof(TiffDataType type,TiffValueCodecRegistry? codecs) {
            if(Types.TryGetValue(type,out var info)) {
                return info.ClrType;
            }
            return codecs!=null&&codecs.TryGet(type,out var codec)?codec!.ClrType:typeof(object);
        }

        internal static TiffDataType TiffDataTypeof(Type type) {
            if(type==null) {
                throw new ArgumentNullException(nameof(type));
            }
            if(type.IsEnum) {
                type=Enum.GetUnderlyingType(type);
            }
            if(ClrTypes.TryGetValue(type,out var result)) {
                return result;
            }
            throw new ArgumentException($"The type '{type}' is not supported by TIFF.",nameof(type));
        }
    }
}
