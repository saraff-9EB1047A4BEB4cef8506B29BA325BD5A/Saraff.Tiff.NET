using System;
using System.IO;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// Implements the PackBits run-length encoding used by TIFF.
    /// </summary>
    public sealed class PackBitsCodec:ITiffCompressionCodec {

        /// <inheritdoc/>
        public TiffCompression Compression => TiffCompression.PACKBITS;

        /// <inheritdoc/>
        public byte[] Compress(byte[] data,TiffCodecContext context) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }

            var input=TiffPredictor.Encode(data,context);
            using(var output=new MemoryStream(input.Length+input.Length/128+1)) {
                var position=0;
                while(position<input.Length) {
                    var run=CountRun(input,position);
                    if(run>=3) {
                        output.WriteByte((byte)(257-run));
                        output.WriteByte(input[position]);
                        position+=run;
                        continue;
                    }

                    var start=position;
                    var count=0;
                    while(position<input.Length&&count<128) {
                        run=CountRun(input,position);
                        if(run>=3) {
                            break;
                        }
                        var take=Math.Min(run,128-count);
                        position+=take;
                        count+=take;
                        if(take<run) {
                            break;
                        }
                    }
                    if(count==0) {
                        throw new InvalidOperationException("PackBits encoder made no progress.");
                    }
                    output.WriteByte((byte)(count-1));
                    output.Write(input,start,count);
                }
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

            var output=new DecodedBuffer((int)Math.Min((long)data.Length*2,64*1024),context.MaxDecodedBytes);
            var position=0;
            while(position<data.Length) {
                var control=unchecked((sbyte)data[position++]);
                if(control>=0) {
                    var count=control+1;
                    if(count>data.Length-position) {
                        throw new TiffFormatException("The PackBits literal run is truncated.");
                    }
                    output.Write(data,position,count);
                    position+=count;
                } else if(control!=-128) {
                    var count=1-control;
                    if(position>=data.Length) {
                        throw new TiffFormatException("The PackBits repeat run is truncated.");
                    }
                    output.WriteRepeated(data[position++],count);
                }
            }

            return TiffPredictor.Decode(output.ToArray(),context);
        }

        private static int CountRun(byte[] data,int position) {
            var value=data[position];
            var length=1;
            while(length<128&&position+length<data.Length&&data[position+length]==value) {
                length++;
            }
            return length;
        }
    }
}
