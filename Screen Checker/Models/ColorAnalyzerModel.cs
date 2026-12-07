namespace ScreenChecker.Models
    {
    /// <summary>
    /// Konica Minolta color analyzer detected at connection time.
    /// </summary>
    public enum ColorAnalyzerModel
        {
        /// <summary>Model has not been detected.</summary>
        Unknown = 0,

        /// <summary>CA-200 / CA-310 family, accessed through the legacy CA-SDK COM server.</summary>
        CA310 = 1,

        /// <summary>CA-410 family, accessed through CA-SDK2.</summary>
        CA410 = 2,

        /// <summary>CA-210, accessed through the legacy CA-SDK COM server like the CA-310.</summary>
        CA210 = 3,

        /// <summary>CA-510 (CA-500 series), accessed through CA-SDK2 like the CA-410.</summary>
        CA510 = 4
        }

    /// <summary>
    /// Presentation and family helpers for <see cref="ColorAnalyzerModel"/>.
    /// </summary>
    public static class ColorAnalyzerModelExtensions
        {
        /// <summary>
        /// Returns the user-facing model name, or an em dash when the model is unknown.
        /// </summary>
        /// <param name="model">Analyzer model.</param>
        /// <returns>Display name such as "CA-410".</returns>
        public static string ToDisplayName(this ColorAnalyzerModel model) => model switch
            {
            ColorAnalyzerModel.CA210 => "CA-210",
            ColorAnalyzerModel.CA310 => "CA-310",
            ColorAnalyzerModel.CA410 => "CA-410",
            ColorAnalyzerModel.CA510 => "CA-510",
            _ => "—"
            };

        /// <summary>
        /// Maps a model to the model that defines its SDK and capabilities: CA-210 to CA-310 (CA-SDK), CA-510 to CA-410 (CA-SDK2).
        /// </summary>
        /// <param name="model">Analyzer model.</param>
        /// <returns>The family model; <see cref="ColorAnalyzerModel.CA310"/> and <see cref="ColorAnalyzerModel.CA410"/> map to themselves, unknown stays unknown.</returns>
        public static ColorAnalyzerModel GetFamily(this ColorAnalyzerModel model) => model switch
            {
            ColorAnalyzerModel.CA210 => ColorAnalyzerModel.CA310,
            ColorAnalyzerModel.CA510 => ColorAnalyzerModel.CA410,
            _ => model
            };

        /// <summary>
        /// Determines the model from the product type string the SDK reports (<c>CAType</c>).
        /// </summary>
        /// <param name="caType">Product type string such as "CA-210"; may be null or empty when the SDK gave none.</param>
        /// <param name="family">Model of the SDK the unit answered through, returned when the string is not recognized.</param>
        /// <returns>The recognized model, otherwise <paramref name="family"/>.</returns>
        public static ColorAnalyzerModel FromCaType(string? caType, ColorAnalyzerModel family)
            {
            if (string.IsNullOrWhiteSpace(caType)) return family;

            foreach (var model in KnownModels)
                {
                if (caType.Contains(model.ToDisplayName(), StringComparison.OrdinalIgnoreCase)
                    || caType.Contains(model.ToDisplayName().Replace("-", string.Empty), StringComparison.OrdinalIgnoreCase))
                    {
                    return model;
                    }
                }
            return family;
            }

        private static readonly ColorAnalyzerModel[] KnownModels =
            [ColorAnalyzerModel.CA210, ColorAnalyzerModel.CA310, ColorAnalyzerModel.CA410, ColorAnalyzerModel.CA510];
        }
    }
