using HolaDB.Core.Models.Result;
using HolaDB.Storage.Models.DbStructure;

namespace HolaDB.Storage.Service.DbStructure;

public interface IHeaderService
{
    Result Write(Stream stream, DatabaseHeader databaseHeader);

    ValueResult<DatabaseHeader> Read(Stream stream);
}
