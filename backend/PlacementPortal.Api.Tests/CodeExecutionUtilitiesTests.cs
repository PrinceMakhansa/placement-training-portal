using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class CodingHarnessTests
{
    [Fact]
    public void Wrap_PythonFunction_AppendsJsonRunner()
    {
        var code = "def max_sub_array(nums: list[int]) -> int:\n    return max(nums)";

        var wrapped = CodingHarness.Wrap("python", code);

        Assert.Contains("def max_sub_array", wrapped);
        Assert.Contains("__pp_json.loads", wrapped);
        Assert.Contains("__pp_result = max_sub_array(__pp_data)", wrapped);
        Assert.Contains("if __name__ == \"__main__\"", wrapped);
    }

    [Fact]
    public void Wrap_PythonFunctionWithDictInput_SpreadsKeywordArguments()
    {
        var code = "def two_sum(nums, target):\n    return [nums[0], target]";

        var wrapped = CodingHarness.Wrap("python", code);

        Assert.Contains("__pp_result = two_sum(**__pp_data)", wrapped);
    }

    [Fact]
    public void Wrap_PythonFullProgram_LeavesCodeUntouched()
    {
        var code = "import sys\nprint(sys.stdin.read().upper())";

        var wrapped = CodingHarness.Wrap("python", code);

        Assert.Equal(code, wrapped);
    }

    [Fact]
    public void Wrap_JavaScriptFunction_AppendsJsonRunner()
    {
        var code = "function twoSum(nums, target) {\n  return [0, 1];\n}";

        var wrapped = CodingHarness.Wrap("javascript", code);

        Assert.Contains("function twoSum", wrapped);
        Assert.Contains("JSON.parse(__pp_raw)", wrapped);
        Assert.Contains("twoSum(...__pp_args)", wrapped);
    }

    [Fact]
    public void Wrap_JavaScriptFullProgram_LeavesCodeUntouched()
    {
        var code = "const fs = require('fs');\nconsole.log(fs.readFileSync(0, 'utf-8'));";

        var wrapped = CodingHarness.Wrap("javascript", code);

        Assert.Equal(code, wrapped);
    }

    [Fact]
    public void Wrap_CppCode_LeavesCodeUntouched()
    {
        var code = "int main() { return 0; }";

        var wrapped = CodingHarness.Wrap("cpp", code);

        Assert.Equal(code, wrapped);
    }
}

public class OutputComparerTests
{
    [Theory]
    [InlineData("6", "6")]
    [InlineData("[0,1]", "[0, 1]")]
    [InlineData("true", "true")]
    [InlineData("\"olleh\"", "\"olleh\"")]
    [InlineData("[\"1\",\"2\",\"Fizz\"]", "[\"1\", \"2\", \"Fizz\"]")]
    public void Matches_EquivalentOutputs_ReturnsTrue(string actual, string expected)
    {
        Assert.True(OutputComparer.Matches(actual, expected));
    }

    [Theory]
    [InlineData("6", "7")]
    [InlineData("[0, 1]", "[1, 0]")]
    [InlineData("not json", "[0, 1]")]
    [InlineData("", "6")]
    public void Matches_DifferentOutputs_ReturnsFalse(string actual, string expected)
    {
        Assert.False(OutputComparer.Matches(actual, expected));
    }
}

public class WandboxServiceTests
{
    private sealed class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public MockHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return _handler(request);
        }
    }

    private static (WandboxService Service, string? Body) CreateService(
        string responseJson,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        string? body = null;
        var handler = new MockHttpMessageHandler(async request =>
        {
            body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseJson)
            };
        });

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://wandbox.org/api/")
        };

        return (new WandboxService(httpClient, NullLogger<WandboxService>.Instance), body);
    }

    [Fact]
    public async Task ExecuteCodeAsync_SuccessfulRun_ReturnsStdout()
    {
        const string response = """
            {
              "status": "0",
              "signal": "",
              "compiler_output": "",
              "compiler_error": "",
              "compiler_message": "",
              "program_output": "6\n",
              "program_error": "",
              "program_message": "6\n"
            }
            """;

        var (service, _) = CreateService(response);

        var result = await service.ExecuteCodeAsync("python", "print(6)", "[]");

        Assert.True(result.Success);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal("6\n", result.Stdout);
        Assert.Null(result.CompileError);
    }

    [Fact]
    public async Task ExecuteCodeAsync_SendsCompilerCodeAndStdin()
    {
        var captured = string.Empty;
        var handler = new MockHttpMessageHandler(async request =>
        {
            captured = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"status":"0","signal":"","program_output":"1","program_error":""}""")
            };
        });

        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://wandbox.org/api/") };
        var service = new WandboxService(httpClient, NullLogger<WandboxService>.Instance);

        await service.ExecuteCodeAsync("python", "print(1)", "[1]");

        Assert.Contains("\"compiler\":\"cpython-3.14.0\"", captured);
        Assert.Contains("\"code\":\"print(1)\"", captured);
        Assert.Contains("\"stdin\":\"[1]\"", captured);
    }

    [Fact]
    public async Task ExecuteCodeAsync_CompileError_ReturnsCompileError()
    {
        const string response = """
            {
              "status": "1",
              "signal": "",
              "compiler_output": "syntax error",
              "compiler_error": "syntax error",
              "program_output": "",
              "program_error": ""
            }
            """;

        var (service, _) = CreateService(response);

        var result = await service.ExecuteCodeAsync("python", "def broken(", "");

        Assert.False(result.Success);
        Assert.Equal("syntax error", result.CompileError);
    }

    [Fact]
    public async Task ExecuteCodeAsync_UnsupportedLanguage_ReturnsFailure()
    {
        var (service, _) = CreateService("{}");

        var result = await service.ExecuteCodeAsync("csharp", "Console.WriteLine(1);", "");

        Assert.False(result.Success);
        Assert.Contains("not supported", result.Stderr);
    }

    [Fact]
    public async Task ExecuteCodeAsync_HttpError_ReturnsSandboxFailure()
    {
        var (service, _) = CreateService("{}", HttpStatusCode.InternalServerError);

        var result = await service.ExecuteCodeAsync("python", "print(1)", "");

        Assert.False(result.Success);
        Assert.Equal("Failed to communicate with execution sandbox", result.Stderr);
    }
}
