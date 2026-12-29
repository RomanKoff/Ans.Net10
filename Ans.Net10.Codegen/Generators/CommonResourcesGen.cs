// rev 2026-12-10

using Ans.Net10.Codegen.Models;
using System.Security;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор файлов ресурсов локализации и метаданных (<c>Resources/*.resx</c>).
    /// </summary>
    public sealed class CommonResourcesGen
        : ICodeGenerator
    {

        /* methods */


        /// <inheritdoc />
        public async Task GenerateAsync(
            SchemaModel schema,
            CodegenOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(schema);
            ArgumentNullException.ThrowIfNull(options);

            if (!options.GenerateCommon || !options.GenerateResources)
                return;

            var resDir1 = Path.Combine(options.CommonPath, "Resources");
            List<string> resNames1 = ["_Res_Catalogs"];

            await SuppCodegen.WriteFileAsync(
                Path.Combine(resDir1, "_Res_Catalogs.resx"),
                _renderCatalogsResx(schema),
                options,
                cancellationToken);

            if (schema.Faces.Count > 0)
            {
                resNames1.Add("_Res_Faces");
                await SuppCodegen.WriteFileAsync(
                    Path.Combine(resDir1, "_Res_Faces.resx"),
                    _renderFacesResx(schema),
                    options,
                    cancellationToken);
            }

            foreach (var cat1 in schema.Catalogs)
            {
                foreach (var ent1 in cat1.AllEntities)
                {
                    var resName1 = $"Res_{ent1.FullName}";
                    resNames1.Add(resName1);
                    await SuppCodegen.WriteFileAsync(
                        Path.Combine(resDir1, $"{resName1}.resx"),
                        _renderEntityResx(ent1),
                        options,
                        cancellationToken);
                }
            }

            await SuppCodegen.WriteFileAsync(
                Path.Combine(resDir1, "__project.txt"),
                _renderProjectTxt(resNames1),
                options,
                cancellationToken);
        }


        /* privates */


        private static string _renderCatalogsResx(
            SchemaModel schema)
        {
            var sb1 = new StringBuilder();
            foreach (var cat1 in schema.Catalogs)
                _appendResxData(sb1, cat1.Name, cat1.Title);

            return _wrapResxTemplate(sb1.ToString());
        }


        private static string _renderFacesResx(
            SchemaModel schema)
        {
            var sb1 = new StringBuilder();
            foreach (var face1 in schema.Faces.Values)
            {
                _appendResxData(sb1, face1.Name, face1.Title);
                if (!string.IsNullOrWhiteSpace(face1.Short) && face1.Short != face1.Title)
                    _appendResxData(sb1, $"{face1.Name}_Short", face1.Short);
                if (!string.IsNullOrWhiteSpace(face1.Description))
                    _appendResxData(sb1, $"{face1.Name}_Description", face1.Description);
                if (!string.IsNullOrWhiteSpace(face1.Sample))
                    _appendResxData(sb1, $"{face1.Name}_Sample", face1.Sample);
                if (!string.IsNullOrWhiteSpace(face1.Link))
                    _appendResxData(sb1, $"{face1.Name}_Link", face1.Link);
            }
            return _wrapResxTemplate(sb1.ToString());
        }


        private static string _renderEntityResx(
            EntityModel entity)
        {
            var sb1 = new StringBuilder();
            _appendResxData(sb1, "_Title", entity.Headers.Singular);
            _appendResxData(sb1, "_TitlePluralize", entity.Headers.Plural);
            _appendResxData(sb1, "_TitleWhoWhat", entity.Headers.Genitive);
            if (!string.IsNullOrWhiteSpace(entity.Description))
                _appendResxData(sb1, "_Description", entity.Description);

            foreach (var mr1 in entity.ManyRefs.Where(x => !x.IsExtended && x.Properties.Count == 0))
                _appendResxData(sb1, $"DataSM_{mr1.TargetEntity.FullPluralName}", mr1.TargetEntity.Headers.Plural);

            foreach (var prop1 in entity.Properties)
            {
                var key1 = prop1.ColumnName;
                _appendResxData(sb1, key1, prop1.Title);
                if (!string.IsNullOrWhiteSpace(prop1.Short) && prop1.Short != prop1.Title)
                    _appendResxData(sb1, $"{key1}_Short", prop1.Short);
                if (!string.IsNullOrWhiteSpace(prop1.Description))
                    _appendResxData(sb1, $"{key1}_Description", prop1.Description);
                if (!string.IsNullOrWhiteSpace(prop1.Sample))
                    _appendResxData(sb1, $"{key1}_Sample", prop1.Sample);
                if (!string.IsNullOrWhiteSpace(prop1.Link))
                    _appendResxData(sb1, $"{key1}_Link", prop1.Link);
            }

            return _wrapResxTemplate(sb1.ToString());
        }


        private static void _appendResxData(
            StringBuilder sb,
            string name,
            string value)
        {
            var escName1 = SecurityElement.Escape(name);
            var escVal1 = SecurityElement.Escape(value);
            sb.Append($$"""

                    <data name="{{escName1}}" xml:space="preserve">
                        <value>{{escVal1}}</value>
                    </data>
            """);
        }


        private static string _wrapResxTemplate(
            string dataItems)
        {
            return $$"""
                <?xml version="1.0" encoding="utf-8"?>
                {{SuppCodegen.GetXmlHeader()}}<root>
                    <resheader name="resmimetype">
                        <value>text/microsoft-resx</value>
                    </resheader>
                    <resheader name="version">
                        <value>2.0</value>
                    </resheader>
                    <resheader name="reader">
                        <value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
                    </resheader>
                    <resheader name="writer">
                        <value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
                    </resheader>{{dataItems}}
                </root>
                """;
        }


        private static string _renderProjectTxt(
            IEnumerable<string> resourceNames)
        {
            var sb1 = new StringBuilder();
            sb1.Append("\t<!-- RESOURCES BEGIN -->");
            foreach (var name1 in resourceNames)
                sb1.Append(_renderProjectItemGroup(name1));
            sb1.Append("\n\n\t<!-- RESOURCES END -->");
            return sb1.ToString();
        }


        private static string _renderProjectItemGroup(
            string name)
        {
            return $$"""


                    <ItemGroup>
                        <Compile Update="Resources\{{name}}.Designer.cs">
                            <DesignTime>True</DesignTime>
                            <AutoGen>True</AutoGen>
                            <DependentUpon>{{name}}.resx</DependentUpon>
                        </Compile>
                        <EmbeddedResource Update="Resources\{{name}}.resx">
                            <Generator>PublicResXFileCodeGenerator</Generator>
                            <LastGenOutput>{{name}}.Designer.cs</LastGenOutput>
                        </EmbeddedResource>
                    </ItemGroup>
                """;
        }

    }

}
