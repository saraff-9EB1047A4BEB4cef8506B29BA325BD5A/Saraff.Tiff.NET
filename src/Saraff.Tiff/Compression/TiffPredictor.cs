using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// Applies and reverses the TIFF horizontal differencing predictor.
    /// </summary>
    internal static class TiffPredictor {

        internal static byte[] Encode(byte[] data,TiffCodecContext context) {
            var predictor=GetPredictor(context);
            if(predictor==1) {
                return data;
            }
            var layout=CreateLayout(data,context,predictor);
            var result=(byte[])data.Clone();
            Apply(result,layout,true);
            return result;
        }

        internal static byte[] Decode(byte[] data,TiffCodecContext context) {
            var predictor=GetPredictor(context);
            if(predictor==1) {
                return data;
            }
            var layout=CreateLayout(data,context,predictor);
            Apply(data,layout,false);
            return data;
        }

        private static int GetPredictor(TiffCodecContext context) {
            var predictor=context.GetInt32(TiffTags.Predictor,(int)TiffPredictorValue.NONE);
            switch(predictor) {
                case (int)TiffPredictorValue.NONE:
                    return 1;
                case (int)TiffPredictorValue.HORIZONTAL:
                    return 2;
                case (int)TiffPredictorValue.FLOATINGPOINT:
                    throw new NotSupportedException("The TIFF floating-point predictor is not implemented.");
                default:
                    throw new NotSupportedException($"Unsupported TIFF predictor value {predictor}.");
            }
        }

        private static PredictorLayout CreateLayout(byte[] data,TiffCodecContext context,int predictor) {
            if(predictor!=2) {
                throw new NotSupportedException($"Unsupported TIFF predictor value {predictor}.");
            }

            var width=context.GetInt32(TiffTags.TileWidth,0);
            if(width<=0) {
                width=context.GetInt32(TiffTags.ImageWidth,0);
            }
            if(width<=0) {
                throw new ArgumentException("The TIFF predictor requires a positive ImageWidth or TileWidth tag.",nameof(context));
            }

            var bits=context.GetInt32Array(TiffTags.BitsPerSample);
            if(bits.Length==0) {
                throw new ArgumentException("The TIFF predictor requires the BitsPerSample tag.",nameof(context));
            }
            var bitsPerSample=bits[0];
            for(var i=1; i<bits.Length; i++) {
                if(bits[i]!=bitsPerSample) {
                    throw new NotSupportedException("The TIFF predictor requires equal BitsPerSample values.");
                }
            }
            if(bitsPerSample!=8&&bitsPerSample!=16&&bitsPerSample!=32) {
                throw new NotSupportedException(
                    $"The TIFF horizontal predictor does not support {bitsPerSample}-bit samples.");
            }

            var samplesPerPixel=context.GetInt32(TiffTags.SamplesPerPixel,1);
            if(samplesPerPixel<=0) {
                throw new ArgumentException("SamplesPerPixel must be positive.",nameof(context));
            }

            var planar=context.GetInt32(TiffTags.PlanarConfiguration,(int)TiffPlanarConfig.CONTIG);
            if(planar!=1&&planar!=2) {
                throw new NotSupportedException($"Unsupported TIFF PlanarConfiguration value {planar}.");
            }

            var bytesPerSample=bitsPerSample/8;
            var samplesPerRow=planar==2?1:samplesPerPixel;
            var rowBytes=(long)width*samplesPerRow*bytesPerSample;
            if(rowBytes<=0||rowBytes>int.MaxValue) {
                throw new TiffFormatException("The TIFF predictor row size is invalid.");
            }
            if(data.Length%(int)rowBytes!=0) {
                throw new TiffFormatException("The TIFF data length is not a multiple of the predictor row size.");
            }

            return new PredictorLayout((int)rowBytes,bytesPerSample,planar==2?1:samplesPerPixel,
                data.Length/(int)rowBytes,context.ByteOrder);
        }

        private static void Apply(byte[] data,PredictorLayout layout,bool encode) {
            var totalSamples=layout.RowBytes/layout.BytesPerSample;
            var mask=layout.BytesPerSample==4?uint.MaxValue:(1u<<(layout.BytesPerSample*8))-1;

            for(var row=0; row<layout.Rows; row++) {
                var rowStart=row*layout.RowBytes;
                if(encode) {
                    for(var sample=totalSamples-1; sample>=layout.StrideSamples; sample--) {
                        var current=rowStart+sample*layout.BytesPerSample;
                        var previous=current-layout.StrideSamples*layout.BytesPerSample;
                        var value=ReadSample(data,current,layout.BytesPerSample,layout.ByteOrder);
                        var prior=ReadSample(data,previous,layout.BytesPerSample,layout.ByteOrder);
                        WriteSample(data,current,layout.BytesPerSample,unchecked(value-prior)&mask,layout.ByteOrder);
                    }
                } else {
                    for(var sample=layout.StrideSamples; sample<totalSamples; sample++) {
                        var current=rowStart+sample*layout.BytesPerSample;
                        var previous=current-layout.StrideSamples*layout.BytesPerSample;
                        var value=ReadSample(data,current,layout.BytesPerSample,layout.ByteOrder);
                        var prior=ReadSample(data,previous,layout.BytesPerSample,layout.ByteOrder);
                        WriteSample(data,current,layout.BytesPerSample,unchecked(value+prior)&mask,layout.ByteOrder);
                    }
                }
            }
        }

        private static uint ReadSample(byte[] data,int offset,int size,TiffByteOrder byteOrder) {
            switch(size) {
                case 1:
                    return data[offset];
                case 2:
                    return byteOrder==TiffByteOrder.LittleEndian
                        ?(uint)(data[offset]|(data[offset+1]<<8))
                        :(uint)((data[offset]<<8)|data[offset+1]);
                case 4:
                    if(byteOrder==TiffByteOrder.LittleEndian) {
                        return (uint)(data[offset]|(data[offset+1]<<8)|(data[offset+2]<<16)|(data[offset+3]<<24));
                    }
                    return (uint)((data[offset]<<24)|(data[offset+1]<<16)|(data[offset+2]<<8)|data[offset+3]);
                default:
                    throw new NotSupportedException($"Unsupported sample size {size}.");
            }
        }

        private static void WriteSample(byte[] data,int offset,int size,uint value,TiffByteOrder byteOrder) {
            switch(size) {
                case 1:
                    data[offset]=(byte)value;
                    break;
                case 2:
                    if(byteOrder==TiffByteOrder.LittleEndian) {
                        data[offset]=(byte)value;
                        data[offset+1]=(byte)(value>>8);
                    } else {
                        data[offset]=(byte)(value>>8);
                        data[offset+1]=(byte)value;
                    }
                    break;
                case 4:
                    if(byteOrder==TiffByteOrder.LittleEndian) {
                        data[offset]=(byte)value;
                        data[offset+1]=(byte)(value>>8);
                        data[offset+2]=(byte)(value>>16);
                        data[offset+3]=(byte)(value>>24);
                    } else {
                        data[offset]=(byte)(value>>24);
                        data[offset+1]=(byte)(value>>16);
                        data[offset+2]=(byte)(value>>8);
                        data[offset+3]=(byte)value;
                    }
                    break;
                default:
                    throw new NotSupportedException($"Unsupported sample size {size}.");
            }
        }

        private readonly struct PredictorLayout {

            internal PredictorLayout(int rowBytes,int bytesPerSample,int strideSamples,int rows,TiffByteOrder byteOrder) {
                this.RowBytes=rowBytes;
                this.BytesPerSample=bytesPerSample;
                this.StrideSamples=strideSamples;
                this.Rows=rows;
                this.ByteOrder=byteOrder;
            }

            internal int RowBytes { get; }

            internal int BytesPerSample { get; }

            internal int StrideSamples { get; }

            internal int Rows { get; }

            internal TiffByteOrder ByteOrder { get; }
        }

        private enum TiffPredictorValue {
            NONE=1,
            HORIZONTAL=2,
            FLOATINGPOINT=3
        }
    }
}
