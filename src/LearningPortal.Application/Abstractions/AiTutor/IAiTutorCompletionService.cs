#pragma warning disable CS1591
namespace LearningPortal.Application.Abstractions.AiTutor;

public interface IAiTutorCompletionService
{
    Task<(string Answer, string Model)> CompleteAsync(
        string systemPrompt,
        string question,
        IReadOnlyList<(string Role, string Content)> history,
        CancellationToken cancellationToken = default);
}
