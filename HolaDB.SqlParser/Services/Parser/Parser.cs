using HolaDB.Core.Enums;
using HolaDB.Core.Models.Lexer;
using HolaDB.Core.Models.Parser;
using HolaDB.Core.Models.Result;

namespace HolaDB.SqlParser.Services.Parser;

public sealed class Parser : IParser
{
    private IReadOnlyList<Token> Tokens = [];
    private int Position = 0;
    private Token Current => Tokens[Position];

    public ValueResult<Statement> Parse(IReadOnlyList<Token> tokens)
    {
        if (tokens.Count == 0)
            return ValueResult<Statement>.Failure(Errors.EmptyCommand);

        Tokens = tokens;
        Position = 0;

        var statement = ParseSelectStatement();

        if (!statement.IsSuccess)
            return statement; 
        
        if (CurrentMatch(TokenType.Semicolon))
            CurrentAdvance();

        if (Current.Type != TokenType.EndOfFile)
            return ValueResult<Statement>.Failure(
                new ParseError("Unexpected token was found at the end of expression", Current.Position, Current.Length, TokenType.EndOfFile, Current.Type));

        return statement;
    }

    private ValueResult<Statement> ParseSelectStatement()
    {
        if (!CurrentMatch(TokenType.Select))
            return ValueResult<Statement>.Failure(
                    Errors.GetUnexpectedTokenTypeParseError(Current.Position, Current.Length, TokenType.Select, Current.Type));

        CurrentAdvance();

        var columnList = ParseSelectList(isInitial: true);
        if (!columnList.IsSuccess)
            return ValueResult<Statement>.Failure(columnList.Error!);

        if (!CurrentMatch(TokenType.From))
            return ValueResult<Statement>.Failure(
                    Errors.GetUnexpectedTokenTypeParseError(Current.Position, Current.Length, TokenType.From, Current.Type));

        CurrentAdvance();

        if (!CurrentMatch(TokenType.Identifier))
            return ValueResult<Statement>.Failure(
                    Errors.GetUnexpectedTokenTypeParseError(Current.Position, Current.Length, TokenType.Identifier, Current.Type));

        var tableName = Current.Value;
        CurrentAdvance();

        ValueResult<Expression>? whereExpression = null;
        if (CurrentMatch(TokenType.Where))
        {
            whereExpression = ParseWhereClause();
            if (!whereExpression.IsSuccess)
                return ValueResult<Statement>.Failure(whereExpression.Error!);
        }

        var selectStatement = new SelectStatement(columnList.Value!, tableName, whereExpression?.Value);

        return ValueResult<Statement>.Success(selectStatement);
    }

    private ValueResult<IReadOnlyCollection<Expression>> ParseSelectList(bool isInitial = false)
    {
        if (CurrentMatch(TokenType.Star))
        {
            if (!isInitial)
            {
                return ValueResult<IReadOnlyCollection<Expression>>.Failure(
                    Errors.GetUnexpectedTokenTypeParseError(Current.Position, Current.Length, TokenType.Identifier, Current.Type));
            }

            CurrentAdvance();
            return ValueResult<IReadOnlyCollection<Expression>>.Success([new StarExpression()]);
        }

        if (CurrentMatch(TokenType.Identifier))
        {
            var columnExpression = new ColumnExpression(Current.Value);
            CurrentAdvance();

            if (CurrentMatch(TokenType.Comma)) 
            {
                CurrentAdvance();
                var result = ParseSelectList(isInitial: false);

                return result.IsSuccess
                    ? ValueResult<IReadOnlyCollection<Expression>>.Success([columnExpression, .. result.Value!])
                    : result;
            }

            return ValueResult<IReadOnlyCollection<Expression>>.Success([columnExpression]);
        }

        return ValueResult<IReadOnlyCollection<Expression>>.Failure(
            Errors.GetUnexpectedTokenTypeParseError(Current.Position, Current.Length, TokenType.Identifier, Current.Type));
    }

    private ValueResult<Expression> ParseWhereClause()
    {
        if (!CurrentMatch(TokenType.Where))
            return ValueResult<Expression>.Failure(
                Errors.GetUnexpectedTokenTypeParseError(Current.Position, Current.Length, TokenType.Where, Current.Type));

        CurrentAdvance();
        var expressionResult = ParseWhereExpression();

        if (!expressionResult.IsSuccess)
            return expressionResult;

        return ValueResult<Expression>.Success(expressionResult.Value!);
    }

    private ValueResult<Expression> ParseWhereExpression()
    {
        return ParseOrExpression();
    }

    private ValueResult<Expression> ParseOrExpression()
    {
        var leftResult = ParseAndExpression();

        if (!leftResult.IsSuccess)
            return leftResult;

        var left = leftResult.Value!;

        while (CurrentMatch(TokenType.Or))
        {
            CurrentAdvance();

            var rightResult = ParseAndExpression();

            if (!rightResult.IsSuccess)
                return rightResult;

            left = new BinaryExpression(
                left,
                TokenType.Or,
                rightResult.Value!);
        }

        return ValueResult<Expression>.Success(left);
    }

    private ValueResult<Expression> ParseAndExpression()
    {
        var leftResult = ParseNotExpression();

        if (!leftResult.IsSuccess)
            return leftResult;

        var left = leftResult.Value!;

        while (CurrentMatch(TokenType.And))
        {
            CurrentAdvance();

            var rightResult = ParseNotExpression();

            if (!rightResult.IsSuccess)
                return rightResult;

            left = new BinaryExpression(
                left,
                TokenType.And,
                rightResult.Value!);
        }

        return ValueResult<Expression>.Success(left);
    }

    private ValueResult<Expression> ParseNotExpression()
    {
        if (CurrentMatch(TokenType.Not))
        {
            CurrentAdvance();

            var operandResult = ParseNotExpression();

            if (!operandResult.IsSuccess)
                return operandResult;

            return ValueResult<Expression>.Success(
                new UnaryExpression(
                    operandResult.Value!,
                    TokenType.Not));
        }

        return ParseComparisonExpression();
    }

    private ValueResult<Expression> ParseComparisonExpression()
    {
        var leftResult = ParsePrimaryExpression();

        if (!leftResult.IsSuccess)
            return leftResult;

        var left = leftResult.Value!;

        TokenType[] comparisonOperators =
        [
            TokenType.Equal,
            TokenType.NotEqual,
            TokenType.GreaterThan,
            TokenType.LessThan,
            TokenType.LessThanOrEqual,
            TokenType.GreaterThanOrEqual
        ];

        if (!CurrentMatchOneOf(comparisonOperators))
            return ValueResult<Expression>.Success(left);

        var oper = CurrentAdvance().Type;

        var rightResult = ParsePrimaryExpression();

        if (!rightResult.IsSuccess)
            return rightResult;

        var right = rightResult.Value!;

        if ((oper is TokenType.GreaterThan
                or TokenType.LessThan
                or TokenType.LessThanOrEqual
                or TokenType.GreaterThanOrEqual)
            && (left is NullLiteralExpression || right is NullLiteralExpression))
        {
            return ValueResult<Expression>.Failure(
                Errors.GetUnexpectedTokenTypeParseError(
                    Current.Position,
                    Current.Length,
                    TokenType.Identifier,
                    Current.Type));
        }

        return ValueResult<Expression>.Success(
            new BinaryExpression(left, oper, right));
    }

    private ValueResult<Expression> ParsePrimaryExpression()
    {
        // Parenthesized expression
        if (CurrentMatch(TokenType.OpenParenthesis))
        {
            CurrentAdvance();

            var expressionResult = ParseOrExpression();

            if (!expressionResult.IsSuccess)
                return expressionResult;

            if (!CurrentMatch(TokenType.CloseParenthesis))
            {
                return ValueResult<Expression>.Failure(
                    Errors.GetUnexpectedTokenTypeParseError(
                        Current.Position,
                        Current.Length,
                        TokenType.CloseParenthesis,
                        Current.Type));
            }

            CurrentAdvance();

            return expressionResult;
        }

        Expression? expression = Current.Type switch
        {
            TokenType.IntegerLiteral =>
                new IntegerLiteralExpression(int.Parse(Current.Value)),

            TokenType.StringLiteral =>
                new StringLiteralExpression(Current.Value),

            TokenType.Identifier =>
                new ColumnExpression(Current.Value),

            TokenType.NullLiteral =>
                new NullLiteralExpression(),

            _ => null
        };

        if (expression is null)
        {
            return ValueResult<Expression>.Failure(
                Errors.GetUnexpectedTokenTypeParseError(
                    Current.Position,
                    Current.Length,
                    TokenType.Identifier,
                    Current.Type));
        }

        CurrentAdvance();

        return ValueResult<Expression>.Success(expression);
    }

    private Token CurrentAdvance()
    {
        var token = Current;

        if (token.Type != TokenType.EndOfFile)
            Position++;

        return token;
    }

    private bool CurrentMatch(TokenType type)
    {
        if (Current.Type != type)
            return false;

        return true;
    }

    private bool CurrentMatchOneOf(TokenType[] types)
    {
        if (!types.Contains(Current.Type))
            return false;

        return true;
    }
}
