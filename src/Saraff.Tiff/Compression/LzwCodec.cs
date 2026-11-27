using System;
using System.Collections.Generic;
using System.IO;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// Implements the TIFF variant of Lempel-Ziv-Welch compression.
    /// </summary>
    /// <remarks>
    /// Codes are packed most-significant-bit first. The encoder follows the
    /// Aldus code-width transition rules used by LibTIFF for compatibility.
    /// </remarks>
    public sealed class LzwCodec:ITiffCompressionCodec {

        private const int ClearCode=256;
        private const int EoiCode=257;
        private const int FirstCode=258;
        private const int TableSize=4096;
        private const int MinWidth=9;
        private const int MaxWidth=12;

        /// <inheritdoc/>
        public TiffCompression Compression => TiffCompression.LZW;

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }

            var input=TiffPredictor.Encode(data,context);
            using(var output=new MemoryStream(input.Length+input.Length/8+16)) {
                var writer=new MsbBitWriter(output);
                writer.Write(ClearCode,MinWidth);

                var width=MinWidth;
                if(input.Length>0) {
                    var dictionary=new Dictionary<int,int>();
                    var maxCode=(1<<width)-1;
                    var nextCode=FirstCode;
                    var prefix=(int)input[0];

                    for(var i=1; i<input.Length; i++) {
                        var value=input[i];
                        var key=(prefix<<8)|value;
                        if(dictionary.TryGetValue(key,out var code)) {
                            prefix=code;
                            continue;
                        }

                        writer.Write(prefix,width);
                        dictionary[key]=nextCode++;
                        if(nextCode==TableSize-2) {
                            writer.Write(ClearCode,width);
                            dictionary.Clear();
                            nextCode=FirstCode;
                            width=MinWidth;
                            maxCode=(1<<width)-1;
                        } else if(nextCode>maxCode&&width<MaxWidth) {
                            width++;
                            maxCode=(1<<width)-1;
                        }
                        prefix=value;
                    }

                    writer.Write(prefix,width);
                }

                writer.Write(EoiCode,width);
                writer.Flush();
                return output.ToArray();
            }
        }

        /// <inheritdoc/>
        public byte[] Decompress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }

            var reader=new MsbBitReader(data);
            var output=new DecodedBuffer((int)Math.Min((long)data.Length*4,1024*1024),context.MaxDecodedBytes);
            var prefixes=new int[TableSize];
            var suffixes=new byte[TableSize];
            var firstBytes=new byte[TableSize];
            var stringBuffer=new byte[TableSize];

            for(var i=0; i<256; i++) {
                prefixes[i]=-1;
                suffixes[i]=(byte)i;
                firstBytes[i]=(byte)i;
            }

            var width=MinWidth;
            var nextCode=FirstCode;
            var oldCode=-1;

            while(true) {
                var code=reader.Read(width);
                if(code==ClearCode) {
                    width=MinWidth;
                    nextCode=FirstCode;
                    oldCode=-1;
                    continue;
                }
                if(code==EoiCode) {
                    break;
                }

                byte firstByte;
                if(oldCode<0) {
                    if(code>255) {
                        throw new TiffFormatException("The LZW stream does not start with a literal code.");
                    }
                    output.WriteByte((byte)code);
                    oldCode=code;
                    continue;
                }

                if(code<nextCode) {
                    if(code>255) {
                        this.AppendString(code,prefixes,suffixes,stringBuffer,output);
                    } else {
                        output.WriteByte((byte)code);
                    }
                    firstByte=firstBytes[code];
                } else if(code==nextCode&&nextCode<TableSize) {
                    this.AppendString(oldCode,prefixes,suffixes,stringBuffer,output);
                    output.WriteByte(firstBytes[oldCode]);
                    firstByte=firstBytes[oldCode];
                } else {
                    throw new TiffFormatException($"The LZW stream uses an unknown code {code}.");
                }

                if(nextCode>=TableSize) {
                    throw new TiffFormatException("The LZW code table overflowed without a clear code.");
                }
                prefixes[nextCode]=oldCode;
                suffixes[nextCode]=firstByte;
                firstBytes[nextCode]=firstBytes[oldCode];
                nextCode++;
                if(nextCode>(1<<width)-2&&width<MaxWidth) {
                    width++;
                }
                oldCode=code;
            }

            return TiffPredictor.Decode(output.ToArray(),context);
        }

        private void AppendString(int code,int[] prefixes,byte[] suffixes,byte[] buffer,DecodedBuffer output) {
            var length=0;
            var current=code;
            while(current>=0) {
                if(length>=buffer.Length) {
                    throw new TiffFormatException("The LZW string table is corrupted.");
                }
                buffer[length++]=suffixes[current];
                current=prefixes[current];
            }
            for(var i=length-1; i>=0; i--) {
                output.WriteByte(buffer[i]);
            }
        }

        private sealed class MsbBitReader {

            private readonly byte[] _data;

            private int _position;

            private uint _buffer;

            private int _bits;

            internal MsbBitReader(byte[] data) {
                this._data=data;
            }

            internal int Read(int count) {
                while(this._bits<count) {
                    if(this._position>=this._data.Length) {
                        throw new TiffFormatException("The LZW stream is truncated.");
                    }
                    this._buffer=(this._buffer<<8)|this._data[this._position++];
                    this._bits+=8;
                }
                var value=(int)((this._buffer>>(this._bits-count))&((1u<<count)-1));
                this._bits-=count;
                return value;
            }
        }

        private sealed class MsbBitWriter {

            private readonly Stream _output;

            private uint _buffer;

            private int _bits;

            internal MsbBitWriter(Stream output) {
                this._output=output;
            }

            internal void Write(int code,int count) {
                this._buffer=(this._buffer<<count)|(uint)code;
                this._bits+=count;
                while(this._bits>=8) {
                    this._bits-=8;
                    this._output.WriteByte((byte)(this._buffer>>this._bits));
                }
            }

            internal void Flush() {
                if(this._bits>0) {
                    this._output.WriteByte((byte)(this._buffer<<(8-this._bits)));
                    this._bits=0;
                }
            }
        }
    }
}
