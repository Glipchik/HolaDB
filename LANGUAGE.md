## Overview
**HolaSQL** - is an inheritor of T-SQL and is used in HolaDB.

For the simplicity the language is made **case-insensitive**.

## Currently supported features

- DQL (SELECT, FROM, WHERE)
- Expressions (=, !=, >, <, >=, <=)
- Logical operators (AND, OR, NOT)
- Literals (INT, STRING, NULL)
- Data Types (INT, VARCHAR(n))
- Additionally (*, braces)

<!-- ToDo: Describe High-Level structure and Add examples -->

SelectStatement
    -> SELECT SelectList FROM TableName WhereClause?

SelectList
    -> *
    | ColumnList

ColumnList
    -> Identifier
    | Identifier , ColumnList

WhereClause
    -> WHERE Expression

Expression
    -> OrExpression

OrExpression
    -> AndExpression
    | OrExpression OR AndExpression

AndExpression
    -> NotExpression
    | AndExpression AND NotExpression

NotExpression
    -> NOT NotExpression
    | ComparisonExpression

ComparisonExpression
    -> PrimaryExpression ComparisonOperator PrimaryExpression
    | PrimaryExpression

PrimaryExpression
    -> Identifier
    | IntegerLiteral
    | StringLiteral
    | NULL
    | ( Expression )