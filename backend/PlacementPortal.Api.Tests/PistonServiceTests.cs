using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class PistonServiceTests
{
    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public MockHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _handler(request, cancellationToken);
        }
    }

    private static (IPistonService service, MockHttpMessageHandler handler) CreateService(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handlerFunc)
    {
        var handler = new MockHttpMessageHandler(handlerFunc);
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://emkc.org/api/v2/piston/")
        };
        var logger = NullLogger<PistonService>.Instance;
        var service = new PistonService(httpClient, logger);
        return (service, handler);
    }

    [Fact]
    public async Task ExecuteCodeAsync_SuccessfulExecution_ReturnsSuccessWithStdout()
    {
        // Arrange
        var responsePayload = new PistonExecuteResponse(
            Language: "python",
            Version: "3.10.0",
            Compile: null,
            Run: new PistonRunStage(
                Stdout: "Hello World\n",
                Stderr: "",
                Output: "Hello World\n",
                Code: 0,
                Signal: null
            ),
            Message: null
        );

        var (service, _) = CreateService((req, ct) =>
        {
            Assert.Equal(HttpMethod.Post, req.Method);
            Assert.Equal("https://emkc.org/api/v2/piston/execute", req.RequestUri?.ToString());
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(responsePayload)
            };
            return Task.FromResult(response);
        });

        // Act
        var result = await service.ExecuteCodeAsync("python", "print('Hello World')", "");

        // Assert
        Assert.True(result.Success);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal("Hello World\n", result.Stdout);
        Assert.Equal("", result.Stderr);
        Assert.Null(result.CompileError);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task ExecuteCodeAsync_CompileError_ReturnsFailureWithCompileError()
    {
        // Arrange
        var responsePayload = new PistonExecuteResponse(
            Language: "c++",
            Version: "10.2.0",
            Compile: new PistonCompileStage(
                Stdout: "",
                Stderr: "/tmp/code.cpp: In function 'int main()': error: expected ';' before 'return'",
                Output: "/tmp/code.cpp: In function 'int main()': error: expected ';' before 'return'",
                Code: 1,
                Signal: null
            ),
            Run: null,
            Message: null
        );

        var (service, _) = CreateService((req, ct) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(responsePayload)
            };
            return Task.FromResult(response);
        });

        // Act
        var result = await service.ExecuteCodeAsync("cpp", "int main() { return 0 }", "");

        // Assert
        Assert.False(result.Success);
        Assert.Equal(1, result.ExitCode);
        Assert.NotNull(result.CompileError);
        Assert.Contains("expected ';'", result.CompileError);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task ExecuteCodeAsync_RuntimeError_ReturnsFailureWithStderrAndExitCode()
    {
        // Arrange
        var responsePayload = new PistonExecuteResponse(
            Language: "python",
            Version: "3.10.0",
            Compile: null,
            Run: new PistonRunStage(
                Stdout: "",
                Stderr: "ZeroDivisionError: division by zero",
                Output: "ZeroDivisionError: division by zero",
                Code: 1,
                Signal: null
            ),
            Message: null
        );

        var (service, _) = CreateService((req, ct) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(responsePayload)
            };
            return Task.FromResult(response);
        });

        // Act
        var result = await service.ExecuteCodeAsync("python", "print(1/0)", "");

        // Assert
        Assert.False(result.Success);
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("ZeroDivisionError", result.Stderr);
        Assert.Null(result.CompileError);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task ExecuteCodeAsync_WhenHandlerThrowsTaskCanceledException_ReturnsTimedOut()
    {
        // Arrange
        var (service, _) = CreateService((req, ct) =>
        {
            throw new TaskCanceledException("Operation was canceled");
        });

        // Act
        var result = await service.ExecuteCodeAsync("python", "while True: pass", "");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ExitCode);
        Assert.Equal("", result.Stdout);
        Assert.Contains("timed out", result.Stderr, StringComparison.OrdinalIgnoreCase);
        Assert.Null(result.CompileError);
        Assert.True(result.TimedOut);
    }

    [Fact]
    public async Task ExecuteCodeAsync_WhenHttpFails_ReturnsFailureWithoutException()
    {
        // Arrange
        var (service, _) = CreateService((req, ct) =>
        {
            throw new HttpRequestException("Network failure");
        });

        // Act
        var result = await service.ExecuteCodeAsync("python", "print('test')", "");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ExitCode);
        Assert.Equal("", result.Stdout);
        Assert.Equal("Failed to communicate with execution sandbox", result.Stderr);
        Assert.Null(result.CompileError);
        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task ExecuteCodeAsync_WhenPistonReturnsHttp500_ReturnsFailureWithoutException()
    {
        // Arrange
        var (service, _) = CreateService((req, ct) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("Server Error")
            };
            return Task.FromResult(response);
        });

        // Act
        var result = await service.ExecuteCodeAsync("python", "print('test')", "");

        // Assert
        Assert.False(result.Success);
        Assert.Null(result.ExitCode);
        Assert.Equal("Failed to communicate with execution sandbox", result.Stderr);
        Assert.False(result.TimedOut);
    }

    [Theory]
    [InlineData("python", "python")]
    [InlineData("py", "python")]
    [InlineData("PYTHON", "python")]
    [InlineData("javascript", "javascript")]
    [InlineData("js", "javascript")]
    [InlineData("cpp", "c++")]
    [InlineData("c++", "c++")]
    [InlineData("java", "java")]
    [InlineData("JAVA", "java")]
    [InlineData("rust", "rust")]
    public async Task ExecuteCodeAsync_NormalizesLanguageAliases(string inputLanguage, string expectedLanguage)
    {
        // Arrange
        string? capturedLanguage = null;
        string? capturedVersion = null;

        var (service, _) = CreateService(async (req, ct) =>
        {
            var requestBody = await req.Content!.ReadFromJsonAsync<PistonExecuteRequest>(cancellationToken: ct);
            capturedLanguage = requestBody?.Language;
            capturedVersion = requestBody?.Version;

            var responsePayload = new PistonExecuteResponse(
                Language: capturedLanguage,
                Version: "1.0.0",
                Compile: null,
                Run: new PistonRunStage("", "", "", 0, null),
                Message: null
            );

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(responsePayload)
            };
        });

        // Act
        var result = await service.ExecuteCodeAsync(inputLanguage, "code", "input");

        // Assert
        Assert.True(result.Success);
        Assert.Equal(expectedLanguage, capturedLanguage);
        Assert.Equal("*", capturedVersion);
    }

    [Fact]
    public async Task ExecuteCodeAsync_SendsPistonWireFormatForTimeoutAndFileName()
    {
        // Arrange
        string? rawBody = null;

        var (service, _) = CreateService(async (req, ct) =>
        {
            rawBody = await req.Content!.ReadAsStringAsync(ct);

            var responsePayload = new PistonExecuteResponse(
                Language: "python",
                Version: "3.14",
                Compile: null,
                Run: new PistonRunStage("42\n", "", "42\n", 0, null),
                Message: null
            );

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(responsePayload)
            };
        });

        // Act
        await service.ExecuteCodeAsync("python", "print(42)", "");

        // Assert
        using var document = JsonDocument.Parse(rawBody!);
        var root = document.RootElement;
        Assert.True(root.TryGetProperty("run_timeout", out var runTimeout));
        Assert.Equal(5000, runTimeout.GetInt32());
        Assert.Equal("main.py", root.GetProperty("files")[0].GetProperty("name").GetString());
    }
}
