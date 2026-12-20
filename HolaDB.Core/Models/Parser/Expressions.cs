using HolaDB.Core.Enums;

namespace HolaDB.Core.Models.Parser;

public abstract record Expression;

public sealed record ColumnExpression(string ColumnName) : Expression;

public sealed record IntegerLiteralExpression(int Value) : Expression;

public sealed record StringLiteralExpression(string Value) : Expression;

public sealed record NullLiteralExpression() : Expression;

public sealed record StarExpression() : Expression;

public sealed record BinaryExpression(Expression Left, TokenType Operator, Expression Right) : Expression;

public sealed record UnaryExpression(Expression Operand, TokenType Operator) : Expression;