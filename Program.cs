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

// 3) LER OS ARQUIVOS
// DirectoryInfo representa uma pasta; GetFiles devolve a lista de arquivos dela.
var info = new DirectoryInfo(pasta);
FileInfo[] arquivos = info.GetFiles();

Console.WriteLine();
Console.WriteLine($"Relatório da pasta: {pasta}");
Console.WriteLine($"Total de arquivos: {arquivos.Length}");
Console.WriteLine(new string('-', 80));

// 4) MOSTRAR CADA ARQUIVO
// "foreach" repete o bloco uma vez para cada arquivo da lista.
// {valor,-40} = alinha à esquerda ocupando 40 caracteres (deixa em colunas).
Console.WriteLine($"{"Nome",-40} {"Tamanho",12} {"Modificado em",20}");
foreach (FileInfo arquivo in arquivos)
{
    Console.WriteLine($"{Encurtar(arquivo.Name, 40),-40} {FormatarTamanho(arquivo.Length),12} {arquivo.LastWriteTime,20:dd/MM/yyyy HH:mm}");
}

// 5) RESUMO POR EXTENSÃO (.pdf, .docx, ...)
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

// 6) SALVAR O RELATÓRIO EM CSV (abre no Excel)
string caminhoCsv = Path.Combine(pasta, $"relatorio_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
var linhas = new List<string> { "Nome;Extensao;TamanhoBytes;ModificadoEm" };
foreach (FileInfo arquivo in arquivos)
{
    linhas.Add($"{arquivo.Name};{arquivo.Extension};{arquivo.Length};{arquivo.LastWriteTime:dd/MM/yyyy HH:mm}");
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
