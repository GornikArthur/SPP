using System.Threading.Tasks.Dataflow;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace TestsGenerator.Backend;

public class TestGenerator
{
    private readonly int _maxFilesToLoad;
    private readonly int _maxFilesToProcess;
    private readonly int _maxFilesToWrite;

    public TestGenerator(int maxFilesToLoad, int maxFilesToProcess, int maxFilesToWrite)
    {
        _maxFilesToLoad = maxFilesToLoad;
        _maxFilesToProcess = maxFilesToProcess;
        _maxFilesToWrite = maxFilesToWrite;
    }

    public async Task GenerateTestsAsync(IEnumerable<string> inputFiles, string outputPath)
    {
        var loadOptions = new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = _maxFilesToLoad };
        var processOptions = new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = _maxFilesToProcess };
        var writeOptions = new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = _maxFilesToWrite };

        var loadBlock = new TransformBlock<string, string>(
            async filePath => await File.ReadAllTextAsync(filePath),
            loadOptions);

        var processBlock = new TransformManyBlock<string, (string fileName, string content)>(
            fileContent => GenerateTestClasses(fileContent),
            processOptions);

        var writeBlock = new ActionBlock<(string fileName, string content)>(
            async file => await File.WriteAllTextAsync(
                Path.Combine(outputPath, file.fileName), file.content),
            writeOptions);

        var linkOptions = new DataflowLinkOptions { PropagateCompletion = true };
        loadBlock.LinkTo(processBlock, linkOptions);
        processBlock.LinkTo(writeBlock, linkOptions);

        foreach (var file in inputFiles) loadBlock.Post(file);

        loadBlock.Complete();

        await writeBlock.Completion;
    }

    public IEnumerable<(string fileName, string content)> GenerateTestClasses(string fileContent)
    {
        var tree = CSharpSyntaxTree.ParseText(fileContent);
        var root = tree.GetRoot();

        var namespaceDecl = root.DescendantNodes()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        var sourceNamespace = namespaceDecl?.Name.ToString();

        var classes = root.DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Where(c => c.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)));

        foreach (var classDecl in classes)
        {
            var className = classDecl.Identifier.Text;
            var testClassName = $"{className}Tests";
            var testMethods = GenerateTestMethods(classDecl);

            var usings = new List<UsingDirectiveSyntax>
            {
                UsingDirective(IdentifierName("System")),
                UsingDirective(QualifiedName(IdentifierName("System"), IdentifierName("Collections.Generic"))),
                UsingDirective(QualifiedName(IdentifierName("System"), IdentifierName("Linq"))),
                UsingDirective(QualifiedName(IdentifierName("System"), IdentifierName("Text"))),
                UsingDirective(QualifiedName(IdentifierName("NUnit"), IdentifierName("Framework")))
            };

            if (sourceNamespace != null)
            {
                usings.Add(UsingDirective(ParseName(sourceNamespace)));
            }

            var classDeclaration = ClassDeclaration(testClassName)
                .AddModifiers(Token(SyntaxKind.PublicKeyword))
                .AddAttributeLists(AttributeList(SingletonSeparatedList(
                    Attribute(IdentifierName("TestFixture")))))
                .AddMembers(testMethods);

            MemberDeclarationSyntax wrappedClass;
            if (sourceNamespace != null)
            {
                wrappedClass = NamespaceDeclaration(ParseName($"{sourceNamespace}.Tests"))
                    .AddMembers(classDeclaration);
            }
            else
            {
                wrappedClass = classDeclaration;
            }

            var compilationUnit = CompilationUnit()
                .AddUsings(usings.ToArray())
                .AddMembers(wrappedClass);

            var formattedCode = compilationUnit.NormalizeWhitespace().ToFullString();

            yield return ($"{testClassName}.cs", formattedCode);
        }
    }

    public MemberDeclarationSyntax[] GenerateTestMethods(ClassDeclarationSyntax classDecl)
    {
        var methods = classDecl
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .Where(m => m.Modifiers.Any(mod => mod.IsKind(SyntaxKind.PublicKeyword)));

        var methodGroups = methods.GroupBy(m => m.Identifier.Text);
        var result = new List<MemberDeclarationSyntax>();

        foreach (var group in methodGroups)
        {
            if (group.Count() == 1)
            {
                var testMethodName = $"{group.Key}Test";
                result.Add(GenerateTestMethod(testMethodName));
            }
            else
            {
                int index = 1;
                foreach (var method in group)
                {
                    var testMethodName = $"{group.Key}{index}Test";
                    result.Add(GenerateTestMethod(testMethodName));
                    index++;
                }
            }
        }

        return result.ToArray();
    }

    private MemberDeclarationSyntax GenerateTestMethod(string testMethodName)
    {
        return MethodDeclaration(PredefinedType(Token(SyntaxKind.VoidKeyword)), testMethodName)
            .AddModifiers(Token(SyntaxKind.PublicKeyword))
            .AddAttributeLists(AttributeList(SingletonSeparatedList(
                Attribute(IdentifierName("Test")))))
            .WithBody(Block(
                ExpressionStatement(
                    InvocationExpression(
                        MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            IdentifierName("Assert"),
                            IdentifierName("Fail")))
                    .WithArgumentList(ArgumentList(SingletonSeparatedList(
                        Argument(LiteralExpression(
                            SyntaxKind.StringLiteralExpression,
                            Literal("autogenerated")))))))));
    }
}
