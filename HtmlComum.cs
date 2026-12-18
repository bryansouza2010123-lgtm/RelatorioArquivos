// ============================================================
//  HtmlComum
//  Partes de HTML usadas pelos DOIS relatórios (lista e conteúdo):
//  o visual (CSS), o início e o fim da página, e a pergunta
//  "abrir no navegador". Assim os dois relatórios ficam com a
//  mesma cara, e uma mudança de estilo vale para os dois.
// ============================================================
using System.Diagnostics;   // para abrir o navegador
using System.Net;           // WebUtility.HtmlEncode

static class HtmlComum
{
    // Protege textos dentro do HTML: transforma "<" em "&lt;", "&" em "&amp;" etc.
    // Sem isso, um arquivo chamado "R&D.txt" ou "<teste>" poderia quebrar a página.
    internal static string H(string texto) => WebUtility.HtmlEncode(texto);

    // O visual (CSS) compartilhado.
    const string Css = """
          body { font-family: "Segoe UI", Arial, sans-serif; background:#f4f6f9; color:#1f2937; margin:0; }
          .pagina { max-width: 960px; margin: 0 auto; padding: 40px 24px; }
          header { background:#1e3a5f; color:white; padding:40px; border-radius:12px; }
          header h1 { margin:0 0 8px; font-size:32px; }
          header p { margin:0; opacity:.85; overflow-wrap:anywhere; }
          h2 { color:#1e3a5f; border-bottom:2px solid #d0d7e2; padding-bottom:6px; margin-top:40px; }
          .cartoes { display:grid; grid-template-columns:repeat(auto-fit, minmax(170px,1fr)); gap:16px; margin-top:24px; }
          .cartao { background:white; border-radius:10px; padding:20px; box-shadow:0 1px 3px rgba(0,0,0,.08); }
          .cartao .numero { font-size:28px; font-weight:700; color:#1e3a5f; overflow-wrap:anywhere; }
          .cartao .rotulo { font-size:13px; color:#6b7280; }
          .resumo { background:white; border-left:5px solid #2f6db3; padding:20px 24px; border-radius:8px; line-height:1.6; }
          .tema { display:flex; align-items:center; gap:12px; margin:6px 0; }
          .tema .nome { width:130px; flex-shrink:0; text-align:right; font-weight:600; }
          .tema .trilho { flex:1; }
          .tema .barra { display:block; height:18px; background:#2f6db3; border-radius:4px; }
          .tema .vezes { color:#6b7280; font-size:13px; }
          .doc { background:white; border-radius:10px; padding:24px; margin:16px 0; box-shadow:0 1px 3px rgba(0,0,0,.08); }
          .doc h3 { margin:0 0 6px; }
          .selo { display:inline-block; background:#e0ebf7; color:#1e3a5f; font-size:12px; font-weight:700; padding:2px 8px; border-radius:10px; margin-right:6px; }
          .doc .destaque { font-style:italic; color:#374151; border-left:3px solid #d0d7e2; padding-left:12px; line-height:1.5; }
          .doc h4 { margin:18px 0 0; color:#1e3a5f; }
          table { border-collapse:collapse; margin-top:10px; font-size:13px; }
          th, td { border:1px solid #d0d7e2; padding:4px 10px; text-align:left; }
          th { background:#e0ebf7; }
          .doc table { display:block; max-width:100%; overflow-x:auto; }   /* tabelas largas rolam dentro do cartão */
          table.larga { width:100%; background:white; }
          td.nome { overflow-wrap:anywhere; }   /* só nomes de arquivo podem quebrar no meio */
          td.numero, th.numero { text-align:right; white-space:nowrap; }
          td.barra-celula { width:30%; }
          td.barra-celula span { display:block; height:12px; background:#2f6db3; border-radius:3px; }
          details { background:white; border-radius:8px; padding:12px 16px; margin:8px 0; }
          details pre { white-space:pre-wrap; font-family:inherit; font-size:14px; }
          .aviso { color:#92400e; background:#fef3c7; padding:12px 16px; border-radius:8px; }
          footer { text-align:center; color:#9ca3af; font-size:12px; margin-top:40px; }
          @media print { body { background:white; } .doc, .cartao { box-shadow:none; border:1px solid #ddd; } details { display:block; } }
        """;

    // Começo da página: <head> com o CSS e o cabeçalho azul.
    // "params string[]" deixa passar quantas linhas de informação quisermos.
    internal static string Inicio(string titulo, string nomeDaPasta, params string[] informacoes)
    {
        string linhas = string.Concat(informacoes.Select(i => $"<p>{H(i)}</p>"));
        return $"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{H(titulo)} — {H(nomeDaPasta)}</title>
            <style>{Css}</style>
            </head>
            <body><div class="pagina">
            <header>
              <h1>{H(titulo)}</h1>
              {linhas}
              <p>Gerado em {DateTime.Now:dd/MM/yyyy 'às' HH:mm}</p>
            </header>
            """;
    }

    // Fim da página.
    internal static string Fim() => "<footer>Gerado pelo RelatorioArquivos</footer></div></body></html>";

    // Um cartão de número grande (ex.: "42" / "arquivos").
    internal static string Cartao(string numero, string rotulo) =>
        $"""<div class="cartao"><div class="numero">{H(numero)}</div><div class="rotulo">{H(rotulo)}</div></div>""";

    // Pergunta se quer abrir o arquivo e, se sim, abre no programa padrão (o navegador).
    internal static void PerguntarSeAbre(string caminho)
    {
        Console.Write("Abrir no navegador agora? (s/n): ");
        if (Console.ReadLine()?.Trim().ToLower() == "s")
        {
            // UseShellExecute = true faz o Windows abrir o arquivo com o programa padrão.
            Process.Start(new ProcessStartInfo(caminho) { UseShellExecute = true });
        }
    }
}
