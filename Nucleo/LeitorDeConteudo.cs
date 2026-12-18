// ============================================================
//  LeitorDeConteudo
//  Sabe abrir cada tipo de arquivo e devolver o TEXTO de dentro dele.
// ============================================================
using System.Globalization;     // para formatar números no padrão brasileiro (1234,5)
using System.IO.Compression;   // para abrir arquivos .zip (o .docx e o .xlsx são zips!)
using System.Text.RegularExpressions; // Regex: procurar padrões em textos
using System.Xml.Linq;         // para ler XML
using UglyToad.PdfPig;         // biblioteca PdfPig, que lê PDFs

// Uma aba de planilha: o nome dela e suas linhas (cada linha é uma lista de células).
public record Planilha(string Nome, List<string[]> Linhas);

// "enum" é uma lista fechada de opções com nome.
// Fica muito mais legível escrever TipoDeData.Hora do que usar números soltos (0, 1, 2...).
public enum TipoDeData { NaoEData, Data, Hora, DataHora }

// "static class" = uma classe que só agrupa funções; não precisamos criar objetos dela.
public static class LeitorDeConteudo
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
    // Padrão brasileiro (vírgula decimal, data dd/MM/yyyy), usado sempre,
    // seja qual for o idioma do Windows. Sem isso, num Windows em alemão
    // a data sairia "15.12.2025" e, em inglês, o número sairia "1234.5".
    static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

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

        // 3) Descobre quais estilos de célula são datas/horas (ver LerFormatosDeData).
        List<TipoDeData> estilos = LerFormatosDeData(zip);

        // Detalhe raro: planilhas antigas do Excel para Mac contam os dias a partir de 1904,
        // e não de 1900. O workbook.xml avisa isso com date1904="1".
        var workbook = CarregarXml(zip.GetEntry("xl/workbook.xml")!);
        string? data1904 = (string?)workbook.Descendants(nsPlanilha + "workbookPr").FirstOrDefault()?.Attribute("date1904");
        bool usa1904 = data1904 == "1" || data1904 == "true";

        // 4) Percorre as abas na ordem em que aparecem no Excel.
        var planilhas = new List<Planilha>();
        foreach (var aba in workbook.Descendants(nsPlanilha + "sheet"))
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
                    celulas.Add(ValorDaCelula(celula, textos, estilos, usa1904));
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
    static string ValorDaCelula(XElement celula, List<string> textos, List<TipoDeData> estilos, bool usa1904)
    {
        string tipo = (string?)celula.Attribute("t") ?? "";
        string valor = (string?)celula.Element(nsPlanilha + "v") ?? "";

        // O atributo "s" diz qual estilo (formatação) a célula usa. Se for de data, convertemos.
        TipoDeData tipoDeData = TipoDeData.NaoEData;
        if (int.TryParse((string?)celula.Attribute("s"), out int estilo) && estilo < estilos.Count)
            tipoDeData = estilos[estilo];

        return tipo switch
        {
            "s" => int.TryParse(valor, out int i) && i < textos.Count ? textos[i] : "",  // texto compartilhado
            "inlineStr" => string.Concat(celula.Descendants(nsPlanilha + "t").Select(t => t.Value)), // texto direto
            "b" => valor == "1" ? "VERDADEIRO" : "FALSO",                                  // verdadeiro/falso
            _ when tipoDeData != TipoDeData.NaoEData => FormatarData(valor, tipoDeData, usa1904), // número que é data
            _ => FormatarNumero(valor)                                                    // número (ou fórmula)
        };
    }

    // ============================================================
    //  DATAS NO EXCEL
    //  O Excel guarda datas como NÚMEROS: a quantidade de dias desde 1900.
    //    46006    = 15/12/2025
    //    46006,5  = 15/12/2025 12:00 (a parte depois da vírgula é a fração do dia)
    //    0,75     = 18:00 (só hora: 3/4 do dia)
    //  O que diz "mostre como data" é o FORMATO da célula, guardado em xl/styles.xml:
    //    <numFmts>  formatos personalizados, ex.: id 164 = "dd/mm/yyyy hh:mm"
    //    <cellXfs>  a lista de estilos; cada célula aponta para um deles (atributo s="2")
    //               e cada estilo aponta para um formato (numFmtId="14").
    // ============================================================
    static List<TipoDeData> LerFormatosDeData(ZipArchive zip)
    {
        var entrada = zip.GetEntry("xl/styles.xml");
        if (entrada == null) return new List<TipoDeData>();
        var estilosXml = CarregarXml(entrada);

        // Formatos personalizados: id -> código do formato.
        var personalizados = estilosXml.Descendants(nsPlanilha + "numFmt")
            .ToDictionary(f => (int)f.Attribute("numFmtId")!, f => (string?)f.Attribute("formatCode") ?? "");

        // Para cada estilo da lista <cellXfs>, descobre se é data, hora ou nada.
        var cellXfs = estilosXml.Descendants(nsPlanilha + "cellXfs").FirstOrDefault();
        if (cellXfs == null) return new List<TipoDeData>();

        return cellXfs.Elements(nsPlanilha + "xf").Select(xf =>
        {
            int id = (int?)xf.Attribute("numFmtId") ?? 0;
            return personalizados.TryGetValue(id, out string? codigo)
                ? ClassificarFormatoPersonalizado(codigo)
                : ClassificarFormatoPronto(id);
        }).ToList();
    }

    // Formatos que já vêm prontos no Excel têm números fixos (definidos pela Microsoft).
    internal static TipoDeData ClassificarFormatoPronto(int id) => id switch
    {
        >= 14 and <= 17 => TipoDeData.Data,        // ex.: 14 = data curta (15/12/2025)
        >= 18 and <= 21 => TipoDeData.Hora,        // ex.: 20 = 18:00
        22              => TipoDeData.DataHora,    // data e hora
        >= 45 and <= 47 => TipoDeData.Hora,        // minutos:segundos
        >= 27 and <= 36 or >= 50 and <= 58 => TipoDeData.Data, // datas de idiomas asiáticos
        _ => TipoDeData.NaoEData
    };

    // Formatos personalizados: olhamos o código do formato.
    // Tem "d" ou "y" (dia/ano)? É data. Tem "h" ou "s" (hora/segundo)? É hora.
    // Antes, removemos textos entre aspas ("dias") e entre colchetes ([Red]),
    // senão o "d" de "dias" faria um número comum parecer data.
    internal static TipoDeData ClassificarFormatoPersonalizado(string codigo)
    {
        string limpo = Regex.Replace(codigo, "\"[^\"]*\"|\\[[^\\]]*\\]|\\\\.", "").ToLower();
        bool temData = limpo.Contains('d') || limpo.Contains('y');
        bool temHora = limpo.Contains('h') || limpo.Contains('s');

        if (temData && temHora) return TipoDeData.DataHora;
        if (temData) return TipoDeData.Data;
        if (temHora) return TipoDeData.Hora;
        return TipoDeData.NaoEData;
    }

    internal static string FormatarData(string valor, TipoDeData tipo, bool usa1904)
    {
        if (!double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out double dias))
            return valor;
        if (usa1904) dias += 1462; // diferença entre os dois "pontos de partida"

        // FromOADate converte o "número de dias" do Excel em DateTime (data do C#).
        // try/catch: um número absurdo (fora do intervalo de datas) não deve derrubar o programa.
        try
        {
            DateTime data = DateTime.FromOADate(dias);
            return tipo switch
            {
                TipoDeData.Data => data.ToString("dd/MM/yyyy", Brasil),
                TipoDeData.Hora => data.ToString("HH:mm", Brasil),
                _ => data.ToString("dd/MM/yyyy HH:mm", Brasil)
            };
        }
        catch (ArgumentException)
        {
            return FormatarNumero(valor);
        }
    }

    // O Excel grava números no padrão americano ("1234.5"). Mostramos no brasileiro ("1234,5").
    internal static string FormatarNumero(string valor)
    {
        if (double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out double numero))
            return Math.Round(numero, 10).ToString(Brasil);
        return valor;
    }

    // Converte a letra da coluna em número: "A5" -> 1, "C5" -> 3, "AA5" -> 27.
    // Funciona como contar em "base 26": cada letra a mais multiplica por 26.
    internal static int NumeroDaColuna(string referencia)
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
            return utf8Rigoroso.GetString(bytes).TrimStart('\uFEFF'); // remove a "marca" BOM, se houver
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
