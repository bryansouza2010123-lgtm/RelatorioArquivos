// ============================================================
//  LeitorDeConteudo
//  Sabe abrir cada tipo de arquivo e devolver o TEXTO de dentro dele.
// ============================================================
using System.Globalization;     // para formatar números no padrão brasileiro (1234,5)
using System.IO.Compression;   // para abrir arquivos .zip (o .docx e o .xlsx são zips!)
using System.Xml.Linq;         // para ler XML
using UglyToad.PdfPig;         // biblioteca PdfPig, que lê PDFs

// Uma aba de planilha: o nome dela e suas linhas (cada linha é uma lista de células).
record Planilha(string Nome, List<string[]> Linhas);

// "static class" = uma classe que só agrupa funções; não precisamos criar objetos dela.
static class LeitorDeConteudo
{
    // Lista dos tipos que sabemos ler. "HashSet" é uma lista sem repetição, rápida para consultar.
    public static readonly HashSet<string> ExtensoesSuportadas =
        new(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".csv", ".pdf", ".docx", ".xlsx" };

    // Texto amigável com os tipos suportados, para usar nas mensagens.
    public static string TiposSuportadosTexto => string.Join(", ", ExtensoesSuportadas);

    // Recebe um arquivo e devolve o texto dele.
    // "switch" escolhe o caminho certo conforme a extensão, como vários "if" juntos.
    public static string LerTexto(FileInfo arquivo)
    {
        return arquivo.Extension.ToLower() switch
        {
            ".txt" or ".md" or ".csv" => LerTextoSimples(arquivo.FullName),
            ".pdf"  => LerPdf(arquivo.FullName),
            ".docx" => LerDocx(arquivo.FullName),
            ".xlsx" => PlanilhasParaTexto(LerPlanilhasExcel(arquivo.FullName)),
            _ => ""  // "_" = qualquer outro caso
        };
    }

    // ============================================================
    //  EXCEL (.xlsx)
    //  Assim como o .docx, o .xlsx é um zip cheio de arquivos XML:
    //    xl/workbook.xml           -> a lista de abas (nomes)
    //    xl/_rels/workbook.xml.rels -> em qual arquivo está cada aba
    //    xl/worksheets/sheet1.xml  -> as células de cada aba
    //    xl/sharedStrings.xml      -> os TEXTOS das células
    //  Curiosidade: para economizar espaço, o Excel guarda cada texto uma
    //  vez só em sharedStrings.xml, e a célula guarda só o número dele
    //  na lista. Ex.: a célula diz "3", que significa "o 4º texto da lista".
    // ============================================================
    static readonly XNamespace nsPlanilha = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    static readonly XNamespace nsRelacao = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    static readonly XNamespace nsPacote = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static List<Planilha> LerPlanilhasExcel(string caminho)
    {
        using var zip = ZipFile.OpenRead(caminho);

        // 1) Carrega a lista de textos compartilhados (pode não existir se a planilha só tem números).
        var textos = new List<string>();
        var entradaTextos = zip.GetEntry("xl/sharedStrings.xml");
        if (entradaTextos != null)
        {
            textos = CarregarXml(entradaTextos).Descendants(nsPlanilha + "si")
                .Select(si => string.Concat(si.Descendants(nsPlanilha + "t").Select(t => t.Value)))
                .ToList();
        }

        // 2) Monta um "dicionário" que liga o código da aba (rId1) ao arquivo dela.
        //    Dictionary = uma tabela de chave -> valor, como uma agenda: nome -> telefone.
        var arquivoDaAba = CarregarXml(zip.GetEntry("xl/_rels/workbook.xml.rels")!)
            .Descendants(nsPacote + "Relationship")
            .ToDictionary(r => (string)r.Attribute("Id")!, r => (string)r.Attribute("Target")!);

        // 3) Percorre as abas na ordem em que aparecem no Excel.
        var planilhas = new List<Planilha>();
        foreach (var aba in CarregarXml(zip.GetEntry("xl/workbook.xml")!).Descendants(nsPlanilha + "sheet"))
        {
            string nome = (string)aba.Attribute("name")!;
            string alvo = arquivoDaAba[(string)aba.Attribute(nsRelacao + "id")!];
            // O caminho pode vir como "worksheets/sheet1.xml" ou "/xl/worksheets/sheet1.xml".
            string caminhoAba = alvo.StartsWith('/') ? alvo.TrimStart('/') : "xl/" + alvo;

            var entradaAba = zip.GetEntry(caminhoAba);
            if (entradaAba == null) continue; // "continue" pula para a próxima volta do foreach

            var linhas = new List<string[]>();
            foreach (var linhaXml in CarregarXml(entradaAba).Descendants(nsPlanilha + "row"))
            {
                var celulas = new List<string>();
                foreach (var celula in linhaXml.Elements(nsPlanilha + "c"))
                {
                    // O Excel não grava células vazias. A referência ("C5") diz a coluna,
                    // então preenchemos com "" as que ficaram faltando antes dela.
                    string? referencia = (string?)celula.Attribute("r");
                    if (referencia != null)
                    {
                        int coluna = NumeroDaColuna(referencia);
                        while (celulas.Count < coluna - 1) celulas.Add("");
                    }
                    celulas.Add(ValorDaCelula(celula, textos));
                }
                // Só guarda linhas que tenham algum conteúdo.
                if (celulas.Any(v => v != "")) linhas.Add(celulas.ToArray());
            }
            planilhas.Add(new Planilha(nome, linhas));
        }
        return planilhas;
    }

    // Transforma as abas em texto corrido (usado para contar palavras e no anexo).
    public static string PlanilhasParaTexto(List<Planilha> planilhas)
    {
        return string.Join(Environment.NewLine + Environment.NewLine, planilhas.Select(p =>
            $"[Aba: {p.Nome}]" + Environment.NewLine +
            string.Join(Environment.NewLine, p.Linhas.Select(l => string.Join("; ", l)))));
    }

    // Lê o valor de uma célula conforme o tipo dela (atributo "t").
    static string ValorDaCelula(XElement celula, List<string> textos)
    {
        string tipo = (string?)celula.Attribute("t") ?? "";
        string valor = (string?)celula.Element(nsPlanilha + "v") ?? "";

        return tipo switch
        {
            "s" => int.TryParse(valor, out int i) && i < textos.Count ? textos[i] : "",  // texto compartilhado
            "inlineStr" => string.Concat(celula.Descendants(nsPlanilha + "t").Select(t => t.Value)), // texto direto
            "b" => valor == "1" ? "VERDADEIRO" : "FALSO",                                  // verdadeiro/falso
            _ => FormatarNumero(valor)                                                    // número (ou fórmula)
        };
    }

    // O Excel grava números no padrão americano ("1234.5"). Mostramos no brasileiro ("1234,5").
    static string FormatarNumero(string valor)
    {
        if (double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out double numero))
            return Math.Round(numero, 10).ToString(CultureInfo.GetCultureInfo("pt-BR"));
        return valor;
    }

    // Converte a letra da coluna em número: "A5" -> 1, "C5" -> 3, "AA5" -> 27.
    // Funciona como contar em "base 26": cada letra a mais multiplica por 26.
    static int NumeroDaColuna(string referencia)
    {
        int coluna = 0;
        foreach (char letra in referencia.TakeWhile(char.IsLetter))
            coluna = coluna * 26 + (char.ToUpper(letra) - 'A' + 1);
        return coluna;
    }

    static XDocument CarregarXml(ZipArchiveEntry entrada)
    {
        using var fluxo = entrada.Open();
        return XDocument.Load(fluxo);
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
