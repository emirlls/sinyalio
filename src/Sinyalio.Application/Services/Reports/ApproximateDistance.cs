using System;

namespace Sinyalio.Services.Reports;

/// <summary>How far a signal is, as a reporter sees it: enough to recognise the place, without a precise measurement.</summary>
public static class ApproximateDistance
{
    public const double StepMeters = 50;

    /// <summary>Rounded to 50 m; "about 0 m" reads as a mistake, so the nearest shown is 50 m.</summary>
    public static double Of(double meters) => Math.Max(StepMeters, Math.Round(meters / StepMeters) * StepMeters);
}
