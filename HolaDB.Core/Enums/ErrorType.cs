namespace HolaDB.Core.Enums;

public enum ErrorType
{
    None = 0,
    NotSupportedTokenType = 1,
    EmptyCommand = 2,
    UnsuccessfulParsing = 3,
    InsufficientBufferLength = 4,
    NullString = 5,
    UnsuccessfulBinaryReading = 6,
    NegativeStringLength = 7,
    UnknownEncodedCharacters = 8,
}
