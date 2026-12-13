using System;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Compression.Ccitt {

    /// <summary>
    /// Registers the CCITT codecs in a <see cref="TiffCodecRegistry"/>.
    /// </summary>
    public static class CcittCodecs {

        /// <summary>
        /// Registers the CCITT RLE, Group 3, and Group 4 codecs, replacing any
        /// existing codecs for the same compression schemes.
        /// </summary>
        /// <param name="registry">The registry to update.</param>
        public static void Register(TiffCodecRegistry registry) {
            if(registry==null) {
                throw new ArgumentNullException(nameof(registry));
            }
            registry.RegisterOrReplace(new CcittRleCodec(TiffCompression.CCITTRLE));
            registry.RegisterOrReplace(new CcittRleCodec(TiffCompression.CCITTRLEW));
            registry.RegisterOrReplace(new CcittGroup3Codec());
            registry.RegisterOrReplace(new CcittGroup4Codec());
        }

        /// <summary>
        /// Creates a registry that contains the built-in codecs and all CCITT codecs.
        /// </summary>
        /// <returns>A new registry.</returns>
        public static TiffCodecRegistry CreateRegistry() {
            var registry=new TiffCodecRegistry();
            Register(registry);
            return registry;
        }
    }
}
