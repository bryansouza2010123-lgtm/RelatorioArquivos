// ============================================================
//  RelatorioArquivos
//  Programa principal: mostra o MENU e chama o relatório escolhido.
//  Cada relatório fica no seu próprio arquivo:
//    RelatorioLista.cs     -> lista de arquivos (nomes, tamanhos, CSV)
//    RelatorioConteudo.cs  -> conteúdo dos documentos (HTML)
// ============================================================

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
