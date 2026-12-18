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

        // 5) SALVAR O RELATÓRIO EM CSV (abre no Excel)
        string caminhoCsv = Path.Combine(pasta, $"relatorio_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        var linhas = new List<string> { "Nome;Pasta;Extensao;TamanhoBytes;ModificadoEm" };
        foreach (FileInfo arquivo in arquivos)
        {
            // Pasta onde o arquivo está, relativa à pasta escolhida ("." = a própria pasta).
            string subpasta = Path.GetRelativePath(pasta, arquivo.DirectoryName!);
            linhas.Add($"{arquivo.Name};{subpasta};{arquivo.Extension};{arquivo.Length};{arquivo.LastWriteTime:dd/MM/yyyy HH:mm}");
        }
        File.WriteAllLines(caminhoCsv, linhas, System.Text.Encoding.UTF8);

        Console.WriteLine();
        Console.WriteLine($"Relatório salvo em: {caminhoCsv}");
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
