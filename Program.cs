// ============================================================
//  RelatorioArquivos
//  Programa principal: mostra o MENU e chama o relatório escolhido.
//  Cada relatório fica no seu próprio arquivo:
//    RelatorioLista.cs     -> lista de arquivos (nomes, tamanhos, CSV)
//    RelatorioConteudo.cs  -> conteúdo dos documentos (HTML)
// ============================================================

// Usa o padrão brasileiro de números e datas em TODO o programa (telas, CSV e HTML),
// mesmo que o Windows esteja em outro idioma. Os testes em IdiomaDoComputadorTestes.cs
// mostraram que, sem isso, num Windows em alemão as datas saíam como "15.12.2025".
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");

// O console do Windows ainda usa por padrão uma codificação antiga (página de código 850).
// Sem isto, acentos podem sair trocados ("Relat�rio") e caminhos com acento
// (ex.: "Área de Trabalho") podem ser lidos errado. UTF-8 = padrão atual.
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

// Guarda a última pasta usada, para oferecer de novo na próxima volta do menu.
// Começa com a pasta Documentos.
string ultimaPasta = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

// "while (true)" = repetir PARA SEMPRE... até alguém dar "break" (sair do loop).
while (true)
{
    Console.WriteLine();
    Console.WriteLine("========== RelatorioArquivos ==========");
    Console.WriteLine("  1 - Lista de arquivos (nomes, tamanhos, tipos)");
    Console.WriteLine($"  2 - Conteúdo dos documentos (lê {LeitorDeConteudo.TiposSuportadosTexto} e gera HTML)");
    Console.WriteLine("  0 - Sair");
    Console.Write("Escolha: ");
    string? escolha = Console.ReadLine();

    // ReadLine devolve null quando não há mais nada para ler (ex.: a janela foi fechada).
    // Sem essa checagem, o loop ficaria girando para sempre.
    if (escolha == null || escolha.Trim() == "0")
        break;

    escolha = escolha.Trim();
    if (escolha != "1" && escolha != "2")
    {
        Console.WriteLine("Opção inválida. Digite 1, 2 ou 0.");
        continue; // volta para o começo do loop (mostra o menu de novo)
    }

    // PERGUNTAS COMUNS AOS DOIS RELATÓRIOS
    string? pasta = PerguntarPasta(ultimaPasta);
    if (pasta == null)
        continue; // pasta inválida: volta ao menu
    ultimaPasta = pasta;

    Console.Write("Incluir subpastas? (s/n): ");
    bool incluirSubpastas = Console.ReadLine()?.Trim().ToLower() == "s";

    HashSet<string> filtro = FiltroDeTipos.Perguntar(); // código em FiltroDeTipos.cs

    // GERAR O RELATÓRIO
    // try/catch: se algo der errado (ex.: sem permissão para salvar o arquivo),
    // mostramos o erro e voltamos ao menu, em vez de fechar o programa.
    try
    {
        if (escolha == "1")
            RelatorioLista.Gerar(pasta, incluirSubpastas, filtro);
        else
            RelatorioConteudo.Gerar(pasta, incluirSubpastas, filtro);
    }
    catch (Exception erro)
    {
        Console.WriteLine($"Não foi possível gerar o relatório: {erro.Message}");
    }
}

Console.WriteLine("Até mais!");


// ============================================================
//  FUNÇÕES AUXILIARES
// ============================================================

// Pergunta a pasta. Enter = usa a última pasta. Devolve null se a pasta não existir.
static string? PerguntarPasta(string padrao)
{
    Console.Write($"Caminho da pasta (Enter para usar {padrao}): ");
    string? entrada = Console.ReadLine();

    // Trim('"', ' ') tira aspas e espaços das pontas
    // (o Windows coloca aspas quando você usa "Copiar como caminho").
    string pasta = string.IsNullOrWhiteSpace(entrada) ? padrao : entrada.Trim('"', ' ');

    if (!Directory.Exists(pasta))
    {
        Console.WriteLine($"A pasta '{pasta}' não existe.");
        return null;
    }
    return pasta;
}
