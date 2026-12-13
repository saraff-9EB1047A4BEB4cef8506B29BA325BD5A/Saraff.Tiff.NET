namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Converts between packed 1-bit rows and a per-pixel black/white buffer.
    /// </summary>
    internal static class CcittRaster {

        internal static void UnpackRow(byte[] data,int offset,bool[] black,int width,bool lsbFirst) {
            for(var x=0; x<width; x++) {
                var bit=(data[offset+(x>>3)]>>(lsbFirst?x&7:7-(x&7)))&1;
                black[x]=bit!=0;
            }
        }

        internal static void PackRow(bool[] black,byte[] output,int offset,int width,bool lsbFirst) {
            for(var x=0; x<width; x++) {
                if(!black[x]) {
                    continue;
                }
                var mask=lsbFirst?1<<(x&7):0x80>>(x&7);
                output[offset+(x>>3)]|=(byte)mask;
            }
        }
    }
}
