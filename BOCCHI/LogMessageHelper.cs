using System.Text;
using System.Text.RegularExpressions;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;
using Lumina.Text.Payloads;
using Lumina.Text.ReadOnly;

namespace BOCCHI;

public static class LogMessageHelper
{
    public static string GetLogMessageRaw(uint id)
    {
        return Svc.Data.GetExcelSheet<LogMessage>().GetRow(id).Text.ToString();
    }

    // Numeric placeholders are mapped by the lnumN parameter index the macro
    // references, not by stream position — so a translation that reorders the
    // placeholders for grammar (e.g. "<Num(lnum2)> bronze and <Num(lnum1)> silver")
    // still binds each group to the correct argument. `numericGroupNames[i]` maps
    // to `lnum(i+1)`. Macros whose value isn't a parameter ref, or whose index is
    // out of range, fall back to an unnamed `(\d+)`. Non-numeric macros become `.*?`.
    public static string GetLogMessagePattern(uint id, params string[] numericGroupNames)
    {
        var seString = Svc.Data.GetExcelSheet<LogMessage>().GetRow(id).Text;
        var sb = new StringBuilder();

        foreach (var payload in seString)
        {
            if (payload.Type == ReadOnlySePayloadType.Text)
            {
                sb.Append(Regex.Escape(payload.ToString()));
                continue;
            }

            if (IsNumericMacro(payload.MacroCode))
            {
                var paramIndex = TryGetParameterIndex(payload);
                if (paramIndex is { } idx && idx >= 1 && idx <= numericGroupNames.Length)
                {
                    sb.Append($"(?<{numericGroupNames[idx - 1]}>\\d+)");
                }
                else
                {
                    sb.Append(@"(\d+)");
                }
            }
            else
            {
                sb.Append(@".*?");
            }
        }

        return sb.ToString();
    }

    // Numeric macros (Num/Digit/Hex/Byte/Float/Ordinal) carry their value as the
    // first child expression. For a placeholder like `<Num(lnum1)>` that expression
    // is a parameter reference whose operand is the constant index. Returns null
    // if the value is a literal or the structure isn't a recognised param ref.
    private static uint? TryGetParameterIndex(ReadOnlySePayload payload)
    {
        foreach (var expr in payload)
        {
            if (expr.TryGetParameterExpression(out _, out var operand) && operand.TryGetUInt(out var index))
            {
                return index;
            }

            return null;
        }

        return null;
    }

    private static bool IsNumericMacro(MacroCode code)
    {
        return code is MacroCode.Num
            or MacroCode.Hex
            or MacroCode.Byte
            or MacroCode.Float
            or MacroCode.Digit
            or MacroCode.Ordinal;
    }
}
