using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Data and constant ownership applies to authored production and editor code.
string root = Path.GetFullPath(args.Single());
int violationCount = 0;
int longLineCount = 0;
const int MaximumLineLength = 80;
foreach (
    string path in Directory.EnumerateFiles(
        root,
        "*.cs",
        SearchOption.AllDirectories
    )
)
{
    string relativePath = Path.GetRelativePath(root, path);
    string source = File.ReadAllText(path);
    string[] lines = File.ReadAllLines(path);
    for (int index = 0; index < lines.Length; index++)
    {
        if (lines[index].Length <= MaximumLineLength)
            continue;

        Console.Error.WriteLine(
            $"{relativePath}({index + 1}): error TOH002: "
                + $"Line exceeds {MaximumLineLength} characters."
        );
        longLineCount++;
    }
    string[] components = relativePath.Split(
        Path.DirectorySeparatorChar,
        Path.AltDirectorySeparatorChar
    );
    if (components.Contains("Tests") || components.Contains("Constants"))
        continue;

    SyntaxTree tree = CSharpSyntaxTree.ParseText(source, path: path);
    foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
    {
        bool invalid = node switch
        {
            InterpolatedStringExpressionSyntax interpolation => interpolation
                .Contents.OfType<InterpolatedStringTextSyntax>()
                .Any(text => text.TextToken.ValueText.Length > 0)
                || interpolation
                    .Contents.OfType<InterpolationSyntax>()
                    .Any(part =>
                        part.FormatClause != null
                        || part.AlignmentClause != null
                    ),
            LiteralExpressionSyntax literal
                when literal.IsKind(SyntaxKind.StringLiteralExpression)
                    || literal.IsKind(SyntaxKind.Utf8StringLiteralExpression) =>
                true,
            LiteralExpressionSyntax literal
                when literal.IsKind(SyntaxKind.CharacterLiteralExpression) =>
                true,
            LiteralExpressionSyntax literal
                when literal.IsKind(SyntaxKind.NumericLiteralExpression) =>
                !IsIdentity(literal),
            FieldDeclarationSyntax field => field.Modifiers.Any(
                SyntaxKind.ConstKeyword
            ),
            _ => false,
        };
        if (!invalid)
            continue;
        int line = tree.GetLineSpan(node.Span).StartLinePosition.Line + 1;
        Console.Error.WriteLine(
            $"{relativePath}({line}): error TOH001: Move literals and "
                + "constant declarations into language/settings data "
                + "or a dedicated Constants file."
        );
        violationCount++;
    }
}
Console.WriteLine($"C# literal ownership: {violationCount} violation(s).");
Console.WriteLine($"C# line length: {longLineCount} violation(s).");
return violationCount + longLineCount == 0 ? 0 : 1;

static bool IsIdentity(LiteralExpressionSyntax literal)
{
    double value = Convert.ToDouble(
        literal.Token.Value,
        System.Globalization.CultureInfo.InvariantCulture
    );
    return value == 0 || value == 1;
}
