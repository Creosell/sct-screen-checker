namespace ScreenChecker.Models
    {
    /// <summary>
    /// A point measured fewer than three times.
    /// </summary>
    /// <param name="Name">Name of the point.</param>
    /// <param name="Attempts">Number of attempts of the point.</param>
    public sealed record SavePoint(string Name, int Attempts);

    /// <summary>
    /// A remark against the specification that another measurement may still fix: the check comes from a point
    /// that was measured fewer than three times.
    /// </summary>
    /// <param name="Points">The points measured fewer than three times that the check comes from, each with its attempts.</param>
    /// <param name="Parameter">Name of the checked metric.</param>
    /// <param name="Value">The measured value.</param>
    /// <param name="Limit">The bound the value misses with its label, e.g. "min 425".</param>
    /// <param name="Status">Warning (below typ) or fail (outside min/max).</param>
    public sealed record SaveRepeat(IReadOnlyList<SavePoint> Points, string Parameter, string Value, string Limit, SpecStatus Status);

    /// <summary>
    /// A remark against the specification that a repeat will not change: every point it comes from has three attempts.
    /// </summary>
    /// <param name="Parameter">Name of the checked metric; the x and y of one color are shown as one, e.g. "White (x / y)".</param>
    /// <param name="Value">The measured value.</param>
    /// <param name="Limit">The bound the value misses with its label, e.g. "min 425".</param>
    /// <param name="Status">Warning (below typ) or fail (outside min/max).</param>
    public sealed record SaveRemark(string Parameter, string Value, string Limit, SpecStatus Status);

    /// <summary>
    /// What the confirmation of saving shows: the remarks that a repeat may fix first, then those that stay.
    /// </summary>
    /// <param name="Incomplete">True when some points are not measured.</param>
    /// <param name="Repeat">Remarks of points that were measured fewer than three times.</param>
    /// <param name="Remarks">Remarks of points that have enough attempts.</param>
    public sealed record SaveConfirmation(bool Incomplete, IReadOnlyList<SaveRepeat> Repeat, IReadOnlyList<SaveRemark> Remarks);
    }
