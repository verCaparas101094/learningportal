#pragma warning disable CS1591
using FluentValidation;
using LearningPortal.Application.Abstractions.AiTutor;
using LearningPortal.Application.Abstractions.Identity;
using LearningPortal.Application.Abstractions.Messaging;
using LearningPortal.Application.Abstractions.Lessons;
using LearningPortal.Domain.Enrollments;
using LearningPortal.Domain.Repositories;
using LearningPortal.Shared.AiTutor;
using LearningPortal.Shared.Results;

namespace LearningPortal.Application.AiTutor;

public sealed record AskAiTutorCommand(AskAiTutorRequest Request) : ICommand<Result<AiTutorResponse>>;

public sealed class AskAiTutorCommandValidator : AbstractValidator<AskAiTutorCommand>
{
    public AskAiTutorCommandValidator()
    {
        RuleFor(x => x.Request.CourseId).NotEmpty();
        RuleFor(x => x.Request.Question).NotEmpty().MaximumLength(2_000);
        RuleFor(x => x.Request.History).NotNull().Must(x => x.Count <= 20);
        RuleForEach(x => x.Request.History).ChildRules(message =>
        {
            message.RuleFor(x => x.Role).Must(x => x is "user" or "assistant");
            message.RuleFor(x => x.Content).NotEmpty().MaximumLength(4_000);
        });
    }
}

public sealed class AskAiTutorCommandHandler(
    ICourseRepository courses,
    ILessonRepository lessons,
    IEnrollmentRepository enrollments,
    ICurrentUserService user,
    IAiTutorCompletionService completion,
    IMarkdownRenderer markdown)
    : ICommandHandler<AskAiTutorCommand, Result<AiTutorResponse>>
{
    public async Task<Result<AiTutorResponse>> HandleAsync(
        AskAiTutorCommand command, CancellationToken ct = default)
    {
        if (!user.IsAuthenticated || user.UserId is not Guid studentId)
            return Result<AiTutorResponse>.Failure(Errors.Authentication.Unauthorized());
        var enrollment = await enrollments.GetByCourseAndStudentAsync(
            command.Request.CourseId, studentId, ct);
        if (enrollment is null || enrollment.Status == EnrollmentStatus.Withdrawn)
            return Result<AiTutorResponse>.Failure(Errors.Authorization.Forbidden());
        var course = await courses.GetByIdReadOnlyAsync(command.Request.CourseId, ct);
        if (course is null)
            return Result<AiTutorResponse>.Failure(Errors.CourseManagement.NotFound(command.Request.CourseId));
        var material = await lessons.GetPublishedByCourseAsync(course.Id, ct);
        var lessonContext = material.Count == 0
            ? "No published lesson material is available."
            : string.Join("\n\n", material.OrderBy(x => x.Order).Select(x =>
                $"Lesson {x.Order}: {x.Title}\nDescription: {x.Description}\n" +
                (string.IsNullOrWhiteSpace(x.MarkdownContent)
                    ? $"Material type: {x.LessonType}"
                    : $"Material:\n{x.MarkdownContent[..Math.Min(x.MarkdownContent.Length, 8_000)]}")));
        var system = $"""
            You are the private course tutor for ERNI LearningPortal.
            Answer using only the supplied course information and lesson materials.
            If the materials do not contain the answer, say that clearly and recommend which lesson to review.
            Never invent course requirements, answers, policies, or completion status.
            Use concise, learner-friendly explanations and practical examples grounded in the material.

            COURSE
            Title: {course.Title}
            Category: {course.Category}
            Description: {course.Description}

            COURSE MATERIALS
            {lessonContext}
            """;
        try
        {
            var result = await completion.CompleteAsync(system, command.Request.Question,
                command.Request.History.Select(x => (x.Role, x.Content)).ToArray(), ct);
            return Result<AiTutorResponse>.Success(new(result.Answer, markdown.Render(result.Answer), result.Model));
        }
        catch (HttpRequestException)
        {
            const string answer = """
                ## Ollama is not available

                The AI Tutor could not connect to the Ollama service.

                **For a local installation**

                1. Install Ollama on the device running the LearningPortal API.
                2. Run `ollama pull llama3.2:3b`.
                3. Run `ollama serve`.
                4. Try your question again.

                **For an Azure deployment**

                Your administrator must host Ollama as a private server service and configure the portal's `Ollama:BaseUrl`. Individual learners do not need to install it.
                """;
            return Result<AiTutorResponse>.Success(new(answer, markdown.Render(answer), "Unavailable"));
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            const string answer = """
                ## The tutor is taking longer than expected

                Ollama did not answer within the configured time limit. The model may still be loading. Wait a moment and try again.
                """;
            return Result<AiTutorResponse>.Success(new(answer, markdown.Render(answer), "Timeout"));
        }
    }
}
