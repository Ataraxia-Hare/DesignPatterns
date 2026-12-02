# Interpreter Pattern

The Interpreter pattern represents a small language as an abstract syntax tree. Terminal expressions interpret literals or facts from a context; nonterminal expressions implement grammar rules by interpreting their children. The client can interpret the same tree repeatedly with different contexts.

This implementation includes:

- [`IExpression<TContext, TResult>`](../../../DesignPatterns/Behavioral/Interpreter/IExpression.cs): the interpretation contract, with a contravariant context and covariant result.
- [`ConstantExpression<TContext, TResult>`](../../../DesignPatterns/Behavioral/Interpreter/ConstantExpression.cs): a terminal expression that returns a stored literal.
- [`BinaryExpression<TContext, TResult>`](../../../DesignPatterns/Behavioral/Interpreter/BinaryExpression.cs): a nonterminal base class that retains two non-null operands without interpreting them.

| Role | Sample member | Description |
| --- | --- | --- |
| Client | `Run()` | Builds a syntax tree and supplies contexts for interpretation. |
| Abstract expression | `IExpression<TContext, TResult>` | Gives terminals and nonterminals the same interpretation contract. |
| Terminal expression | `ConstantExpression`, `VariableExpression`, `FactExpression` | Returns a literal, reads a variable or evaluates a context fact. |
| Nonterminal expression | `AddExpression`, `MultiplyExpression`, `AndExpression`, `OrExpression` | Combines the interpretation of child expressions according to a grammar rule. |
| Context | Variable dictionary, `AccessContext` | Supplies the current bindings or application facts without becoming part of the tree. |

## Arithmetic Expressions

[`InterpreterSample.cs`](InterpreterSample.cs) implements this small grammar:

```text
expression ::= integer | variable
             | '(' expression '+' expression ')'
             | '(' expression '*' expression ')'
```

The client builds `(unitPrice + 2) * quantity` directly:

```csharp
IExpression<IReadOnlyDictionary<string, int>, int> expression = new MultiplyExpression(
    new AddExpression(
        new VariableExpression("unitPrice"),
        new ConstantExpression<IReadOnlyDictionary<string, int>, int>(2)),
    new VariableExpression("quantity"));

var context = new Dictionary<string, int>(StringComparer.Ordinal)
{
    ["unitPrice"] = 10,
    ["quantity"] = 3,
};
Console.WriteLine(expression.Interpret(context)); // 36
```

The same tree produces `60` after changing `quantity` to `5`, and `18` in a separate context with `unitPrice = 7` and `quantity = 2`. The dictionary uses case-sensitive ordinal variable names. Missing bindings throw `KeyNotFoundException`; the sample reports the deliberately missing `quantity` rather than substituting zero. Arithmetic uses checked integer operations, so overflow throws `OverflowException`.

The tree defines grouping: `(a + b) * c` and `a + (b * c)` are different trees. There is no implicit precedence calculation or source-text parser.

## Short-Circuit Rules

[`InterpreterRulesSample.cs`](InterpreterRulesSample.cs) implements a Boolean grammar:

```text
rule ::= fact | '(' rule 'AND' rule ')' | '(' rule 'OR' rule ')'
```

It interprets `administrator OR (active AND permission)` for four access contexts. A terminal `FactExpression` reads and prints one fact. `AndExpression` and `OrExpression` derive from `BinaryExpression<AccessContext, bool>` and use C# short-circuit operators:

```csharp
public override bool Interpret(AccessContext context) =>
    Left.Interpret(context) && Right.Interpret(context);
```

An administrator never evaluates the `active` or `permission` facts. An inactive non-administrator never evaluates `permission`. Active non-administrators need both facts to succeed. Neither the interface nor the binary base class pre-evaluates children, so each concrete rule controls evaluation order and short-circuiting.

## Behavior Notes

- Both type parameters support reference and value types. The interface's variance conversions apply to reference types.
- `ConstantExpression` stores its exact value without copying or disposing it. A reference-type literal remains shared and can still be mutated by its owner. Nullable result types can store null.
- Constants ignore the context, including a null context. Other expressions decide their own null-context policy; the sample variable and fact terminals reject null.
- `BinaryExpression` rejects null operands at construction, checking `left` before `right`. Its protected `Left` and `Right` properties retain the exact child instances for the lifetime of the node.
- Children can be shared across parents or supplied as both operands. They are not cloned, owned or disposed. The base class neither caches results nor prevents a concrete expression from implementing its own caching.
- Interpretation is synchronous. Exceptions propagate unchanged, and partial effects of a failing child are not rolled back. Purity and thread safety depend on concrete expressions and their contexts.
- Implement `IExpression` directly for custom terminals, unary rules or other grammar shapes. The binary base is optional; it does not prescribe a complete language.
- This is a structure for small, explicitly modeled grammars, not a general-purpose expression engine. Tokenization, parsing, variable storage and domain-specific rules remain client responsibilities.

## Run the Samples

From the repository root:

```sh
dotnet run --project DesignPatterns.Samples
```

The program runs every pattern's samples in sequence. The Interpreter examples print:

```text
-- Interpret (unitPrice + 2) * quantity --
unitPrice = 10, quantity = 3: 36
-- Reuse the tree with updated bindings --
unitPrice = 10, quantity = 5: 60
-- Reuse the tree with an independent context --
unitPrice = 7, quantity = 2: 18
-- Missing variables fail explicitly --
Cannot interpret: quantity has no binding.
-- Interpret administrator OR (active AND permission) --
Administrator:
  administrator = True
Allowed: True
Inactive member:
  administrator = False
  active = False
Allowed: False
Active member with permission:
  administrator = False
  active = True
  permission = True
Allowed: True
Active member without permission:
  administrator = False
  active = True
  permission = False
Allowed: False
```

The [unit tests](../../../DesignPatterns.Tests/Behavioral/Interpreter/) cover constants, nulls, variance, operand identity and validation, nested grouping, shared children, current contexts, missing variables, failure propagation and short-circuit evaluation.
