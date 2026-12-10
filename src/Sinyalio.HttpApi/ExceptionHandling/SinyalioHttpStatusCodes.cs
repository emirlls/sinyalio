using System.Collections.Generic;
using System.Linq;
using System.Net;
using Sinyalio.Constants;
using Volo.Abp.Reflection;

namespace Sinyalio.ExceptionHandling;

/// <summary>
/// HTTP status of every business error code. ABP answers unmapped business exceptions with 403, which would
/// hide validation-like errors, so every code defaults to 400 unless it is listed here.
/// </summary>
public static class SinyalioHttpStatusCodes
{
    private static readonly IReadOnlyDictionary<string, HttpStatusCode> Overrides = new Dictionary<string, HttpStatusCode>
    {
        // Links that existed but can no longer be used.
        [ExceptionCodes.Account.InvalidEmailConfirmationLink] = HttpStatusCode.Gone,
        [ExceptionCodes.Organization.MembershipRequired] = HttpStatusCode.Forbidden,
        [ExceptionCodes.Organization.SignalOutOfScope] = HttpStatusCode.Forbidden
    };

    public static IEnumerable<(string Code, HttpStatusCode StatusCode)> GetAll()
    {
        return ReflectionHelper.GetPublicConstantsRecursively(typeof(ExceptionCodes))
            .Select(code => (code, Overrides.GetValueOrDefault(code, HttpStatusCode.BadRequest)));
    }
}
