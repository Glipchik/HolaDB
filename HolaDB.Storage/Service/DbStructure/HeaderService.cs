using HolaDB.Core.Enums;
using HolaDB.Core.Models.Result;
using HolaDB.Storage.Constants;
using HolaDB.Storage.Models.DbStructure;
using System.Text;

namespace HolaDB.Storage.Service.DbStructure;

internal class HeaderService() : IHeaderService
{
    public ValueResult<DatabaseHeader> Read(Stream stream)
    {
        var reader = new Serialization.BinaryReader();

        var magicNumberReadingResult = reader.TryReadBytes(8, out var magicNumber);

        if(!magicNumberReadingResult.IsSuccess || !magicNumber.SequenceEqual(DbStructureConstants.MagicNumber))
        {
            return ValueResult<DatabaseHeader>.Failure(
                new(ErrorType.UnsuccessfulBinaryReading, "Invalid database file: incorrect Magic Number."));
        }

        var dbVersionBytesReadingResult = reader.TryReadBytes(16, out var dbVersionBytes);
        var dbVersion = Encoding.ASCII.GetString(dbVersionBytes);

        if (!dbVersionBytesReadingResult.IsSuccess || dbVersionBytes.Length != 16 || dbVersion is null)
        {
            return ValueResult<DatabaseHeader>.Failure(
                new(ErrorType.UnsuccessfulBinaryReading, "Invalid database file: incomplete DB Version."));
        }

        var databaseIdBytesReadingResult = reader.TryReadBytes(16, out var databaseIdBytes);

        if (!databaseIdBytesReadingResult.IsSuccess || databaseIdBytes.Length != 16)
        {
            return ValueResult<DatabaseHeader>.Failure(
                new(ErrorType.UnsuccessfulBinaryReading, "Invalid database file: incomplete Database ID."));
        }

        var databaseId = new Guid(databaseIdBytes);

        var createdAtResult = reader.ReadInt64();

        if (!createdAtResult.IsSuccess)
            return ValueResult<DatabaseHeader>.Failure(
                new(ErrorType.UnsuccessfulBinaryReading, "Invalid database file: incorrect CreatedAt."));

        var pageSizeResult = reader.ReadInt32();

        if (!pageSizeResult.IsSuccess || pageSizeResult.Value != 8)
            return ValueResult<DatabaseHeader>.Failure(
                new(ErrorType.UnsuccessfulBinaryReading, "Invalid database file: incorrect PageSize."));

        var reservedResult = reader.TryReadBytes(12, out var _);

        if (!reservedResult.IsSuccess)
        {
            return ValueResult<DatabaseHeader>.Failure(
                new(ErrorType.UnsuccessfulBinaryReading, "Invalid database file: incorrect Reserved."));
        }

        return ValueResult<DatabaseHeader>.Success(new DatabaseHeader(
            DatabaseId: databaseId,
            CreatedAt: createdAtResult.Value!,
            DbVersion: dbVersion));
    }

    public Result Write(Stream stream, DatabaseHeader databaseHeader)
    {
        Span<byte> buffer = stackalloc byte[DbStructureConstants.HeaderLength];
        var writer = new Serialization.BinaryWriter(buffer);

        var magicNumberResult = writer.WriteBytes(DbStructureConstants.MagicNumber);

        if (!magicNumberResult.IsSuccess)
            return Result.Failure(Errors.UnsuccessfulBinaryWriting)

        var dbVersion = new byte[DbStructureConstants.DbVersionLength];
        Encoding.ASCII.GetBytes(databaseHeader.DbVersion, dbVersion);
        var dbVersionResult = writer.WriteBytes(dbVersion);

        if (!dbVersionResult.IsSuccess)
            return Result.Failure(Errors.UnsuccessfulBinaryWriting);

        var databaseIdResult = writer.WriteBytes(databaseHeader.DatabaseId.ToByteArray());

        if (!databaseIdResult.IsSuccess)
            return Result.Failure(Errors.UnsuccessfulBinaryWriting);

        var createdAtResult = writer.WriteInt64(databaseHeader.CreatedAt);

        if (!createdAtResult.IsSuccess)
            return Result.Failure(Errors.UnsuccessfulBinaryWriting);

        var pageSizeResult = writer.WriteInt32(DbStructureConstants.PageSize);

        if (!pageSizeResult.IsSuccess)
            return Result.Failure(Errors.UnsuccessfulBinaryWriting);

        Span<byte> reserved = stackalloc byte[12];
        var reservedResult = writer.WriteBytes(reserved);

        if (!reservedResult.IsSuccess)
            return Result.Failure(Errors.UnsuccessfulBinaryWriting);

        stream.Write(buffer);
        return Result.Success();
    }
}
