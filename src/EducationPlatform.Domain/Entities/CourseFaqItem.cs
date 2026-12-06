namespace EducationPlatform.Domain.Entities;

/// <summary>A question and its Markdown answer in a course's FAQ (spec 012 User Story 4).</summary>
public sealed class CourseFaqItem
{
    public const int MaxQuestionLength = 300;
    public const int MaxAnswerLength = 4000;

    /// <summary>FR-010.</summary>
    public const int MaxItemsPerCourse = 100;

    private CourseFaqItem()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    public string Question { get; private set; } = string.Empty;

    /// <summary>Markdown, stored as written and rendered safely by the client.</summary>
    public string Answer { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CourseFaqItem Create(
        Guid id,
        Guid courseId,
        string question,
        string answer,
        int sortOrder,
        DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("The ID is required.", nameof(id));
        }

        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("The course is required.", nameof(courseId));
        }

        var item = new CourseFaqItem
        {
            Id = id,
            CourseId = courseId,
            CreatedAt = createdAt
        };

        item.SetText(question, answer);
        item.SetSortOrder(sortOrder);
        item.UpdatedAt = createdAt;

        return item;
    }

    public void Update(string question, string answer, DateTimeOffset updatedAt)
    {
        SetText(question, answer);
        UpdatedAt = updatedAt;
    }

    public void MoveTo(int sortOrder, DateTimeOffset updatedAt)
    {
        SetSortOrder(sortOrder);
        UpdatedAt = updatedAt;
    }

    private void SetText(string question, string answer)
    {
        Question = Required(question, MaxQuestionLength, nameof(question));
        Answer = Required(answer, MaxAnswerLength, nameof(answer));
    }

    private void SetSortOrder(int sortOrder)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sortOrder);
        SortOrder = sortOrder;
    }

    private static string Required(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"The value must be at most {maxLength} characters.", name);
        }

        return trimmed;
    }
}
