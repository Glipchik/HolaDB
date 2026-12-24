# HolaDB

This is an amateur implementation of the "SQL Server"-like DB

Parser uses **Recursive Descent Parsing** approach

## Execution Steps
1. Lexer turns provided command into a sequence of tokens
2. Parser validate the correctness of the sequence and turns it into the AST (Abstract Syntax Tree)


## Additional documentation

- **LANGUAGE.MD**: contains the definition of the language and all its currently supported features


## ToDos:

- [x] Implement **Parser**
- [ ] Implement **Aggregation**
- [ ] Support null strings