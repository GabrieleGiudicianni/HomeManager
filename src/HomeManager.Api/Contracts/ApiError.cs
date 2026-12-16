namespace HomeManager.Api.Contracts;

/// <summary>
/// Error payload returned by the API. <see cref="Code"/> is a stable,
/// language-neutral identifier that clients translate; <see cref="Message"/>
/// is the English fallback for clients that do not know the code.
/// </summary>
public sealed record ApiError(string Code, string Message);

/// <summary>
/// Error payload for validation failures, which can report several problems at once.
/// </summary>
public sealed record ApiValidationError(string Code, string Message, IReadOnlyList<ApiError> Errors);
