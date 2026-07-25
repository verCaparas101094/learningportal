#pragma warning disable CS1591
using System.Net.Http.Json;
using LearningPortal.Application.Abstractions.AiTutor;
using Microsoft.Extensions.Options;

namespace LearningPortal.Infrastructure.AiTutor;

public sealed class OllamaTutorCompletionService(
    HttpClient http,
    IOptions<OllamaOptions> options) : IAiTutorCompletionService
{
    public async Task<(string Answer, string Model)> CompleteAsync(
        string systemPrompt,
        string question,
        IReadOnlyList<(string Role, string Content)> history,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var messages = new List<object> { new { role = "system", content = systemPrompt } };
        messages.AddRange(history.TakeLast(12).Select(x => (object)new { role = x.Role, content = x.Content }));
        messages.Add(new { role = "user", content = question });
        using var response = await http.PostAsJsonAsync("api/chat",
            new { model = settings.Model, messages, stream = false }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var value = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken)
            ?? throw new HttpRequestException("Ollama returned an empty response.");
        if (string.IsNullOrWhiteSpace(value.Message?.Content))
            throw new HttpRequestException("Ollama returned an empty answer.");
        return (value.Message.Content.Trim(), value.Model ?? settings.Model);
    }

    private sealed record OllamaChatResponse(string? Model, OllamaMessage? Message);
    private sealed record OllamaMessage(string? Role, string Content);
}
