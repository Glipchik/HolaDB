namespace HolaDB.Core.Models.Parser;

public abstract record Statement;

public sealed record SelectStatement(IReadOnlyCollection<Expression> Columns, string TableName, Expression? Where = null) : Statement;