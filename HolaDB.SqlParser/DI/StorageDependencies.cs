using HolaDB.SqlParser.Services.Lexer;
using HolaDB.SqlParser.Services.Parser;
using Microsoft.Extensions.DependencyInjection;

namespace HolaDB.SqlParser.DI;

public static class StorageDependencies
{
    public static void AddParserDependencies(this IServiceCollection services)
    {
        services.AddScoped<ILexer, Lexer>();
        services.AddScoped<IParser, Parser>();
    }
}
