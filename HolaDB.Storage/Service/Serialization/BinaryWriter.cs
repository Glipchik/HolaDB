using HolaDB.Core.Models.Result;
using System.Buffers.Binary;
using System.Text;

namespace HolaDB.Storage.Service.Serialization;

public ref struct BinaryWriter
{
    private readonly Span<byte> _buffer;
    private int _position;

    public BinaryWriter(Span<byte> buffer)
    {
        _buffer = buffer;
        _position = 0;
    }

    public readonly int Position => _position;

    public readonly int Remaining => _buffer.Length - _position;

    public Result WriteInt16(short value)
    {
        var result = EnsureCapacity(sizeof(short));
        if (!result.IsSuccess)
            return result;

        BinaryPrimitives.WriteInt16LittleEndian(_buffer.Slice(_position), value);

        _position += sizeof(short);

        return result;
    }

    public Result WriteInt32(int value)
    {
        var result = EnsureCapacity(sizeof(int));
        if (!result.IsSuccess)
            return result;

        BinaryPrimitives.WriteInt32LittleEndian(_buffer.Slice(_position), value);

        _position += sizeof(int);

        return result;
    }

    public Result WriteInt64(long value)
    {
        var result = EnsureCapacity(sizeof(long));
        if (!result.IsSuccess)
            return result;

        BinaryPrimitives.WriteInt64LittleEndian(_buffer.Slice(_position), value);

        _position += sizeof(long);

        return result;
    }

    public Result WriteBytes(ReadOnlySpan<byte> value)
    {
        var result = EnsureCapacity(value.Length);
        if (!result.IsSuccess)
            return result;

        value.CopyTo(_buffer.Slice(_position));
        _position += value.Length;

        return result;
    }

    public Result WriteString(string value)
    {
        if (value is null)
            return Result.Failure(Errors.NullString);

        var byteCount = Encoding.UTF8.GetByteCount(value);
        var result = EnsureCapacity(sizeof(int) + byteCount);
        if (!result.IsSuccess)
            return result;

        BinaryPrimitives.WriteInt32LittleEndian(_buffer.Slice(_position), byteCount);

        Encoding.UTF8.GetBytes(value.AsSpan(), _buffer.Slice(_position + sizeof(int), byteCount));

        _position += sizeof(int) + byteCount;

        return result;
    }

    private Result EnsureCapacity(int requiredLength)
    {
        if (requiredLength < 0 || requiredLength > Remaining)
            return Result.Failure(Errors.InsufficientBufferLength);

        return Result.Success();
    }
}
