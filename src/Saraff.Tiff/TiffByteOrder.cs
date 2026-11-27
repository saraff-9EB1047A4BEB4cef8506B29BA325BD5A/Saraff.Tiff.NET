namespace Saraff.Tiff {

    /// <summary>
    /// Byte order used by a TIFF file.
    /// </summary>
    public enum TiffByteOrder {

        /// <summary>
        /// Intel byte order ("II", least significant byte first).
        /// </summary>
        LittleEndian,

        /// <summary>
        /// Motorola byte order ("MM", most significant byte first).
        /// </summary>
        BigEndian
    }
}
