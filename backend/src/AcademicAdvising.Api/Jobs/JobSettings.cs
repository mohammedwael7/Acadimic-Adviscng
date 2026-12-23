using System.ComponentModel.DataAnnotations;

namespace AcademicAdvising.Api.Jobs;

public sealed class JobSettings
{
    public const string Section = "Jobs";

    /// <summary>False stops every background job of this process.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>When the daily risk check is due, in UTC.</summary>
    public TimeOnly RiskDetectionAt { get; init; }

    /// <summary>How often the job looks whether the daily check is due.</summary>
    [Range(1, 1440)]
    public int RiskDetectionPollMinutes { get; init; } = 10;

    [Range(1, 1440)]
    public int EmailPollMinutes { get; init; } = 1;
}
