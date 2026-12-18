// ============================================================
//  RelatorioLista
//  Relatório de LISTA de arquivos: nomes, tamanhos, tipos,
//  os 10 maiores e um CSV para abrir no Excel.
// ============================================================
static class RelatorioLista
{
    public static void Gerar(string pasta, bool incluirSubpastas, HashSet<string> filtro)
    {
        // 1) LER OS ARQUIVOS
        // EnumerationOptions são as "configurações" da busca:
        //  - RecurseSubdirectories: entra nas subpastas (e nas subpastas delas...)
        //  - IgnoreInaccessible: pula pastas sem permissão em vez de dar erro
        var opcoes = new EnumerationOptions
        {
            RecurseSubdirectories = incluirSubpastas,
            IgnoreInaccessible = true
        };

        // DirectoryInfo representa uma pasta; GetFiles devolve a lista de arquivos dela.
        var info = new DirectoryInfo(pasta);
        // .Where(...) é um filtro: só fica quem passar no teste.
        FileInfo[] arquivos = info.GetFiles("*", opcoes)
            .Where(a => !RelatorioConteudo.EhRelatorioGerado(a))   // sem os relatórios que geramos antes
            .Where(a => FiltroDeTipos.Aceita(filtro, a))           // só os tipos escolhidos
            .ToArray();

        Console.WriteLine();
        Console.WriteLine($"Relatório da pasta: {pasta}");
        Console.WriteLine($"Subpastas incluídas: {(incluirSubpastas ? "sim" : "não")}");
        Console.WriteLine($"Tipos incluídos: {FiltroDeTipos.Descrever(filtro)}");
        Console.WriteLine($"Total de arquivos: {arquivos.Length}");
        Console.WriteLine(new string('-', 80));

        // 2) MOSTRAR CADA ARQUIVO
        // "foreach" repete o bloco uma vez para cada arquivo da lista.
        // {valor,-50} = alinha à esquerda ocupando 50 caracteres (deixa em colunas).
        // Path.GetRelativePath mostra o caminho a partir da pasta escolhida,
        // ex.: "fotos\ferias\praia.jpg" em vez do caminho completo enorme.
        Console.WriteLine($"{"Arquivo",-50} {"Tamanho",12} {"Modificado em",20}");
        foreach (FileInfo arquivo in arquivos)
        {
            string caminhoRelativo = Path.GetRelativePath(pasta, arquivo.FullName);
            Console.WriteLine($"{Encurtar(caminhoRelativo, 50),-50} {FormatarTamanho(arquivo.Length),12} {arquivo.LastWriteTime,20:dd/MM/yyyy HH:mm}");
        }

        // 3) RESUMO POR EXTENSÃO (.pdf, .docx, ...)
        // Aqui usamos LINQ: um jeito de "perguntar coisas" para uma lista.
        // GroupBy junta os arquivos com a mesma extensão.
        Console.WriteLine();
        Console.WriteLine("Resumo por tipo:");
        var grupos = arquivos
            .GroupBy(a => string.IsNullOrEmpty(a.Extension) ? "(sem extensão)" : a.Extension.ToLower())
            .OrderByDescending(g => g.Count());

        foreach (var grupo in grupos)
        {
            long tamanhoTotal = grupo.Sum(a => a.Length);
            Console.WriteLine($"  {grupo.Key,-15} {grupo.Count(),5} arquivo(s)   {FormatarTamanho(tamanhoTotal),12}");
        }

        // 4) OS 10 MAIORES ARQUIVOS
        // OrderByDescending ordena do maior para o menor tamanho.
        // Take(10) pega só os 10 primeiros (se houver menos, pega todos).
        Console.WriteLine();
        Console.WriteLine("Os 10 maiores arquivos:");
        var maiores = arquivos
            .OrderByDescending(a => a.Length)
            .Take(10)
            .ToList();

        // "posicao" é um contador: começa em 1 e soma 1 a cada volta (posicao++).
        int posicao = 1;
        foreach (FileInfo arquivo in maiores)
        {
            string caminhoRelativo = Path.GetRelativePath(pasta, arquivo.FullName);
            Console.WriteLine($"  {posicao,2}. {Encurtar(caminhoRelativo, 50),-50} {FormatarTamanho(arquivo.Length),12}");
            posicao++;
        }

        // Quanto esses 10 representam do total? Bom para saber onde está o espaço.
        long totalGeral = arquivos.Sum(a => a.Length);
        long totalMaiores = maiores.Sum(a => a.Length);
        if (totalGeral > 0)
        {
            double percentual = (double)totalMaiores / totalGeral * 100;
            Console.WriteLine($"  Esses arquivos somam {FormatarTamanho(totalMaiores)} de {FormatarTamanho(totalGeral)} ({percentual:0.#}% do total).");
        }

        // O mesmo "carimbo" de data e hora nos dois arquivos (CSV e HTML),
        // para ficar claro que são do mesmo relatório.
        string carimbo = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        // 5) SALVAR O RELATÓRIO EM CSV (abre no Excel)
        string caminhoCsv = Path.Combine(pasta, $"relatorio_{carimbo}.csv");
        var linhas = new List<string> { "Nome;Pasta;Extensao;TamanhoBytes;ModificadoEm" };
        foreach (FileInfo arquivo in arquivos)
        {
            // Pasta onde o arquivo está, relativa à pasta escolhida ("." = a própria pasta).
            string subpasta = Path.GetRelativePath(pasta, arquivo.DirectoryName!);
            linhas.Add($"{arquivo.Name};{subpasta};{arquivo.Extension};{arquivo.Length};{arquivo.LastWriteTime:dd/MM/yyyy HH:mm}");
        }
        File.WriteAllLines(caminhoCsv, linhas, System.Text.Encoding.UTF8);

        // 6) SALVAR O RELATÓRIO EM HTML (para ver no navegador ou apresentar)
        string caminhoHtml = Path.Combine(pasta, $"relatorio_{carimbo}.html");
        File.WriteAllText(caminhoHtml, MontarHtml(pasta, arquivos, incluirSubpastas, filtro), System.Text.Encoding.UTF8);

        Console.WriteLine();
        Console.WriteLine($"Relatório salvo em: {caminhoCsv}");
        Console.WriteLine($"Relatório salvo em: {caminhoHtml}");
        HtmlComum.PerguntarSeAbre(caminhoHtml);
    }

    // ============================================================
    //  RELATÓRIO EM HTML
    //  Mesmas informações da tela, organizadas em cartões e tabelas.
    //  "internal" para os testes poderem conferir o HTML gerado.
    // ============================================================
    static readonly System.Globalization.CultureInfo Brasil = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");

    internal static string MontarHtml(string pasta, FileInfo[] arquivos, bool incluirSubpastas, HashSet<string> filtro)
    {
        static string H(string s) => HtmlComum.H(s);
        string Relativo(FileInfo a) => Path.GetRelativePath(pasta, a.FullName);
        // Valores muito pequenos (mas maiores que zero) aparecem como "< 0,1%", e não "0%".
        static string Percentual(double valor) =>
            valor > 0 && valor < 0.1 ? "&lt; 0,1%" : valor.ToString("0.#", Brasil) + "%";

        long totalGeral = arquivos.Sum(a => a.Length);
        var sb = new System.Text.StringBuilder();

        sb.Append(HtmlComum.Inicio("Relatório de Arquivos", new DirectoryInfo(pasta).Name,
            $"Pasta: {pasta}",
            $"Subpastas incluídas: {(incluirSubpastas ? "sim" : "não")}",
            $"Tipos incluídos: {FiltroDeTipos.Descrever(filtro)}"));

        if (arquivos.Length == 0)
        {
            sb.Append("<p class=\"aviso\">Nenhum arquivo encontrado com essas opções.</p>");
            sb.Append(HtmlComum.Fim());
            return sb.ToString();
        }

        // ---------- CARTÕES ----------
        var grupos = arquivos
            .GroupBy(a => string.IsNullOrEmpty(a.Extension) ? "(sem extensão)" : a.Extension.ToLower())
            .Select(g => (Tipo: g.Key, Quantidade: g.Count(), Tamanho: g.Sum(a => a.Length)))
            .OrderByDescending(g => g.Tamanho)
            .ToList();
        var maior = arquivos.MaxBy(a => a.Length)!;

        sb.Append("<div class=\"cartoes\">");
        sb.Append(HtmlComum.Cartao(arquivos.Length.ToString("N0", Brasil), "arquivos"));
        sb.Append(HtmlComum.Cartao(FormatarTamanho(totalGeral), "tamanho total"));
        sb.Append(HtmlComum.Cartao(grupos.Count.ToString(), "tipos de arquivo"));
        sb.Append(HtmlComum.Cartao(FormatarTamanho(maior.Length), $"maior arquivo: {maior.Name}"));
        sb.Append("</div>");

        // ---------- ESPAÇO POR TIPO ----------
        // A barra mostra quanto cada tipo ocupa em relação ao tipo que mais ocupa.
        sb.Append("<h2>Espaço por tipo</h2><table class=\"larga\">");
        sb.Append("<tr><th>Tipo</th><th class=\"numero\">Arquivos</th><th class=\"numero\">Tamanho</th><th class=\"numero\">% do espaço</th><th></th></tr>");
        long maiorGrupo = Math.Max(1, grupos[0].Tamanho);
        foreach (var (tipo, quantidade, tamanho) in grupos)
        {
            double fatia = totalGeral > 0 ? (double)tamanho / totalGeral * 100 : 0;
            long largura = tamanho * 100 / maiorGrupo;
            sb.Append($"<tr><td>{H(tipo)}</td><td class=\"numero\">{quantidade}</td><td class=\"numero\">{FormatarTamanho(tamanho)}</td>");
            sb.Append($"<td class=\"numero\">{Percentual(fatia)}</td><td class=\"barra-celula\"><span style=\"width:{largura}%\"></span></td></tr>");
        }
        sb.Append("</table>");

        // ---------- 10 MAIORES ----------
        var maiores = arquivos.OrderByDescending(a => a.Length).Take(10).ToList();
        long totalMaiores = maiores.Sum(a => a.Length);
        sb.Append($"<h2>Os {maiores.Count} maiores arquivos</h2><table class=\"larga\">");
        sb.Append("<tr><th class=\"numero\">#</th><th>Arquivo</th><th class=\"numero\">Tamanho</th><th class=\"numero\">% do total</th></tr>");
        int posicao = 1;
        foreach (var arquivo in maiores)
        {
            double fatia = totalGeral > 0 ? (double)arquivo.Length / totalGeral * 100 : 0;
            sb.Append($"<tr><td class=\"numero\">{posicao}</td><td class=\"nome\">{H(Relativo(arquivo))}</td>");
            sb.Append($"<td class=\"numero\">{FormatarTamanho(arquivo.Length)}</td><td class=\"numero\">{Percentual(fatia)}</td></tr>");
            posicao++;
        }
        sb.Append("</table>");
        if (totalGeral > 0)
        {
            double fatiaMaiores = (double)totalMaiores / totalGeral * 100;
            sb.Append($"<p>Esses arquivos somam <b>{FormatarTamanho(totalMaiores)}</b> de {FormatarTamanho(totalGeral)} ({Percentual(fatiaMaiores)} do total).</p>");
        }

        // ---------- LISTA COMPLETA ----------
        // Fica dentro de <details> (fechado), porque pode ter milhares de linhas.
        sb.Append($"<h2>Todos os arquivos</h2><details><summary>Mostrar a lista completa ({arquivos.Length.ToString("N0", Brasil)} arquivos)</summary>");
        sb.Append("<table class=\"larga\"><tr><th>Arquivo</th><th class=\"numero\">Tamanho</th><th class=\"numero\">Modificado em</th></tr>");
        foreach (var arquivo in arquivos.OrderBy(a => Relativo(a), StringComparer.OrdinalIgnoreCase))
        {
            sb.Append($"<tr><td class=\"nome\">{H(Relativo(arquivo))}</td><td class=\"numero\">{FormatarTamanho(arquivo.Length)}</td>");
            sb.Append($"<td class=\"numero\">{arquivo.LastWriteTime.ToString("dd/MM/yyyy HH:mm", Brasil)}</td></tr>");
        }
        sb.Append("</table></details>");

        sb.Append(HtmlComum.Fim());
        return sb.ToString();
    }

    // ============================================================
    //  FUNÇÕES AUXILIARES
    // ============================================================

    // Transforma bytes em algo legível: 1536 -> "1,5 KB"
    internal static string FormatarTamanho(long bytes)
    {
        string[] unidades = { "B", "KB", "MB", "GB", "TB" };
        double tamanho = bytes;
        int i = 0;
        while (tamanho >= 1024 && i < unidades.Length - 1)
        {
            tamanho /= 1024;
            i++;
        }
        // Formato brasileiro fixo (vírgula decimal), seja qual for o idioma do Windows.
        return tamanho.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + " " + unidades[i];
    }

    // Corta nomes muito longos para não bagunçar as colunas.
    internal static string Encurtar(string texto, int maximo)
    {
        return texto.Length <= maximo ? texto : texto[..(maximo - 3)] + "...";
    }
}
