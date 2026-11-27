using System;
using System.Globalization;

namespace Saraff.Tiff.Core {

    /// <summary>
    /// Reads and writes a single TIFF value using the specified data type.
    /// </summary>
    internal static class TiffValueCodec {

        internal static object ReadOne(TiffBinaryReader reader,TiffDataType dataType) {
            return ReadOne(reader,dataType,null);
        }

        internal static object ReadOne(TiffBinaryReader reader,TiffDataType dataType,TiffValueCodecRegistry? codecs) {
            switch(dataType) {
                case TiffDataType.TIFF_BYTE:
                case TiffDataType.TIFF_UNDEFINED:
                    return reader.ReadByte();
                case TiffDataType.TIFF_SBYTE:
                    return reader.ReadSByte();
                case TiffDataType.TIFF_SHORT:
                    return reader.ReadUInt16();
                case TiffDataType.TIFF_SSHORT:
                    return reader.ReadInt16();
                case TiffDataType.TIFF_LONG:
                case TiffDataType.TIFF_IFD:
                    return reader.ReadUInt32();
                case TiffDataType.TIFF_SLONG:
                    return reader.ReadInt32();
                case TiffDataType.TIFF_RATIONAL:
                    return reader.ReadRational(false);
                case TiffDataType.TIFF_SRATIONAL:
                    return reader.ReadRational(true);
                case TiffDataType.TIFF_FLOAT:
                    return reader.ReadSingle();
                case TiffDataType.TIFF_DOUBLE:
                    return reader.ReadDouble();
                case TiffDataType.TIFF_ASCII:
                    throw new TiffFormatException("ASCII values must be read as a string.");
                default:
                    if(codecs!=null&&codecs.TryGet(dataType,out var codec)) {
                        return codec!.Read(reader.ReadBytes(codec.Size),0,reader.ByteOrder);
                    }
                    throw new TiffFormatException($"Unsupported TIFF data type '{dataType}'.");
            }
        }

        internal static void Write(TiffBinaryWriter writer,TiffDataType dataType,object? value) {
            Write(writer,dataType,value,null);
        }

        internal static void Write(TiffBinaryWriter writer,TiffDataType dataType,object? value,TiffValueCodecRegistry? codecs) {
            if(value==null) {
                throw new ArgumentException("A tag value cannot be null.",nameof(value));
            }
            var valueType=value.GetType();
            if(valueType.IsEnum&&TiffTypeTable.IsBuiltIn(dataType)) {
                value=Convert.ChangeType(value,Enum.GetUnderlyingType(valueType),CultureInfo.InvariantCulture);
                valueType=value.GetType();
            }

            switch(dataType) {
                case TiffDataType.TIFF_BYTE:
                case TiffDataType.TIFF_UNDEFINED:
                    writer.WriteByte(ToByte(value));
                    break;
                case TiffDataType.TIFF_ASCII:
                    writer.WriteByte(ToAsciiByte(value));
                    break;
                case TiffDataType.TIFF_SBYTE:
                    writer.WriteSByte(Convert.ToSByte(value,CultureInfo.InvariantCulture));
                    break;
                case TiffDataType.TIFF_SHORT:
                    writer.WriteUInt16(Convert.ToUInt16(value,CultureInfo.InvariantCulture));
                    break;
                case TiffDataType.TIFF_SSHORT:
                    writer.WriteInt16(Convert.ToInt16(value,CultureInfo.InvariantCulture));
                    break;
                case TiffDataType.TIFF_LONG:
                    if(value is TiffHandle handle) {
                        writer.WriteUInt32(ToOffset(handle.Offset));
                    } else {
                        writer.WriteUInt32(Convert.ToUInt32(value,CultureInfo.InvariantCulture));
                    }
                    break;
                case TiffDataType.TIFF_IFD:
                    if(value is TiffHandle ifdHandle) {
                        writer.WriteUInt32(ToOffset(ifdHandle.Offset));
                    } else {
                        writer.WriteUInt32(Convert.ToUInt32(value,CultureInfo.InvariantCulture));
                    }
                    break;
                case TiffDataType.TIFF_SLONG:
                    writer.WriteInt32(Convert.ToInt32(value,CultureInfo.InvariantCulture));
                    break;
                case TiffDataType.TIFF_RATIONAL:
                    WriteRational(writer,value,false);
                    break;
                case TiffDataType.TIFF_SRATIONAL:
                    WriteRational(writer,value,true);
                    break;
                case TiffDataType.TIFF_FLOAT:
                    writer.WriteSingle(Convert.ToSingle(value,CultureInfo.InvariantCulture));
                    break;
                case TiffDataType.TIFF_DOUBLE:
                    writer.WriteDouble(Convert.ToDouble(value,CultureInfo.InvariantCulture));
                    break;
                default:
                    if(codecs!=null&&codecs.TryGet(dataType,out var codec)) {
                        var buffer=new byte[codec!.Size];
                        codec.Write(buffer,0,value,writer.ByteOrder);
                        writer.WriteBytes(buffer);
                        break;
                    }
                    throw new ArgumentException($"Unsupported TIFF data type '{dataType}'.",nameof(dataType));
            }
        }

        internal static uint ToOffset(long offset) {
            if(offset<0||offset>uint.MaxValue) {
                throw new NotSupportedException("Classic TIFF cannot address data beyond 4 GiB.");
            }
            return (uint)offset;
        }

        private static byte ToByte(object value) {
            return value is char character?(byte)character:Convert.ToByte(value,CultureInfo.InvariantCulture);
        }

        private static byte ToAsciiByte(object value) {
            if(value is char character) {
                return (byte)character;
            }
            if(value is byte byteValue) {
                return byteValue;
            }
            if(value is string text&&text.Length==1) {
                return (byte)text[0];
            }
            throw new ArgumentException("An ASCII tag value must be a character or a one-character string.",nameof(value));
        }

        private static void WriteRational(TiffBinaryWriter writer,object value,bool signed) {
            if(value is TiffRational rational) {
                writer.WriteRational(rational,signed);
                return;
            }
            if(!signed&&value is ulong rawUnsigned) {
                writer.WriteUInt32((uint)rawUnsigned);
                writer.WriteUInt32((uint)(rawUnsigned>>32));
                return;
            }
            if(signed&&value is long rawSigned) {
                writer.WriteInt32((int)rawSigned);
                writer.WriteInt32((int)(rawSigned>>32));
                return;
            }
            throw new ArgumentException("A RATIONAL tag value must be a TiffRational value.",nameof(value));
        }
    }
}
