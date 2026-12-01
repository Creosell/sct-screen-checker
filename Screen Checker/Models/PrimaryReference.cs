namespace ScreenChecker.Models
    {
    /// <summary>
    /// Expected chromaticity coordinates of the red, green, blue and white points.
    /// </summary>
    /// <param name="Red">Expected x and y of the red primary.</param>
    /// <param name="Green">Expected x and y of the green primary.</param>
    /// <param name="Blue">Expected x and y of the blue primary.</param>
    /// <param name="White">Expected x and y of the white point.</param>
    public sealed record PrimaryReference((double x, double y) Red, (double x, double y) Green, (double x, double y) Blue, (double x, double y) White)
        {
        /// <summary>
        /// Gets the coordinates of the sRGB primaries and the D65 white point, used when the specification gives none.
        /// </summary>
        public static PrimaryReference Default { get; } = new((0.67, 0.33), (0.21, 0.71), (0.14, 0.08), (0.3127, 0.3290));

        /// <summary>
        /// Gets the expected coordinates of the measurement location; every location other than a primary expects the white point.
        /// </summary>
        /// <param name="location">Measurement location identifier.</param>
        /// <returns>The expected x and y.</returns>
        public (double x, double y) For(string location)
            {
            if (location == MeasurementLocation.RedColor.ToString()) return Red;
            if (location == MeasurementLocation.GreenColor.ToString()) return Green;
            if (location == MeasurementLocation.BlueColor.ToString()) return Blue;
            return White;
            }

        /// <summary>
        /// Reads the typical coordinates of the primaries and the white point from the specification checks.
        /// </summary>
        /// <param name="evaluation">Evaluation whose checks carry the typical values of the specification.</param>
        /// <returns>The reference; null when the specification lacks any of the eight typical values.</returns>
        public static PrimaryReference? FromEvaluation(SpecEvaluation evaluation)
            {
            ArgumentNullException.ThrowIfNull(evaluation);

            double? Typ(string key) => evaluation.Checks.FirstOrDefault(check => check.Key == key)?.Typ;

            (double x, double y)? Point(string name) => Typ($"{name}_x") is { } x && Typ($"{name}_y") is { } y ? (x, y) : null;

            return Point("Red") is { } red && Point("Green") is { } green && Point("Blue") is { } blue && Point("White") is { } white
                ? new PrimaryReference(red, green, blue, white)
                : null;
            }
        }
    }
