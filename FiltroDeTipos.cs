// ============================================================
//  FiltroDeTipos
//  Pergunta quais tipos de arquivo entram no relatório
//  e diz se um arquivo passa ou não pelo filtro.
//  Usado pelos dois relatórios (lista e conteúdo).
// ============================================================
static class FiltroDeTipos
{
    // Pergunta ao usuário e devolve as extensões escolhidas.
    // Conjunto VAZIO significa "sem filtro": todos os tipos entram.
    public static HashSet<string> Perguntar()
    {
        Console.Write("Filtrar por tipo? Digite as extensões (ex.: pdf, docx) ou Enter para todos: ");
        string resposta = Console.ReadLine() ?? "";
        return Interpretar(resposta);
    }

    // Transforma o que foi digitado em extensões padronizadas.
    // Aceita vários jeitos de escrever: "pdf, docx", ".PDF;.docx", "pdf docx"...
    //   - Split quebra o texto nos separadores (vírgula, ponto e vírgula, espaço)
    //   - Trim tira espaços e pontos das pontas; ToLower deixa minúsculo
    //   - colocamos o ponto de volta na frente: "pdf" -> ".pdf"
    public static HashSet<string> Interpretar(string resposta)
    {
        var extensoes = resposta
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(e => "." + e.Trim().TrimStart('.').ToLower())
            .Where(e => e != ".");

        // StringComparer.OrdinalIgnoreCase: ".PDF" e ".pdf" contam como iguais.
        return new HashSet<string>(extensoes, StringComparer.OrdinalIgnoreCase);
    }

    // O arquivo passa no filtro? Sem filtro, todos passam.
    public static bool Aceita(HashSet<string> filtro, FileInfo arquivo)
    {
        return filtro.Count == 0 || filtro.Contains(arquivo.Extension);
    }

    // Texto para mostrar no relatório: "todos" ou ".pdf, .docx".
    public static string Descrever(HashSet<string> filtro)
    {
        return filtro.Count == 0 ? "todos" : string.Join(", ", filtro);
    }
}
