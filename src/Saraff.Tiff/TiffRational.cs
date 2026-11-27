using System;
using System.Globalization;

namespace Saraff.Tiff {

    /// <summary>
    /// Represents a TIFF RATIONAL or SRATIONAL value as a numerator and a denominator.
    /// </summary>
    public readonly struct TiffRational:IEquatable<TiffRational> {

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffRational"/> structure.
        /// </summary>
        /// <param name="numerator">The numerator.</param>
        /// <param name="denominator">The denominator.</param>
        public TiffRational(long numerator,long denominator) {
            this.Numerator=numerator;
            this.Denominator=denominator;
        }

        /// <summary>
        /// Gets the numerator.
        /// </summary>
        public long Numerator { get; }

        /// <summary>
        /// Gets the denominator.
        /// </summary>
        public long Denominator { get; }

        /// <summary>
        /// Converts the rational value to a double.
        /// </summary>
        /// <returns>The numerator divided by the denominator, or <see cref="double.NaN"/> when the denominator is zero.</returns>
        public double ToDouble() {
            return this.Denominator==0?double.NaN:(double)this.Numerator/this.Denominator;
        }

        /// <summary>
        /// Creates a rational value from the raw 64-bit representation used by TIFF.
        /// The low 32 bits are the numerator and the high 32 bits are the denominator.
        /// </summary>
        /// <param name="raw">The raw 64-bit value.</param>
        /// <returns>A <see cref="TiffRational"/> value.</returns>
        public static TiffRational FromRaw(ulong raw) {
            return new TiffRational((uint)raw,(uint)(raw>>32));
        }

        /// <summary>
        /// Returns the raw 64-bit representation used by TIFF.
        /// The low 32 bits are the numerator and the high 32 bits are the denominator.
        /// </summary>
        /// <returns>The raw 64-bit value.</returns>
        public ulong ToRaw() {
            return ((ulong)(uint)this.Denominator<<32)|(uint)this.Numerator;
        }

        /// <inheritdoc/>
        public bool Equals(TiffRational other) {
            return this.Numerator==other.Numerator&&this.Denominator==other.Denominator;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) {
            return obj is TiffRational other&&this.Equals(other);
        }

        /// <inheritdoc/>
        public override int GetHashCode() {
            return this.Numerator.GetHashCode()*397^this.Denominator.GetHashCode();
        }

        /// <summary>
        /// Returns the rational value in the form <c>numerator/denominator</c>.
        /// </summary>
        public override string ToString() {
            return string.Format(CultureInfo.InvariantCulture,"{0}/{1}",this.Numerator,this.Denominator);
        }

        /// <summary>
        /// Determines whether two rational values are equal.
        /// </summary>
        public static bool operator ==(TiffRational left,TiffRational right) {
            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two rational values are different.
        /// </summary>
        public static bool operator !=(TiffRational left,TiffRational right) {
            return !left.Equals(right);
        }
    }
}
