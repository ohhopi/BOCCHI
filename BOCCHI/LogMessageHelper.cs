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

    // Numeric placeholders are mapped positionally to the supplied group names.
    // Non-numeric macros (If/JaNoun/Sheet/etc.) become `.*?` so the pattern stays
    // language-agnostic. Pass group names in the order they appear in the message.
    public static string GetLogMessagePattern(uint id, params string[] numericGroupNames)
    {
        var seString = Svc.Data.GetExcelSheet<LogMessage>().GetRow(id).Text;
        var sb = new StringBuilder();
        var numericIndex = 0;

        foreach (var payload in seString)
        {
            if (payload.Type == ReadOnlySePayloadType.Text)
            {
                sb.Append(Regex.Escape(payload.ToString()));
                continue;
            }

            if (IsNumericMacro(payload.MacroCode))
            {
                if (numericIndex < numericGroupNames.Length)
                {
                    sb.Append($"(?<{numericGroupNames[numericIndex]}>\\d+)");
                }
                else
                {
                    sb.Append(@"(\d+)");
                }
                numericIndex++;
            }
            else
            {
                sb.Append(@".*?");
            }
        }

        return sb.ToString();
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
