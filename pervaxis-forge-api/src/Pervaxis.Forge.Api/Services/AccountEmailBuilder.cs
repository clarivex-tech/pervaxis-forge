/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */
using System.Text.RegularExpressions;
using Pervaxis.Forge.Api.Models.Configuration;
namespace Pervaxis.Forge.Api.Services;
/// <summary>Derives the root email of a new vertical AWS account from the shared mailbox (issue #392).</summary>
public static class AccountEmailBuilder
{
    private static readonly Regex AccountNameRegex = new("^[a-z][a-z0-9]{2,19}$", RegexOptions.Compiled);
    private static readonly Regex SlugRegex = new("^[a-z][a-z0-9-]*$", RegexOptions.Compiled);
    private static readonly Regex LocalPartRegex = new("^[a-z0-9][a-z0-9._]*$", RegexOptions.Compiled);
    private static readonly Regex DomainRegex = new("^[a-z0-9-]+(\\.[a-z0-9-]+)+$", RegexOptions.Compiled);
    // Stops a runaway loop; an Organization near this many accounts for one name needs a person to look.
    private const int MaxSuffix = 99;

    /// <summary>One word: lowercase letters and digits, starting with a letter, 3 to 20 characters.</summary>
    public static bool IsValidAccountName(string? accountName) =>
        accountName is not null && AccountNameRegex.IsMatch(accountName);

    /// <summary>
    /// Returns <c>local+slug-account@domain</c>, or the same with a numeric suffix (<c>-2</c>, <c>-3</c>, ...) when
    /// the address is already in <paramref name="usedEmails"/>. AWS needs an email no other account has ever used.
    /// </summary>
    public static string Build(ForgeAccountEmailOptions options, string slug, string accountName, IEnumerable<string> usedEmails)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(usedEmails);
        var localPart = options.LocalPart.Trim().ToLowerInvariant();
        var domain = options.Domain.Trim().ToLowerInvariant();
        if (!LocalPartRegex.IsMatch(localPart) || !DomainRegex.IsMatch(domain))
        {
            throw new InvalidOperationException(
                $"The account email setting '{ForgeAccountEmailOptions.SectionName}' is missing or invalid.");
        }
        if (slug is null || !SlugRegex.IsMatch(slug))
        {
            throw new ArgumentException("The vertical slug is invalid.", nameof(slug));
        }
        if (!IsValidAccountName(accountName))
        {
            throw new ArgumentException(
                "The account name must be one word: lowercase letters and digits, starting with a letter, 3 to 20 characters.",
                nameof(accountName));
        }

        var used = new HashSet<string>(usedEmails.Select(e => e.Trim()), StringComparer.OrdinalIgnoreCase);
        var tag = $"{slug}-{accountName}";
        for (var n = 1; n <= MaxSuffix; n++)
        {
            var candidate = n == 1 ? $"{localPart}+{tag}@{domain}" : $"{localPart}+{tag}-{n}@{domain}";
            if (!used.Contains(candidate))
            {
                return candidate;
            }
        }
        throw new InvalidOperationException($"No free account email left for '{tag}'.");
    }
}
