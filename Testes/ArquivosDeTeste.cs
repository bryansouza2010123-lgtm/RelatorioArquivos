// ============================================================
//  ArquivosDeTeste
//  Ajudante que cria arquivos de verdade (txt, docx, xlsx, pdf)
//  numa pasta temporária, para os testes de leitura.
//
//  IDisposable + "using var": quando o teste termina, o C# chama
//  Dispose() sozinho, e a pasta temporária é apagada.
// ============================================================
using System.IO.Compression;
using System.Text;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

sealed class ArquivosDeTeste : IDisposable
{
    public string Pasta { get; } = Path.Combine(Path.GetTempPath(), "RelatorioArquivosTestes_" + Guid.NewGuid());

    public ArquivosDeTeste() => Directory.CreateDirectory(Pasta);

    public void Dispose() => Directory.Delete(Pasta, recursive: true);

    public FileInfo CriarTexto(string nome, string conteudo, Encoding codificacao)
    {
        string caminho = Path.Combine(Pasta, nome);
        File.WriteAllText(caminho, conteudo, codificacao);
        return new FileInfo(caminho);
    }

    public FileInfo CriarBytes(string nome, byte[] bytes)
    {
        string caminho = Path.Combine(Pasta, nome);
        File.WriteAllBytes(caminho, bytes);
        return new FileInfo(caminho);
    }

    // PDF: a própria biblioteca PdfPig também sabe CRIAR PDFs.
    public FileInfo CriarPdf(string nome, string texto)
    {
        var construtor = new PdfDocumentBuilder();
        var pagina = construtor.AddPage(PageSize.A4);
        var fonte = construtor.AddStandard14Font(Standard14Font.Helvetica);
        pagina.AddText(texto, 12, new PdfPoint(50, 750), fonte);
        return CriarBytes(nome, construtor.Build());
    }

    // DOCX mínimo: um zip com o document.xml (cada string vira um parágrafo).
    public FileInfo CriarDocx(string nome, params string[] paragrafos)
    {
        string corpo = string.Concat(paragrafos.Select(p => $"<w:p><w:r><w:t>{p}</w:t></w:r></w:p>"));
        return CriarZip(nome, new()
        {
            ["word/document.xml"] = $"""<?xml version="1.0" encoding="UTF-8"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>{corpo}</w:body></w:document>"""
        });
    }

    // XLSX mínimo. "abas" liga o nome da aba ao XML das linhas (<row>...</row>).
    public FileInfo CriarXlsx(string nome, Dictionary<string, string> abas,
        string[]? textos = null, string estilosXml = "", bool data1904 = false)
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var partes = new Dictionary<string, string>();
        var folhas = new StringBuilder();
        var relacoes = new StringBuilder();

        int i = 1;
        foreach (var (nomeAba, linhas) in abas)
        {
            folhas.Append($"""<sheet name="{nomeAba}" sheetId="{i}" r:id="rId{i}"/>""");
            relacoes.Append($"""<Relationship Id="rId{i}" Type="worksheet" Target="worksheets/sheet{i}.xml"/>""");
            partes[$"xl/worksheets/sheet{i}.xml"] = $"""<worksheet xmlns="{ns}"><sheetData>{linhas}</sheetData></worksheet>""";
            i++;
        }

        string propriedades = data1904 ? """<workbookPr date1904="1"/>""" : "";
        partes["xl/workbook.xml"] = $"""<workbook xmlns="{ns}" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">{propriedades}<sheets>{folhas}</sheets></workbook>""";
        partes["xl/_rels/workbook.xml.rels"] = $"""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">{relacoes}</Relationships>""";

        if (textos != null)
            partes["xl/sharedStrings.xml"] = $"""<sst xmlns="{ns}">{string.Concat(textos.Select(t => $"<si><t>{t}</t></si>"))}</sst>""";
        if (estilosXml != "")
            partes["xl/styles.xml"] = $"""<styleSheet xmlns="{ns}">{estilosXml}</styleSheet>""";

        return CriarZip(nome, partes);
    }

    FileInfo CriarZip(string nome, Dictionary<string, string> partes)
    {
        string caminho = Path.Combine(Pasta, nome);
        using (var zip = ZipFile.Open(caminho, ZipArchiveMode.Create))
        {
            foreach (var (caminhoInterno, conteudo) in partes)
            {
                using var escritor = new StreamWriter(zip.CreateEntry(caminhoInterno).Open(), new UTF8Encoding(false));
                escritor.Write(conteudo);
            }
        }
        return new FileInfo(caminho);
    }
}
