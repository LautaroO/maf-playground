using System.Text.RegularExpressions;

namespace MafPlayground.AI.Guards.Content;

/// <summary>
/// Deterministic pattern detector for a bounded set of structured personal data.
/// Candidates are confirmed with checksums, issuer prefixes, digit grouping, or a
/// nearby keyword so ordinary numbers (years, ranges, order numbers, timestamps,
/// identifiers) are not treated as personal data. Free-text entities such as names
/// and addresses are out of scope; see Guards/README.md for the full limitations.
/// </summary>
public sealed partial class RegexPiiContentInspector : IContentInspector
{
    public const string EmailCategory = "EMAIL";
    public const string PhoneCategory = "PHONE";
    public const string PaymentCardCategory = "PAYMENT_CARD";
    public const string NationalIdCategory = "NATIONAL_ID";
    public const string TaxIdCategory = "TAX_ID";
    public const string BankAccountCategory = "BANK_ACCOUNT";

    private const int KeywordWindow = 32;

    private static readonly int[] CuitPrefixes = [20, 23, 24, 25, 26, 27, 30, 33, 34];
    private static readonly int[] CuitWeights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
    private static readonly int[] CbuBranchWeights = [7, 1, 3, 9, 7, 1, 3];
    private static readonly int[] CbuAccountWeights = [3, 9, 7, 1, 3, 9, 7, 1, 3, 9, 7, 1, 3];

    public ValueTask<ContentInspectionResult> InspectAsync(
        string content,
        ContentOrigin origin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        cancellationToken.ThrowIfCancellationRequested();

        List<ContentFinding> findings = [];
        foreach (Match match in EmailRegex().Matches(content))
        {
            findings.Add(new ContentFinding(EmailCategory, match.Index, match.Length));
        }

        foreach (Match match in PhoneCandidateRegex().Matches(content))
        {
            if (IsPhone(content, match))
            {
                findings.Add(new ContentFinding(PhoneCategory, match.Index, match.Length));
            }
        }

        AddValidated(findings, content, PaymentCardCandidateRegex(), PaymentCardCategory, IsPaymentCard);
        AddValidated(findings, content, CuitCandidateRegex(), TaxIdCategory, IsCuit);
        AddValidated(findings, content, CbuCandidateRegex(), BankAccountCategory, IsCbu);
        foreach (Match match in DniCandidateRegex().Matches(content))
        {
            if (HasKeywordBefore(content, match.Index, DniKeywordRegex()))
            {
                findings.Add(new ContentFinding(NationalIdCategory, match.Index, match.Length));
            }
        }

        return ValueTask.FromResult(new ContentInspectionResult(findings
            .OrderBy(finding => finding.Start)
            .ThenByDescending(finding => finding.Length)
            .ToArray()));
    }

    private static void AddValidated(
        ICollection<ContentFinding> findings,
        string content,
        Regex candidates,
        string category,
        Func<int[], bool> isValid)
    {
        foreach (Match match in candidates.Matches(content))
        {
            if (isValid(Digits(match.ValueSpan)))
            {
                findings.Add(new ContentFinding(category, match.Index, match.Length));
            }
        }
    }

    private static bool IsPhone(string content, Match match)
    {
        int digitCount = 0;
        List<int> groups = [];
        int current = 0;
        foreach (char character in match.ValueSpan)
        {
            if (char.IsAsciiDigit(character))
            {
                digitCount++;
                current++;
            }
            else if (current > 0)
            {
                groups.Add(current);
                current = 0;
            }
        }

        if (current > 0)
        {
            groups.Add(current);
        }

        if (match.Groups["plus"].Success)
        {
            return digitCount is >= 8 and <= 15;
        }

        if (HasKeywordBefore(content, match.Index, PhoneKeywordRegex()))
        {
            return digitCount is >= 7 and <= 15;
        }

        // Without a country code or keyword, accept only the common national shape:
        // area code, exchange and a final four-digit block (11 5555-1234, 011-4321-5678).
        return digitCount is 10 or 11 &&
            groups.Count >= 3 &&
            groups[^1] == 4 &&
            groups.All(length => length is >= 2 and <= 4);
    }

    private static bool IsPaymentCard(int[] digits)
    {
        // Card issuers use leading digits 2-6; this rejects timestamps and most amounts.
        if (digits.Length is < 13 or > 19 || digits[0] is < 2 or > 6)
        {
            return false;
        }

        int sum = 0;
        bool doubleDigit = false;
        for (int index = digits.Length - 1; index >= 0; index--)
        {
            int value = digits[index];
            if (doubleDigit)
            {
                value *= 2;
                if (value > 9)
                {
                    value -= 9;
                }
            }

            sum += value;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    private static bool IsCuit(int[] digits)
    {
        if (digits.Length != 11 || !CuitPrefixes.Contains((digits[0] * 10) + digits[1]))
        {
            return false;
        }

        int sum = 0;
        for (int index = 0; index < CuitWeights.Length; index++)
        {
            sum += digits[index] * CuitWeights[index];
        }

        int verifier = 11 - (sum % 11);
        verifier = verifier switch
        {
            11 => 0,
            10 => 9,
            _ => verifier,
        };
        return verifier == digits[10];
    }

    private static bool IsCbu(int[] digits) =>
        digits.Length == 22 &&
        CbuBlockIsValid(digits.AsSpan(0, 8), CbuBranchWeights) &&
        CbuBlockIsValid(digits.AsSpan(8, 14), CbuAccountWeights);

    private static bool CbuBlockIsValid(ReadOnlySpan<int> block, int[] weights)
    {
        int sum = 0;
        for (int index = 0; index < weights.Length; index++)
        {
            sum += block[index] * weights[index];
        }

        return (10 - (sum % 10)) % 10 == block[^1];
    }

    private static bool HasKeywordBefore(string content, int index, Regex keyword)
    {
        int start = Math.Max(0, index - KeywordWindow);
        return keyword.IsMatch(content.AsSpan(start, index - start));
    }

    private static int[] Digits(ReadOnlySpan<char> value)
    {
        List<int> digits = new(value.Length);
        foreach (char character in value)
        {
            if (char.IsAsciiDigit(character))
            {
                digits.Add(character - '0');
            }
        }

        return [.. digits];
    }

    [GeneratedRegex(
        @"(?<![\p{L}\p{N}._%+-])[\p{L}\p{N}._%+-]+@[\p{L}\p{N}-]+(?:\.[\p{L}\p{N}-]+)*\.\p{L}{2,}(?![\p{L}\p{N}-])",
        RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    // Candidates are maximal digit runs: they cannot start or end next to another digit
    // group, so a fragment of a longer number is never inspected on its own.
    [GeneratedRegex(
        @"(?<![\w+])(?<!\d[ .-])(?<plus>\+\s?)?\(?\d(?:[ ().-]{0,2}\d){6,14}(?!\w)(?![ .-]\d)",
        RegexOptions.CultureInvariant)]
    private static partial Regex PhoneCandidateRegex();

    [GeneratedRegex(
        @"(?<![\w+-])(?<!\d[ -])(?:\d[ -]?){12,18}\d(?!\w)(?![ -]\d)",
        RegexOptions.CultureInvariant)]
    private static partial Regex PaymentCardCandidateRegex();

    [GeneratedRegex(
        @"(?<![\w+-])(?<!\d[ .-])\d{2}[ .-]?\d{8}[ .-]?\d(?!\w)(?![ .-]\d)",
        RegexOptions.CultureInvariant)]
    private static partial Regex CuitCandidateRegex();

    [GeneratedRegex(
        @"(?<![\w+-])(?<!\d[ -])(?:\d[ -]?){21}\d(?!\w)(?![ -]\d)",
        RegexOptions.CultureInvariant)]
    private static partial Regex CbuCandidateRegex();

    [GeneratedRegex(
        @"(?<![\w.])\d{1,2}\.?\d{3}\.?\d{3}(?!\w)(?![.,]\d)",
        RegexOptions.CultureInvariant)]
    private static partial Regex DniCandidateRegex();

    [GeneratedRegex(
        @"\b(?:dni|d\.n\.i|documento|doc)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DniKeywordRegex();

    [GeneratedRegex(
        @"\b(?:tel|tel[eé]fono|cel|celular|m[oó]vil|whats?app|wsp|phone|mobile|fax|llam[aáe]\w*)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PhoneKeywordRegex();
}
