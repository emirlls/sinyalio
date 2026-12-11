using System;

namespace Sinyalio.Dtos.Me;

public class MyProfileDto
{
    /// <summary>The city the person lives in; null when not chosen.</summary>
    public Guid? CityId { get; set; }

    public string? CityName { get; set; }
}

public class UpdateMyProfileDto
{
    /// <summary>A city (not a district or neighbourhood); null clears it.</summary>
    public Guid? CityId { get; set; }
}
