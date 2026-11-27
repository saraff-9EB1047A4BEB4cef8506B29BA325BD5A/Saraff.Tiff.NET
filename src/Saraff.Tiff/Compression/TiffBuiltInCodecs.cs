using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression {

    /// <summary>
    /// Registers the codecs that are built into the library.
    /// </summary>
    internal static class TiffBuiltInCodecs {

        internal static void Register(TiffCodecRegistry registry) {
            registry.RegisterOrReplace(new TiffCompressionCodecNone());
            registry.RegisterOrReplace(new PackBitsCodec());
            registry.RegisterOrReplace(new DeflateCodec(TiffCompression.ADOBE_DEFLATE));
            registry.RegisterOrReplace(new DeflateCodec(TiffCompression.DEFLATE));
            registry.RegisterOrReplace(new LzwCodec());
        }
    }
}
