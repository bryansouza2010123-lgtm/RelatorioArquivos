// ============================================================
//  LeitorDeConteudo
//  Sabe abrir cada tipo de arquivo e devolver o TEXTO de dentro dele.
// ============================================================
using System.IO.Compression;   // para abrir arquivos .zip (o .docx é um zip!)
using System.Xml.Linq;         // para ler XML
using UglyToad.PdfPig;         // biblioteca PdfPig, que lê PDFs

// "static class" = uma classe que só agrupa funções; não precisamos criar objetos dela.
static class LeitorDeConteudo
{
    // Lista dos tipos que sabemos ler. "HashSet" é uma lista sem repetição, rápida para consultar.
    public static readonly HashSet<string> ExtensoesSuportadas =
        new(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".csv", ".pdf", ".docx" };

    // Recebe um arquivo e devolve o texto dele.
    // "switch" escolhe o caminho certo conforme a extensão, como vários "if" juntos.
    public static string LerTexto(FileInfo arquivo)
    {
        return arquivo.Extension.ToLower() switch
        {
            ".txt" or ".md" or ".csv" => LerTextoSimples(arquivo.FullName),
            ".pdf"  => LerPdf(arquivo.FullName),
            ".docx" => LerDocx(arquivo.FullName),
            _ => ""  // "_" = qualquer outro caso
        };
    }

    // Arquivos de texto podem ser gravados em "codificações" diferentes,
    // que é o jeito de transformar letras em bytes.
    //  - UTF-8: o padrão atual.
    //  - ANSI/Latin1: o padrão antigo do Windows (Bloco de Notas antigo, Excel).
    // Se lermos um arquivo ANSI como UTF-8, "está" vira "est�". Por isso:
    // tentamos UTF-8 em modo "rigoroso"; se der erro, lemos como Latin1.
    static string LerTextoSimples(string caminho)
    {
        byte[] bytes = File.ReadAllBytes(caminho);
        try
        {
            var utf8Rigoroso = new System.Text.UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return utf8Rigoroso.GetString(bytes).TrimStart('﻿'); // remove a "marca" BOM, se houver
        }
        catch (System.Text.DecoderFallbackException)
        {
            return System.Text.Encoding.Latin1.GetString(bytes);
        }
    }

    // PDF: a biblioteca PdfPig abre o documento e nos dá o texto de cada página.
    static string LerPdf(string caminho)
    {
        // "using var" garante que o arquivo seja fechado quando terminarmos.
        using var documento = PdfDocument.Open(caminho);
        var paginas = documento.GetPages().Select(pagina => pagina.Text);
        return string.Join(Environment.NewLine, paginas);
    }

    // DOCX: curiosidade! Um .docx é na verdade um arquivo .zip.
    // Dentro dele, o texto fica em "word/document.xml".
    // Cada parágrafo é uma tag <w:p>, e os pedaços de texto ficam em tags <w:t>.
    static string LerDocx(string caminho)
    {
        using var zip = ZipFile.OpenRead(caminho);
        var entrada = zip.GetEntry("word/document.xml");
        if (entrada == null) return "";

        using var fluxo = entrada.Open();
        var xml = XDocument.Load(fluxo);
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        var paragrafos = xml.Descendants(w + "p")
            .Select(p => string.Concat(p.Descendants(w + "t").Select(t => t.Value)));
        return string.Join(Environment.NewLine, paragrafos);
    }
}
