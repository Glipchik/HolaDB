using HolaDB.CLI.Models.Options.Version;
using HolaDB.CLI.Services.Interfaces;
using HolaDB.Core.Models.Parser;
using HolaDB.SqlParser.Services.Lexer;
using HolaDB.SqlParser.Services.Parser;
using HolaDB.Storage.Service.File;
using Microsoft.Extensions.Options;
using System.Text;

namespace HolaDB.CLI.Services;

public class CliClient(IOptions<VersionOptions> VersionOptions, IDatabaseFileManager DatabaseFileManager, ILexer Lexer, IParser Parser) : ICliClient
{
    VersionOptions VersionConfiguration = VersionOptions.Value;
    public void Run()
    {
        while (true)
        {
            DatabaseFileManager.ReadOrCreateDatabase(Directory.GetCurrentDirectory(), VersionConfiguration.Db);

            var command = Console.ReadLine();

            if (command is null)
            {
                Console.WriteLine("The command is empty");
                continue;
            }

            // ToDo: implement handling the command

            var tokens = Lexer.GetTokenSequence(command);
            StringBuilder result = new("Lexed tokens:\n");

            foreach (var token in tokens)
            {
                result.Append($"IsSuccess: {token.IsSuccess}, Value or Error: ${(token.IsSuccess ? token.Value!.Value : token.Error!.Message)}, Type: ${(token.IsSuccess ? token.Value!.Type.ToString() : "")}\n");
            }

            Console.WriteLine("You called the following command: {0}", command);
            Console.WriteLine($"The sequence is: {result}");

            var areTokensCorrect = tokens.All(t => t.IsSuccess);
            if (!areTokensCorrect)
            {
                continue;
            }
            var ast = Parser.Parse(tokens.Select(t => t.Value).ToList()!);
            if (!ast.IsSuccess)
            {
                Console.WriteLine("The following error appeared while parsing the AST: {0}, Error Type: {1}", ast.Error!.Message, ast.Error.ErrorType);
                continue;
            }
            Console.WriteLine($"AST is select statement: {ast.Value is SelectStatement}");
            if (ast.Value is SelectStatement)
            {
                Console.WriteLine($"fetches Star expression: {((SelectStatement)ast.Value).Columns.First() is StarExpression}, " +
                    $"column list: {string.Join(", ", ((SelectStatement)ast.Value).Columns.Select(c => ((ColumnExpression)c).ColumnName))}, " +
                    $"table name: {((SelectStatement)ast.Value).TableName}, no Where clause: {((SelectStatement)ast.Value).Where is null}");
            }

            byte[] buffer = new byte[128];

            var writer = new HolaDB.Storage.Service.Serialization.BinaryWriter(buffer);

            writer.WriteInt32(12345);
            writer.WriteString("Привет");

            var writtenData = buffer.AsSpan(0, writer.Position);

            var reader = new HolaDB.Storage.Service.Serialization.BinaryReader(writtenData);

            int number = reader.ReadInt32().Value;
            string text = reader.ReadString().Value!;
            Console.WriteLine(text);
        }
    }
}
