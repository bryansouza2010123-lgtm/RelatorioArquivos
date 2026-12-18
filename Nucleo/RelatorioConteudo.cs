// ============================================================
//  RelatorioConteudo
//  Lê o conteúdo de todos os documentos de uma pasta, analisa
//  e gera um relatório em HTML pronto para apresentar.
// ============================================================
using System.Text;                      // StringBuilder
using System.Text.RegularExpressions;   // Regex: procurar padrões em textos

// "record" é um jeito curto de criar um "molde" de dados.
// Cada Documento guarda as informações de um arquivo já analisado.
record Documento(
    string Nome,
    string Tipo,
    string Texto,
    int Palavras,
    List<(string Palavra, int Vezes)> Temas,
    string Destaque,
    List<Planilha>? Planilhas);   // só preenchido para arquivos Excel

// O que o relatório de conteúdo devolve para quem chamou (console ou janela).
public record ResultadoConteudo(
    string? CaminhoHtml,     // null quando nenhum documento pôde ser lido
    int DocumentosLidos,
    string Resumo);          // texto pronto para mostrar ao usuário

public static class RelatorioConteudo
{
    // Palavras muito comuns que não dizem nada sobre o assunto ("de", "que", "para"...).
    // Elas são ignoradas na contagem de temas.
    static readonly HashSet<string> PalavrasIgnoradas = new(StringComparer.OrdinalIgnoreCase)
    {
        "a","o","e","é","de","do","da","dos","das","em","no","na","nos","nas","um","uma","uns","umas",
        "que","para","por","com","sem","se","ao","aos","à","às","os","as","como","mais","mas","ou",
        "foi","ser","são","está","estão","tem","têm","ter","seu","sua","seus","suas","ele","ela","eles",
        "elas","isso","isto","este","esta","esse","essa","pelo","pela","pelos","pelas","também","já",
        "não","sim","muito","muita","quando","onde","qual","quais","sobre","entre","até","após","cada",
        "foram","será","pode","podem","deve","devem","nosso","nossa","verdadeiro","falso","the","and","for","with","that",
        "this","are","was","from","you","your","not","have","has"
    };

    // Diz se um arquivo é um relatório gerado por este programa.
    // A Regex confere o formato exato do nome: relatorio_AAAAMMDD_HHMMSS.csv
    // ou relatorio_conteudo_AAAAMMDD_HHMMSS.html. (\d{8} = 8 dígitos)
    // Assim, um documento seu chamado "relatorio_anual.docx" NÃO é ignorado.
    public static bool EhRelatorioGerado(FileInfo arquivo)
    {
        return Regex.IsMatch(arquivo.Name, @"^relatorio_(conteudo_)?\d{8}_\d{6}\.(csv|html)$");
    }

    // "progresso" é uma FUNÇÃO recebida como parâmetro (Action<string>).
    // A cada passo chamamos progresso("Lendo X..."), e quem chamou decide onde
    // mostrar: o console imprime na tela, a janela escreve na caixa de mensagens.
    // O "?" e o "= null" deixam esse parâmetro opcional (os testes não precisam dele).
    public static ResultadoConteudo Gerar(string pasta, bool incluirSubpastas, HashSet<string> filtro,
        Action<string>? progresso = null)
    {
        var resumo = new StringBuilder();

        // Se o filtro pediu um tipo que este relatório não sabe ler (ex.: .png), avisamos logo.
        var naoSuportados = filtro.Where(e => !LeitorDeConteudo.ExtensoesSuportadas.Contains(e)).ToList();
        if (naoSuportados.Count > 0)
            resumo.AppendLine($"Aviso: o relatório de conteúdo não lê {string.Join(", ", naoSuportados)}. Esses arquivos foram ignorados.");

        // ---------- 1) ENCONTRAR OS DOCUMENTOS ----------
        var opcoes = new EnumerationOptions { RecurseSubdirectories = incluirSubpastas, IgnoreInaccessible = true };
        var todos = new DirectoryInfo(pasta).GetFiles("*", opcoes)
            .Where(a => !EhRelatorioGerado(a))             // não ler nossos próprios relatórios
            .Where(a => FiltroDeTipos.Aceita(filtro, a))   // só os tipos escolhidos
            .ToList();

        var suportados = todos.Where(a => LeitorDeConteudo.ExtensoesSuportadas.Contains(a.Extension)).ToList();
        var ignorados = todos.Except(suportados).Select(a => a.Name).ToList();
        var comErro = new List<string>();

        // ---------- 2) LER E ANALISAR CADA UM ----------
        var documentos = new List<Documento>();
        foreach (var arquivo in suportados)
        {
            // "?.Invoke": só chama se alguém passou uma função de progresso.
            progresso?.Invoke($"Lendo {arquivo.Name}...");
            // try/catch: "tente fazer isso; se der erro, não pare o programa, faça aquilo".
            // Um PDF corrompido, por exemplo, não deve derrubar o relatório inteiro.
            try
            {
                // Para Excel, guardamos também as abas, para mostrar como tabelas.
                // "null" significa "não tem" (os outros tipos não têm abas).
                List<Planilha>? planilhas = null;
                string texto;
                if (arquivo.Extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    planilhas = LeitorDeConteudo.LerPlanilhasExcel(arquivo.FullName);
                    texto = LeitorDeConteudo.PlanilhasParaTexto(planilhas);
                }
                else
                {
                    texto = LeitorDeConteudo.LerTexto(arquivo);
                }
                List<string> palavras = ExtrairPalavras(texto);
                documentos.Add(new Documento(
                    Nome: Path.GetRelativePath(pasta, arquivo.FullName),
                    Tipo: arquivo.Extension.TrimStart('.').ToUpper(),
                    Texto: texto,
                    Palavras: palavras.Count,
                    Temas: ContarTemas(palavras, 5),
                    Destaque: ExtrairDestaque(texto),
                    Planilhas: planilhas));
            }
            catch (Exception erro)
            {
                comErro.Add($"{arquivo.Name} ({erro.Message})");
            }
        }

        if (documentos.Count == 0)
        {
            resumo.AppendLine($"Nenhum documento legível foi encontrado nessa pasta (tipos lidos: {LeitorDeConteudo.TiposSuportadosTexto}; filtro: {FiltroDeTipos.Descrever(filtro)}).");
            return new ResultadoConteudo(null, 0, resumo.ToString());
        }

        // ---------- 3) MONTAR O HTML ----------
        string html = MontarHtml(pasta, documentos, ignorados, comErro, filtro);
        string caminho = Path.Combine(pasta, $"relatorio_conteudo_{DateTime.Now:yyyyMMdd_HHmmss}.html");
        File.WriteAllText(caminho, html, Encoding.UTF8);

        // ---------- 4) DEVOLVER O RESULTADO ----------
        resumo.AppendLine($"{documentos.Count} documento(s) analisado(s).");
        if (comErro.Count > 0)
            resumo.AppendLine($"{comErro.Count} arquivo(s) não puderam ser lidos (listados no relatório).");
        return new ResultadoConteudo(caminho, documentos.Count, resumo.ToString());
    }

    // ============================================================
    //  ANÁLISE DE TEXTO
    // ============================================================

    // Separa o texto em palavras.
    // A Regex \p{L}+ significa "uma ou mais letras seguidas" (inclui acentos: ç, ã, é...).
    internal static List<string> ExtrairPalavras(string texto)
    {
        return Regex.Matches(texto, @"\p{L}+")
            .Select(m => m.Value.ToLower())
            .ToList();
    }

    // Conta quais palavras mais aparecem, ignorando as muito comuns e as muito curtas.
    internal static List<(string, int)> ContarTemas(List<string> palavras, int quantidade)
    {
        return palavras
            .Where(p => p.Length >= 4 && !PalavrasIgnoradas.Contains(p))
            .GroupBy(p => p)
            .OrderByDescending(g => g.Count())
            .Take(quantidade)
            .Select(g => (g.Key, g.Count()))
            .ToList();
    }

    // Pega o começo do texto (umas 3 ou 4 frases) para servir de "destaque".
    internal static string ExtrairDestaque(string texto)
    {
        // Troca quebras de linha e espaços repetidos por um espaço só.
        string limpo = Regex.Replace(texto, @"\s+", " ").Trim();
        if (limpo.Length <= 400) return limpo;

        string corte = limpo[..400];
        int fimDaFrase = corte.LastIndexOf(". ");
        return fimDaFrase > 150 ? corte[..(fimDaFrase + 1)] : corte + "...";
    }

    // ============================================================
    //  MONTAGEM DO HTML
    //  StringBuilder é como um "caderno" onde vamos escrevendo o HTML aos poucos.
    // ============================================================
    static string MontarHtml(string pasta, List<Documento> docs, List<string> ignorados, List<string> comErro, HashSet<string> filtro)
    {
        // Atalho para proteger textos dentro do HTML (ex.: transforma "<" em "&lt;").
        static string H(string s) => HtmlComum.H(s);

        int totalPalavras = docs.Sum(d => d.Palavras);
        int minutosLeitura = Math.Max(1, (int)Math.Round(totalPalavras / 200.0)); // ~200 palavras por minuto
        var temasGerais = ContarTemas(docs.SelectMany(d => ExtrairPalavras(d.Texto)).ToList(), 15);
        var porTipo = docs.GroupBy(d => d.Tipo).OrderByDescending(g => g.Count())
            .Select(g => $"{g.Count()} {g.Key}").ToList();
        var maior = docs.OrderByDescending(d => d.Palavras).First();

        var sb = new StringBuilder();
        // Início da página e cartões: partes comuns, que ficam em HtmlComum.cs.
        sb.Append(HtmlComum.Inicio("Relatório de Conteúdo", new DirectoryInfo(pasta).Name,
            $"Pasta: {pasta}", $"Tipos incluídos: {FiltroDeTipos.Descrever(filtro)}"));
        sb.Append("<div class=\"cartoes\">");
        sb.Append(HtmlComum.Cartao(docs.Count.ToString(), "documentos analisados"));
        sb.Append(HtmlComum.Cartao(totalPalavras.ToString("N0"), "palavras no total"));
        sb.Append(HtmlComum.Cartao($"~{minutosLeitura} min", "tempo de leitura"));
        sb.Append(HtmlComum.Cartao(porTipo.Count.ToString(), "tipos de arquivo"));
        sb.Append("</div>");

        sb.Append($$"""
            <h2>Resumo executivo</h2>
            <div class="resumo">
              Foram analisados <b>{{docs.Count}} documentos</b> ({{H(string.Join(", ", porTipo))}}),
              somando <b>{{totalPalavras:N0}} palavras</b>, o equivalente a cerca de {{minutosLeitura}} minuto(s) de leitura.
              Os assuntos que mais aparecem são <b>{{H(string.Join(", ", temasGerais.Take(5).Select(t => t.Item1)))}}</b>.
              O documento mais extenso é <b>{{H(maior.Nome)}}</b>, com {{maior.Palavras:N0}} palavras.
            </div>

            <h2>Principais temas</h2>
            """);

        // Barras dos temas: a maior palavra ocupa 100% e as outras ficam proporcionais.
        int maximo = temasGerais.Count > 0 ? temasGerais[0].Item2 : 1;
        foreach (var (palavra, vezes) in temasGerais)
        {
            int largura = vezes * 100 / maximo;
            sb.Append($"""<div class="tema"><span class="nome">{H(palavra)}</span><span class="trilho"><span class="barra" style="width:{largura}%"></span></span><span class="vezes">{vezes}x</span></div>""");
        }

        sb.Append("<h2>Documentos</h2>");
        foreach (var doc in docs)
        {
            sb.Append($"""<div class="doc"><h3>{H(doc.Nome)}</h3>""");
            sb.Append($"""<span class="selo">{H(doc.Tipo)}</span><span class="selo">{doc.Palavras:N0} palavras</span>""");
            if (doc.Temas.Count > 0)
                sb.Append($"<p><b>Temas:</b> {H(string.Join(", ", doc.Temas.Select(t => t.Palavra)))}</p>");

            // CSV ganha uma prévia em tabela; os outros, um trecho de destaque.
            if (doc.Planilhas != null)
            {
                // Excel: uma tabela para cada aba.
                foreach (var aba in doc.Planilhas)
                {
                    sb.Append($"<h4>Aba: {H(aba.Nome)}</h4>");
                    sb.Append(TabelaHtml(aba.Linhas));
                }
            }
            else if (doc.Tipo == "CSV")
                sb.Append(TabelaCsv(doc.Texto));
            else if (doc.Destaque.Length > 0)
                sb.Append($"""<p class="destaque">{H(doc.Destaque)}</p>""");
            sb.Append("</div>");
        }

        sb.Append("<h2>Anexo: conteúdo completo</h2><p>Clique em um documento para ver o texto inteiro.</p>");
        foreach (var doc in docs)
            sb.Append($"<details><summary>{H(doc.Nome)}</summary><pre>{H(doc.Texto)}</pre></details>");

        if (ignorados.Count > 0 || comErro.Count > 0)
        {
            sb.Append("<h2>Observações</h2>");
            if (ignorados.Count > 0)
                sb.Append($"""<p class="aviso">Arquivos ignorados (tipo não suportado): {H(string.Join(", ", ignorados))}</p>""");
            if (comErro.Count > 0)
                sb.Append($"""<p class="aviso">Arquivos que não puderam ser lidos: {H(string.Join("; ", comErro))}</p>""");
        }

        sb.Append(HtmlComum.Fim());
        return sb.ToString();
    }

    // Transforma o texto de um CSV em linhas e células, e mostra como tabela.
    // Simplificação: não trata vírgulas dentro de aspas.
    static string TabelaCsv(string texto)
    {
        var linhas = texto.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r')).ToList();
        if (linhas.Count == 0) return "";

        // Descobre o separador: o que aparecer mais na primeira linha, ";" ou ",".
        char sep = linhas[0].Count(c => c == ';') >= linhas[0].Count(c => c == ',') ? ';' : ',';
        return TabelaHtml(linhas.Select(l => l.Split(sep)).ToList());
    }

    // Monta uma tabela HTML com o cabeçalho e as 5 primeiras linhas de dados.
    // Serve tanto para CSV quanto para cada aba do Excel: escrevemos uma vez, usamos duas.
    static string TabelaHtml(List<string[]> linhas)
    {
        static string H(string s) => HtmlComum.H(s);
        if (linhas.Count == 0) return "<p><i>(sem dados)</i></p>";

        var cabecalho = linhas[0];
        // Algumas linhas podem ter mais ou menos células; usamos a maior largura.
        int colunas = linhas.Take(6).Max(l => l.Length);

        var sb = new StringBuilder();
        sb.Append($"<p><b>{linhas.Count - 1}</b> linha(s) de dados e <b>{cabecalho.Length}</b> coluna(s): {H(string.Join(", ", cabecalho.Where(c => c != "")))}</p>");
        sb.Append("<table><tr>");
        for (int i = 0; i < colunas; i++)
            sb.Append($"<th>{H(i < cabecalho.Length ? cabecalho[i] : "")}</th>");
        sb.Append("</tr>");
        foreach (var linha in linhas.Skip(1).Take(5))
        {
            sb.Append("<tr>");
            for (int i = 0; i < colunas; i++)
                sb.Append($"<td>{H(i < linha.Length ? linha[i] : "")}</td>");
            sb.Append("</tr>");
        }
        sb.Append("</table>");
        if (linhas.Count > 6) sb.Append($"<p><i>... e mais {linhas.Count - 6} linha(s).</i></p>");
        return sb.ToString();
    }
}
