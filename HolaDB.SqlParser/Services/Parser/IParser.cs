using HolaDB.Core.Models.Lexer;
using HolaDB.Core.Models.Parser;
using HolaDB.Core.Models.Result;

namespace HolaDB.SqlParser.Services.Parser;

public interface IParser
{
    public ValueResult<Statement> Parse(IReadOnlyList<Token> tokens);
}
