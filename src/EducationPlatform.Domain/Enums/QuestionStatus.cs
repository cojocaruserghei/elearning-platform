namespace EducationPlatform.Domain.Enums;

/// <summary>Where a student's question stands (029 data-model.md "QuestionStatus"). Stored as int.</summary>
public enum QuestionStatus
{
    /// <summary>The student wrote last and waits for the teacher.</summary>
    Waiting = 1,

    /// <summary>The teacher wrote last.</summary>
    Answered = 2,

    /// <summary>The student or the teacher marked it resolved; a new message opens it again.</summary>
    Resolved = 3
}
