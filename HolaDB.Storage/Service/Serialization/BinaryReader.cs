using HolaDB.Core.Models.Result;
using System.Buffers.Binary;
using System.Text;

namespace HolaDB.Storage.Service.Serialization;

public ref struct BinaryReader
{
    private readonly ReadOnlySpan<byte> _buffer;
    private int _position;
    private static readonly UTF8Encoding Utf8 =
        new(false, true);

    public BinaryReader(ReadOnlySpan<byte> buffer)
    {
        _buffer = buffer;
        _position = 0;
    }

    public readonly int Position => _position;

    public readonly int Remaining => _buffer.Length - _position;

    public ValueResult<short> ReadInt16()
    {
        var result = BinaryPrimitives.TryReadInt16LittleEndian(_buffer.Slice(_position), out short value);

        if (!result)
            return ValueResult<short>.Failure(Errors.UnsuccessfulBinaryReading);

        _position += 2;


        return ValueResult<short>.Success(value);
    }

    public ValueResult<int> ReadInt32()
    {
        var result = BinaryPrimitives.TryReadInt32LittleEndian(_buffer.Slice(_position), out int value);

        if (!result)
            return ValueResult<int>.Failure(Errors.UnsuccessfulBinaryReading);

        _position += 4;

        return ValueResult<int>.Success(value);
    }

    public ValueResult<long> ReadInt64()
    {
        var result = BinaryPrimitives.TryReadInt64LittleEndian(_buffer.Slice(_position), out long value);

        if (!result)
            return ValueResult<long>.Failure(Errors.UnsuccessfulBinaryReading);

        _position += 8;

        return ValueResult<long>.Success(value);
    }

    public Result TryReadBytes(int length, out ReadOnlySpan<byte> value)
    {
        value = default;
        var result = EnsureCapacity(length);
        
        if (!result)
            return Result.Failure(Errors.InsufficientBufferLength);

        value = _buffer.Slice(_position, length);
        _position += length;

        return Result.Success();
    }

    public ValueResult<string> ReadString()
    {
        var byteCountCapacityValidationResult = EnsureCapacity(sizeof(int));

        if (!byteCountCapacityValidationResult)
            return ValueResult<string>.Failure(Errors.InsufficientBufferLength);

        var byteCountReadingResult = BinaryPrimitives.TryReadInt32LittleEndian(_buffer.Slice(_position), out int byteCountValue);

        if (!byteCountReadingResult)
            return ValueResult<string>.Failure(Errors.UnsuccessfulBinaryReading);

        if (byteCountValue < 0)
            return ValueResult<string>.Failure(Errors.NegativeStringLength);

        var fullCapacityValidationResult = EnsureCapacity(sizeof(int) + byteCountValue);

        if (!fullCapacityValidationResult)
            return ValueResult<string>.Failure(Errors.InsufficientBufferLength);

        try
        {
            var value = Utf8.GetString(
                _buffer.Slice(_position + sizeof(int), byteCountValue));

            _position += sizeof(int) + byteCountValue;

            return ValueResult<string>.Success(value);
        }
        catch (DecoderFallbackException)
        {
            return ValueResult<string>.Failure(Errors.UnknownEncodedCharacters);
        }
        catch
        {
            return ValueResult<string>.Failure(Errors.UnsuccessfulBinaryReading);
        }
    }

    private readonly bool EnsureCapacity(int requiredLength)
    {
        return requiredLength >= 0 && requiredLength <= Remaining;
    }
}
