using System;

namespace Saraff.Tiff {

    /// <summary>
    /// The exception that is thrown when TIFF data is malformed or cannot be read safely.
    /// </summary>
    public sealed class TiffFormatException:Exception {

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffFormatException"/> class.
        /// </summary>
        public TiffFormatException() {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffFormatException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public TiffFormatException(string message):base(message) {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TiffFormatException"/> class with a specified error message
        /// and a reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="innerException">The exception that is the cause of the current exception.</param>
        public TiffFormatException(string message,Exception innerException):base(message,innerException) {
        }
    }
}
