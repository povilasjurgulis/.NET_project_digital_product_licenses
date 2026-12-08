using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.Json;
using System.Text.RegularExpressions;

string repo=Path.GetFullPath(args.Length>0?args[0]:".");
var rows=Directory.EnumerateFiles(repo,"*.cs",SearchOption.AllDirectories)
    .Where(p=>!p.Split(Path.DirectorySeparatorChar).Any(x=>new[]{"bin","obj",".git","tools"}.Contains(x)))
    .Select(p=>{
        string name=Path.GetRelativePath(repo,p).Replace('\\','/'),source=File.ReadAllText(p);
        var root=CSharpSyntaxTree.ParseText(source).GetRoot();char[] chars=source.ToCharArray();
        foreach(var trivia in root.DescendantTrivia(descendIntoTrivia:true).Where(t=>t.IsKind(SyntaxKind.SingleLineCommentTrivia)||t.IsKind(SyntaxKind.MultiLineCommentTrivia)||t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)||t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)))
            for(int i=trivia.FullSpan.Start;i<trivia.FullSpan.End;i++)if(chars[i]!='\r'&&chars[i]!='\n')chars[i]=' ';
        var lines=new string(chars).Split('\n');
        var code=lines.Where(x=>!string.IsNullOrWhiteSpace(x)).ToList();
        var compatibility=new HashSet<int>();var dto=new HashSet<int>();
        void Mark(SyntaxNode node,HashSet<int> target) {
            var span=node.GetLocation().GetLineSpan();
            for(int i=span.StartLinePosition.Line;i<=span.EndLinePosition.Line;i++)target.Add(i);
        }
        foreach(var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            if((name.EndsWith("/PurchaseService.cs")||name.EndsWith("/IPurchaseService.cs")) && method.Identifier.Text is "GetCheckoutAsync" or "CreateOrderAsync")Mark(method,compatibility);
        foreach(var ctor in root.DescendantNodes().OfType<ConstructorDeclarationSyntax>())
            if(name=="LicenseManager.Core/License.cs" && ctor.ParameterList.Parameters.FirstOrDefault()?.Identifier.Text=="newProductId")Mark(ctor,compatibility);
        if(name.StartsWith("LicenseManager.Web/"))foreach(var declaration in root.DescendantNodes().OfType<TypeDeclarationSyntax>()) {
            string type=declaration.Identifier.Text;
            if(name.Contains("/ViewModels/") || declaration is RecordDeclarationSyntax || type.EndsWith("Form") || type.EndsWith("Query") || type=="LicenseValidation")Mark(declaration,dto);
        }
        bool IsCode(int i)=>i<lines.Length && !string.IsNullOrWhiteSpace(lines[i]);
        var used=Enumerable.Range(0,lines.Length).Where(i=>IsCode(i)&&!compatibility.Contains(i)).ToList();
        string group=name.StartsWith("Tests/")?"Tests":name.Contains("/Migrations/")?"Migrations":name.StartsWith("LicenseManager.Core/")?"Core":name.StartsWith("LicenseManager.Web/")?"Web":"Console";
        bool generated=name.EndsWith(".g.cs")||name.EndsWith(".generated.cs")||name.Contains("/Areas/Identity/")||name.EndsWith("/Models/ErrorViewModel.cs");
        bool compatibilityFile=name.EndsWith("/CheckoutViewModel.cs");
        string kind=name.EndsWith("/Models/ErrorViewModel.cs")?"MVC template":name.Contains("/ViewModels/")?"UI models / DTO":name.Contains("/Controllers/")?"HTTP adapters":name.EndsWith("Program.cs")?"Composition":group=="Core"?"Domain":name.Contains("/Data/")?"Persistence":"Services";
        return new {File=name,Group=group,Kind=kind,Included=(group=="Core"||group=="Web")&&!generated&&!compatibilityFile,
            Physical=File.ReadAllLines(p).Length,NonEmpty=source.Split('\n').Count(x=>!string.IsNullOrWhiteSpace(x)),Code=code.Count,
            WithoutBraceLines=code.Count(x=>!Regex.IsMatch(x.Trim(),"^[{};]+$")),
            CompatibilityCode=compatibility.Count(IsCode),UsedCode=used.Count,
            UsedWithoutBraceLines=used.Count(i=>!Regex.IsMatch(lines[i].Trim(),"^[{};]+$")),
            DtoAndFormCode=used.Count(dto.Contains),TemplateCode=name.EndsWith("/ErrorViewModel.cs")?used.Count:0};
    }).OrderBy(x=>x.File).ToList();
foreach(var group in rows.GroupBy(x=>x.Group))Console.WriteLine(JsonSerializer.Serialize(new{Group=group.Key,Files=group.Count(),Physical=group.Sum(x=>x.Physical),NonEmpty=group.Sum(x=>x.NonEmpty),Code=group.Sum(x=>x.Code),WithoutBraceLines=group.Sum(x=>x.WithoutBraceLines)}));
var included=rows.Where(x=>x.Included).ToList();
Console.WriteLine(JsonSerializer.Serialize(new{Group="Included total",Files=included.Count,Physical=included.Sum(x=>x.Physical),NonEmpty=included.Sum(x=>x.NonEmpty),Code=included.Sum(x=>x.Code),CompatibilityCode=included.Sum(x=>x.CompatibilityCode),UsedCode=included.Sum(x=>x.UsedCode),UsedWithoutBraceLines=included.Sum(x=>x.UsedWithoutBraceLines),DtoAndFormCode=included.Sum(x=>x.DtoAndFormCode),TemplateCode=included.Sum(x=>x.TemplateCode)}));
File.WriteAllText(Path.Combine(repo,"docs","code-metrics.json"),JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));
