namespace ScreenChecker.Models
    {
    /// <summary>
    /// Result of a report upload run.
    /// </summary>
    public enum UploadOutcome
        {
        /// <summary>Every pending report was uploaded.</summary>
        Uploaded,

        /// <summary>No report was waiting for upload.</summary>
        NothingToUpload,

        /// <summary>At least one upload failed.</summary>
        Failed
        }
    }
