#pragma warning disable CS1591
namespace LearningPortal.Shared.AiTutor;

public sealed record AiTutorMessage(string Role, string Content);
public sealed record AskAiTutorRequest(
    Guid CourseId,
    string Question,
    IReadOnlyList<AiTutorMessage> History);
public sealed record AiTutorResponse(string Answer, string AnswerHtml, string Model);
