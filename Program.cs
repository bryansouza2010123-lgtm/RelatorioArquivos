// ============================================================
//  RelatorioArquivos - versão 1
//  Objetivo: ler uma pasta e mostrar um relatório dos arquivos.
// ============================================================

// 1) PERGUNTAR A PASTA
// Console.Write escreve na tela sem pular linha.
// Console.ReadLine lê o que o usuário digitou e apertou Enter.
Console.Write("Digite o caminho da pasta (ou Enter para usar Documentos): ");
string? entrada = Console.ReadLine();

// "string?" = um texto que pode estar vazio (null).
// Se a pessoa só apertou Enter, usamos a pasta Documentos.
string pasta = string.IsNullOrWhiteSpace(entrada)
    ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
    : entrada.Trim('"', ' ');

// 2) VERIFICAR SE A PASTA EXISTE
if (!Directory.Exists(pasta))
{
    Console.WriteLine($"A pasta '{pasta}' não existe.");
    return; // encerra o programa
}

// 3) PERGUNTAR SE DEVE INCLUIR SUBPASTAS
// ToLower() deixa a resposta minúscula, assim "S" e "s" funcionam igual.
Console.Write("Incluir subpastas? (s/n): ");
bool incluirSubpastas = Console.ReadLine()?.Trim().ToLower() == "s";

// PERGUNTAR O FILTRO DE TIPOS (o código está em FiltroDeTipos.cs)
HashSet<string> filtro = FiltroDeTipos.Perguntar();

// MENU: QUAL RELATÓRIO GERAR?
Console.WriteLine();
Console.WriteLine("Qual relatório você quer?");
Console.WriteLine("  1 - Lista de arquivos (nomes, tamanhos, tipos)");
Console.WriteLine($"  2 - Conteúdo dos documentos (lê {LeitorDeConteudo.TiposSuportadosTexto} e gera HTML para apresentar)");
Console.Write("Escolha (1 ou 2): ");
if (Console.ReadLine()?.Trim() == "2")
{
    // O código desse relatório está no arquivo RelatorioConteudo.cs.
    RelatorioConteudo.Gerar(pasta, incluirSubpastas, filtro);
    return;
}
// Se não escolheu 2, segue com o relatório de lista de arquivos, como antes.

// 4) LER OS ARQUIVOS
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
// Aqui deixamos de fora os relatórios que este próprio programa gerou antes.
FileInfo[] arquivos = info.GetFiles("*", opcoes)
    .Where(a => !RelatorioConteudo.EhRelatorioGerado(a))
    .Where(a => FiltroDeTipos.Aceita(filtro, a))   // só os tipos escolhidos
    .ToArray();

Console.WriteLine();
Console.WriteLine($"Relatório da pasta: {pasta}");
Console.WriteLine($"Subpastas incluídas: {(incluirSubpastas ? "sim" : "não")}");
Console.WriteLine($"Tipos incluídos: {FiltroDeTipos.Descrever(filtro)}");
Console.WriteLine($"Total de arquivos: {arquivos.Length}");
Console.WriteLine(new string('-', 80));

// 5) MOSTRAR CADA ARQUIVO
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

// 6) RESUMO POR EXTENSÃO (.pdf, .docx, ...)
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

// 7) OS 10 MAIORES ARQUIVOS
// OrderByDescending ordena do maior para o menor tamanho.
// Take(10) pega só os 10 primeiros (se houver menos, pega todos).
Console.WriteLine();
Console.WriteLine("Os 10 maiores arquivos:");
var maiores = arquivos
    .OrderByDescending(a => a.Length)
    .Take(10);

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

// 8) SALVAR O RELATÓRIO EM CSV (abre no Excel)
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


// ============================================================
//  FUNÇÕES AUXILIARES
//  Uma função é um "pedaço de código com nome" que podemos reutilizar.
// ============================================================

// Transforma bytes em algo legível: 1536 -> "1,5 KB"
static string FormatarTamanho(long bytes)
{
    string[] unidades = { "B", "KB", "MB", "GB", "TB" };
    double tamanho = bytes;
    int i = 0;
    while (tamanho >= 1024 && i < unidades.Length - 1)
    {
        tamanho /= 1024;
        i++;
    }
    return $"{tamanho:0.#} {unidades[i]}";
}

// Corta nomes muito longos para não bagunçar as colunas.
static string Encurtar(string texto, int maximo)
{
    return texto.Length <= maximo ? texto : texto[..(maximo - 3)] + "...";
}
