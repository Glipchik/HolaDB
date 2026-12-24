using HolaDB.Core.Enums;

namespace HolaDB.Core.Models.Result;

public record ValueResult<T> : Result
{
    public T? Value { get; set; }

    protected ValueResult(bool isSuccess, T? value, Error? error) : base(isSuccess, error)
    {
        Value = value;
    }

    public static ValueResult<T> Success(T value) => new(true, value, null);
    public static new ValueResult<T> Failure(Error error) => new(false, default, error ?? throw new ArgumentNullException(nameof(error)));
}

public record Result
{
    public bool IsSuccess { get; set; }
    public Error? Error { get; set; }

    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error ?? throw new ArgumentNullException(nameof(error)));

    public static implicit operator Result(Error error) => Failure(error);
}

public record Error(ErrorType ErrorType, string Message);

public sealed record ParseError(string Message, int Position, int Length, TokenType? ExpectedType, TokenType ActualType) : Error(ErrorType.UnsuccessfulParsing, Message);


public static class Errors
{
    public static Error NotSupportedTokenType { get; } = new(ErrorType.NotSupportedTokenType, "Not supported token type in the sequence");
    public static Error EmptyCommand { get; } = new(ErrorType.EmptyCommand, "The HSQL command is empty");
    public static Error InsufficientBufferLength { get; } = new(ErrorType.InsufficientBufferLength, "The buffer length is insufficient");
    public static Error NullString { get; } = new(ErrorType.NullString, "Writing null string is not yet supported");
    public static Error UnsuccessfulBinaryReading { get; } = new(ErrorType.UnsuccessfulBinaryReading, "Specified value type could not be read from the buffer");
    public static Error NegativeStringLength { get; } = new(ErrorType.NegativeStringLength, "String length cannot be negative");
    public static Error UnknownEncodedCharacters { get; } = new(ErrorType.UnknownEncodedCharacters, "One or more encoded characters are unknown");

    public static Error GetUnexpectedTokenTypeParseError(int Position, int Length, TokenType? ExpectedType, TokenType ActualType) =>
        new ParseError("Unexpected token was found", Position, Length, ExpectedType, ActualType);
}