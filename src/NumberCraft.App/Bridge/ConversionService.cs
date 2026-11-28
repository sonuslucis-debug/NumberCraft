using System.Globalization;
using NumberCraft.Core;

namespace NumberCraft.App.Bridge;

/// <summary>Turns a request from the UI into a full set of converted values.</summary>
public static class ConversionService
{
    public static ConversionResponse Handle(ConversionRequest request)
    {
        var options = new FormatOptions(
            UpperCase: request.Upper,
            IncludePrefix: request.Prefix,
            Group: request.Group);

        var outcome = NumberParser.Parse(request.Text, request.Radix);

        if (outcome.IsEmpty)
        {
            return new ConversionResponse
            {
                Id = request.Id,
                Ok = true,
                Empty = true
            };
        }

        if (!outcome.IsValid)
        {
            return new ConversionResponse
            {
                Id = request.Id,
                Ok = false,
                Error = outcome.Error,
                ErrorPosition = outcome.ErrorPosition
            };
        }

        var radices = new SortedSet<int>(Bases.Primary);
        foreach (var radix in Bases.Extended)
        {
            radices.Add(radix);
        }

        if (request.CustomRadix is >= Bases.MinRadix and <= Bases.MaxRadix)
        {
            radices.Add(request.CustomRadix);
        }

        var values = new Dictionary<string, string>(radices.Count, StringComparer.Ordinal);

        foreach (var radix in radices)
        {
            values[radix.ToString(CultureInfo.InvariantCulture)] =
                NumberFormatter.Format(outcome.Value, radix, options);
        }

        return new ConversionResponse
        {
            Id = request.Id,
            Ok = true,
            Values = values,
            Analysis = NumberAnalyzer.Analyze(outcome.Value)
        };
    }
}
