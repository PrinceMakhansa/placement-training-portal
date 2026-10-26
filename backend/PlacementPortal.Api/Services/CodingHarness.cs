using System.Text.RegularExpressions;

namespace PlacementPortal.Api.Services;

public static class CodingHarness
{
    private static readonly Regex PythonFunction = new(
        @"(?m)^[ \t]*(?:async\s+)?def\s+([A-Za-z_]\w*)\s*\(",
        RegexOptions.Compiled);

    private static readonly Regex JsFunction = new(
        @"(?m)^[ \t]*(?:async\s+)?function\s+([A-Za-z_$][\w$]*)\s*\(",
        RegexOptions.Compiled);

    private static readonly Regex JsArrowFunction = new(
        @"(?m)^[ \t]*(?:const|let|var)\s+([A-Za-z_$][\w$]*)\s*=\s*(?:async\s*)?(?:\([^)]*\)|[A-Za-z_$][\w$]*)\s*=>",
        RegexOptions.Compiled);

    public static string Wrap(string language, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return code;
        }

        var normalized = NormalizeLanguage(language);

        if (normalized == "python")
        {
            var match = PythonFunction.Match(code);
            if (match.Success && !HasPythonEntryPoint(code))
            {
                return WrapPython(code, match.Groups[1].Value);
            }
        }

        if (normalized == "javascript")
        {
            var match = JsFunction.Match(code);
            if (!match.Success)
            {
                match = JsArrowFunction.Match(code);
            }

            if (match.Success && !HasJavaScriptEntryPoint(code))
            {
                return WrapJavaScript(code, match.Groups[1].Value);
            }
        }

        return code;
    }

    private static bool HasPythonEntryPoint(string code)
    {
        return code.Contains("__main__", StringComparison.Ordinal) ||
               code.Contains("sys.stdin", StringComparison.Ordinal) ||
               code.Contains("input(", StringComparison.Ordinal);
    }

    private static bool HasJavaScriptEntryPoint(string code)
    {
        return code.Contains("readFileSync", StringComparison.Ordinal) ||
               code.Contains("process.stdin", StringComparison.Ordinal) ||
               code.Contains("require('fs')", StringComparison.Ordinal) ||
               code.Contains("require(\"fs\")", StringComparison.Ordinal);
    }

    private static string WrapPython(string code, string functionName)
    {
        return code.TrimEnd() + "\n\n" +
            "import sys as __pp_sys\n" +
            "import json as __pp_json\n\n" +
            "def __pp_run():\n" +
            "    __pp_raw = __pp_sys.stdin.read()\n" +
            "    try:\n" +
            "        __pp_data = __pp_json.loads(__pp_raw)\n" +
            "    except Exception:\n" +
            "        __pp_data = __pp_raw\n" +
            "    if isinstance(__pp_data, dict):\n" +
            $"        __pp_result = {functionName}(**__pp_data)\n" +
            "    else:\n" +
            $"        __pp_result = {functionName}(__pp_data)\n" +
            "    __pp_sys.stdout.write(__pp_json.dumps(__pp_result, ensure_ascii=False))\n\n" +
            "if __name__ == \"__main__\":\n" +
            "    __pp_run()\n";
    }

    private static string WrapJavaScript(string code, string functionName)
    {
        return code.TrimEnd() + "\n\n" +
            "(function () {\n" +
            "  const __pp_raw = require('fs').readFileSync(0, 'utf-8');\n" +
            "  let __pp_data;\n" +
            "  try { __pp_data = JSON.parse(__pp_raw); } catch { __pp_data = __pp_raw; }\n" +
            "  const __pp_args = (__pp_data !== null && typeof __pp_data === 'object' && !Array.isArray(__pp_data))\n" +
            "    ? Object.values(__pp_data)\n" +
            "    : [__pp_data];\n" +
            $"  const __pp_result = {functionName}(...__pp_args);\n" +
            "  const __pp_out = JSON.stringify(__pp_result);\n" +
            "  process.stdout.write(__pp_out === undefined ? 'null' : __pp_out);\n" +
            "})();\n";
    }

    private static string NormalizeLanguage(string language)
    {
        var lower = (language ?? string.Empty).Trim().ToLowerInvariant();

        return lower switch
        {
            "py" => "python",
            "js" => "javascript",
            _ => lower
        };
    }
}
