using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    internal readonly struct CcittCodecSettings {

        internal CcittCodecSettings(int width,int rows,bool lsbFirst) {
            this.Width=width;
            this.Rows=rows;
            this.LsbFirst=lsbFirst;
        }

        internal int Width { get; }

        internal int Rows { get; }

        internal bool LsbFirst { get; }

        internal int Stride => (this.Width+7)/8;

        internal long DecodedLength => (long)this.Stride*this.Rows;
    }

    internal static class CcittCodecParameters {

        internal const int MaxWidth=1<<20;

        internal static CcittCodecSettings Resolve(TiffCodecContext context) {
            if(context==null) {
                throw new ArgumentNullException(nameof(context));
            }

            var width=context.GetInt32(TiffTags.ImageWidth,0);
            if(width<=0) {
                throw new ArgumentException("The CCITT codec requires a positive ImageWidth tag.",nameof(context));
            }
            if(width>MaxWidth) {
                throw new NotSupportedException($"The CCITT codec does not support widths above {MaxWidth} pixels.");
            }

            ValidateBilevel(context);

            var fillOrder=context.GetInt32(TiffTags.FillOrder,(int)TiffFillOrder.MSB2LSB);
            if(fillOrder!=(int)TiffFillOrder.MSB2LSB&&fillOrder!=(int)TiffFillOrder.LSB2MSB) {
                throw new ArgumentException($"Unsupported FillOrder value {fillOrder}.",nameof(context));
            }

            var photometric=context.GetInt32(TiffTags.PhotometricInterpretation,(int)TiffPhotoMetric.WhiteIsZero);
            if(photometric!=(int)TiffPhotoMetric.WhiteIsZero&&photometric!=(int)TiffPhotoMetric.BlackIsZero) {
                throw new NotSupportedException($"The CCITT codec does not support PhotometricInterpretation value {photometric}.");
            }

            return new CcittCodecSettings(
                width,
                ResolveRows(context),
                fillOrder==(int)TiffFillOrder.LSB2MSB);
        }

        internal static void ValidateInput(byte[] data,CcittCodecSettings settings) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            var expected=settings.DecodedLength;
            if(expected>int.MaxValue) {
                throw new TiffFormatException("The uncompressed data is too large.");
            }
            if(data.Length!=(int)expected) {
                throw new ArgumentException(
                    $"The uncompressed data length is {data.Length} bytes; expected {(int)expected}.",
                    nameof(data));
            }
        }

        internal static void ValidateDecodedLimit(CcittCodecSettings settings,int maxDecodedBytes) {
            var total=settings.DecodedLength;
            if(maxDecodedBytes>0&&total>maxDecodedBytes) {
                throw new TiffFormatException("The decompressed data exceeds the configured maximum size.");
            }
            if(total>int.MaxValue) {
                throw new TiffFormatException("The decompressed data is too large.");
            }
        }

        private static void ValidateBilevel(TiffCodecContext context) {
            var bits=context.GetInt32Array(TiffTags.BitsPerSample);
            if(bits.Length>0) {
                foreach(var value in bits) {
                    if(value!=1) {
                        throw new NotSupportedException("The CCITT codec supports only 1 bit per sample.");
                    }
                }
            }

            var samples=context.GetInt32(TiffTags.SamplesPerPixel,1);
            if(samples!=1) {
                throw new NotSupportedException("The CCITT codec supports only one sample per pixel.");
            }
        }

        private static int ResolveRows(TiffCodecContext context) {
            var imageLength=context.GetInt32(TiffTags.ImageLength,0);
            var rowsPerStrip=context.GetInt32(TiffTags.RowsPerStrip,0);
            var block=context.BlockInfo;

            if(block.RowsInStrip>0) {
                if(rowsPerStrip>0&&block.RowsInStrip>rowsPerStrip) {
                    throw new ArgumentException("TiffCodecBlockInfo.RowsInStrip exceeds RowsPerStrip.",nameof(context));
                }
                if(imageLength>0) {
                    if(block.RowsInStrip>imageLength) {
                        throw new ArgumentException("TiffCodecBlockInfo.RowsInStrip exceeds ImageLength.",nameof(context));
                    }
                    if(rowsPerStrip>0) {
                        var end=(long)block.StripIndex*rowsPerStrip+block.RowsInStrip;
                        if(end>imageLength) {
                            throw new ArgumentException("TiffCodecBlockInfo does not fit within ImageLength.",nameof(context));
                        }
                    }
                }
                return block.RowsInStrip;
            }

            if(imageLength<=0) {
                throw new ArgumentException("The CCITT codec requires the ImageLength tag or TiffCodecBlockInfo.RowsInStrip.",nameof(context));
            }
            if(rowsPerStrip>0&&rowsPerStrip<imageLength) {
                throw new ArgumentException("The CCITT codec requires TiffCodecBlockInfo.RowsInStrip for multi-strip images.",nameof(context));
            }
            return imageLength;
        }
    }
}
