using System;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Profiles;

/// <summary>What a person keeps on their account beyond their identity; its id is the person's user id.</summary>
public class UserProfile : AggregateRoot<Guid>
{
    /// <summary>The city the person lives in; the app opens on it. Null when not chosen.</summary>
    public Guid? CityId { get; private set; }

    protected UserProfile()
    {
    }

    public UserProfile(Guid userId)
        : base(userId)
    {
    }

    public void SetCity(Guid? cityId)
    {
        CityId = cityId;
    }
}
