using Ans.Net10.Codegen;
using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;
using Ans.Net10.Common;
using System.Text;


Console.OutputEncoding = Encoding.UTF8;


SuppConsole.AppStart();


var projectDir1 = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\.."));
var xsdPath1 = args.Length > 0 ? args[0] : Path.Combine(projectDir1, "schema.xsd");
var xmlPath1 = args.Length > 1 ? args[1] : Path.Combine(projectDir1, "schema.xml");


try
{
    var loadResult1 = await SchemaXmlLoader.LoadFromFileAsync(xmlPath1, xsdPath1);
    var schemaModel1 = SchemaModelBuilder.Build(loadResult1.Schema);
    SchemaDumpHelper.PrintSummary(schemaModel1);
}
catch (Exception ex1)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.WriteLine(ex1.Message);
    Console.ResetColor();
    Environment.ExitCode = 1;
}


SuppConsole.AppEnd();
