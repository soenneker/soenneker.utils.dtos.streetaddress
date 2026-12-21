using System;
using System.Diagnostics.Contracts;
using Soenneker.Extensions.Spans.Readonly.Chars;

namespace Soenneker.Utils.Dtos.StreetAddress;

/// <summary>
/// A utility library for StreetAddress related operations
/// </summary>
public static class StreetAddressUtil
{
    private const int _maxCommaParts = 8;
    private const int _maxLines = 6;

    /// <summary>
    /// Parses a free-form U.S. street-address string into structured address components.
    /// </summary>
    /// <param name="address">The free-form address text.</param>
    /// <returns>The structured address.</returns>
    [Pure]
    public static Soenneker.Dtos.StreetAddress.StreetAddress Parse(string address)
    {
        if (TryParse(address, out Soenneker.Dtos.StreetAddress.StreetAddress? streetAddress))
            return streetAddress!;

        throw new FormatException("The address string is not in the expected format.");
    }

    /// <summary>
    /// Attempts to parse a free-form U.S. street address without throwing for an unrecognized format.
    /// </summary>
    /// <param name="address">The free-form address text.</param>
    /// <param name="streetAddress">Receives the parsed address on success.</param>
    /// <returns>True when the address was recognized.</returns>
    [Pure]
    public static bool TryParse(string address, out Soenneker.Dtos.StreetAddress.StreetAddress? streetAddress)
    {
        streetAddress = null;

        if (string.IsNullOrEmpty(address))
            return false;

        // Avoid scanning twice unless needed
        ReadOnlySpan<char> span = address.AsSpan();
        return span.IndexOf(',') >= 0
            ? TryParseCommaSeparatedAddress(span, out streetAddress)
            : TryParseMultiLineAddress(span, out streetAddress);
    }

    private static bool TryParseCommaSeparatedAddress(ReadOnlySpan<char> address, out Soenneker.Dtos.StreetAddress.StreetAddress? streetAddress)
    {
        streetAddress = null;

        Span<Range> ranges = stackalloc Range[_maxCommaParts];
        int partCount = address.SplitCommaRanges(ranges);

        if (partCount < 4)
            return false;

        ReadOnlySpan<char> third = address[ranges[2]].Trim();
        ReadOnlySpan<char> fourth = address[ranges[3]].Trim();
        bool hasLine2 = third.Length != 2 || fourth.Length < 5;
        if (hasLine2 && partCount < 5)
            return false;

        int idx = hasLine2 ? 5 : 4;
        ReadOnlySpan<char> line1Span = address[ranges[0]].Trim();
        ReadOnlySpan<char> second = address[ranges[1]].Trim();
        ReadOnlySpan<char> line2Span = hasLine2 ? second : default;
        ReadOnlySpan<char> citySpan = hasLine2 ? third : second;
        ReadOnlySpan<char> stateSpan = hasLine2 ? fourth : third;
        ReadOnlySpan<char> postalSpan = hasLine2 ? address[ranges[4]].Trim() : fourth;

        if (line1Span.Length == 0 || citySpan.Length == 0 || stateSpan.Length == 0 || postalSpan.Length == 0)
            return false;

        var line1 = line1Span.ToString();
        string? line2 = hasLine2 && line2Span.Length != 0 ? line2Span.ToString() : null;
        var city = citySpan.ToString();
        var state = stateSpan.ToString();
        var postalCode = postalSpan.ToString();

        string? country = idx < partCount
            ? GetCountry(address[ranges[idx++]].Trim())
            : null;

        string? additionalInfo = idx < partCount
            ? address.JoinCommaSeparated(ranges, idx, partCount - idx)
            : null;

        streetAddress = new Soenneker.Dtos.StreetAddress.StreetAddress
        {
            Line1 = line1,
            Line2 = line2,
            City = city,
            State = state,
            PostalCode = postalCode,
            Country = country,
            AdditionalInfo = additionalInfo
        };

        return true;
    }

    private static bool TryParseMultiLineAddress(ReadOnlySpan<char> address, out Soenneker.Dtos.StreetAddress.StreetAddress? streetAddress)
    {
        streetAddress = null;

        Span<Range> ranges = stackalloc Range[_maxLines];
        int count = address.SplitNonEmptyLineRanges(ranges);

        if (count < 3)
            return false;

        ReadOnlySpan<char> line1Span = address[ranges[0]].Trim();
        if (line1Span.Length == 0)
            return false;

        // Original behavior:
        // - If count > 3 => line2 = parts[1]
        // - Otherwise no line2
        bool hasLine2 = count > 3;

        ReadOnlySpan<char> line2Span = hasLine2 ? address[ranges[1]].Trim() : default;

        ReadOnlySpan<char> cityStatePostalSpan = address[ranges[hasLine2 ? 2 : 1]].Trim();
        ReadOnlySpan<char> countrySpan = address[ranges[hasLine2 ? 3 : 2]].Trim();

        if (cityStatePostalSpan.Length == 0 || countrySpan.Length == 0)
            return false;

        if (!TryExtractCityStatePostal(cityStatePostalSpan, out string city, out string state, out string postalCode))
            return false;

        streetAddress = new Soenneker.Dtos.StreetAddress.StreetAddress
        {
            Line1 = line1Span.ToString(),
            Line2 = hasLine2 && line2Span.Length != 0 ? line2Span.ToString() : null,
            City = city,
            State = state,
            PostalCode = postalCode,
            Country = GetCountry(countrySpan)
        };

        return true;
    }

    private static string? GetCountry(ReadOnlySpan<char> country) => country switch
    {
        "" => null,
        "US" => "US",
        "USA" => "USA",
        "United States" => "United States",
        _ => country.ToString()
    };

    // Parses: "City ST 12345" where ST = 2 letters, postal len >= 5
    private static bool TryExtractCityStatePostal(ReadOnlySpan<char> span, out string city, out string state, out string postalCode)
    {
        city = "";
        state = "";
        postalCode = "";

        int lastSpace = span.LastIndexOf(' ');
        if (lastSpace <= 0 || lastSpace == span.Length - 1)
            return false;

        ReadOnlySpan<char> postalSpan = span[(lastSpace + 1)..].Trim();
        ReadOnlySpan<char> beforePostal = span[..lastSpace].Trim();

        int secondLastSpace = beforePostal.LastIndexOf(' ');
        if (secondLastSpace <= 0 || secondLastSpace == beforePostal.Length - 1)
            return false;

        ReadOnlySpan<char> stateSpan = beforePostal[(secondLastSpace + 1)..].Trim();
        ReadOnlySpan<char> citySpan = beforePostal[..secondLastSpace].Trim();

        if (stateSpan.Length != 2 || postalSpan.Length < 5 || citySpan.Length == 0)
            return false;

        // If you want to enforce letters-only state codes cheaply:
        // if (!char.IsLetter(stateSpan[0]) || !char.IsLetter(stateSpan[1])) return false;

        city = citySpan.ToString();
        state = stateSpan.ToString();
        postalCode = postalSpan.ToString();
        return true;
    }
}
