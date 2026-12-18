// ============================================================
//  Testes das funções auxiliares do RelatorioLista
// ============================================================
public class RelatorioListaTestes
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1536, "1,5 KB")]
    [InlineData(5 * 1024 * 1024, "5 MB")]
    [InlineData(3L * 1024 * 1024 * 1024 * 1024, "3 TB")]
    public void FormatarTamanho_usa_a_unidade_certa(long bytes, string esperado)
    {
        Assert.Equal(esperado, RelatorioLista.FormatarTamanho(bytes));
    }

    // ---------- HTML do relatório de lista ----------

    // Cria 12 arquivos de tamanhos 100, 200, ... 1200 bytes (mais um com "&" no nome).
    static FileInfo[] CriarArquivos(ArquivosDeTeste pasta)
    {
        var lista = Enumerable.Range(1, 12)
            .Select(i => pasta.CriarBytes($"arquivo{i:00}.txt", new byte[i * 100]))
            .ToList();
        lista.Add(pasta.CriarBytes("R&D.pdf", new byte[50]));
        return lista.ToArray();
    }

    [Fact]
    public void Html_tem_cartoes_e_todos_os_arquivos_na_lista_completa()
    {
        using var pasta = new ArquivosDeTeste();
        var arquivos = CriarArquivos(pasta);

        // HtmlDecode desfaz os códigos (&#243; -> ó), como o navegador faz ao mostrar a página.
        string html = System.Net.WebUtility.HtmlDecode(
            RelatorioLista.MontarHtml(pasta.Pasta, arquivos, false, new HashSet<string>()));

        Assert.Contains("<h1>Relatório de Arquivos</h1>", html);
        Assert.Contains(">13</div><div class=\"rotulo\">arquivos<", html);
        Assert.Contains("Mostrar a lista completa (13 arquivos)", html);
        foreach (var arquivo in arquivos)
            Assert.Contains(arquivo.Name, html);
    }

    [Fact]
    public void Html_protege_caracteres_especiais_do_nome_do_arquivo()
    {
        using var pasta = new ArquivosDeTeste();
        string html = RelatorioLista.MontarHtml(pasta.Pasta, CriarArquivos(pasta), false, new HashSet<string>());

        // "&" precisa virar "&amp;" para não quebrar o HTML.
        Assert.Contains("R&amp;D.pdf", html);
        Assert.DoesNotContain("R&D.pdf", html);
    }

    [Fact]
    public void Html_mostra_so_os_10_maiores_do_maior_para_o_menor()
    {
        using var pasta = new ArquivosDeTeste();
        string html = RelatorioLista.MontarHtml(pasta.Pasta, CriarArquivos(pasta), false, new HashSet<string>());

        // Pega só o trecho da tabela dos maiores (entre o título e a lista completa).
        int inicio = html.IndexOf("maiores arquivos</h2>");
        int fim = html.IndexOf("<h2>Todos os arquivos</h2>");
        string maiores = html[inicio..fim];

        Assert.Contains("Os 10 maiores arquivos", html);
        Assert.True(maiores.IndexOf("arquivo12.txt") < maiores.IndexOf("arquivo11.txt"));  // maior primeiro
        Assert.Contains("arquivo03.txt", maiores);                                       // 10º maior
        Assert.DoesNotContain("arquivo02.txt", maiores);                                 // 11º: fica de fora
        Assert.DoesNotContain("R&amp;D.pdf", maiores);                                   // menor de todos
    }

    [Fact]
    public void Html_de_pasta_sem_arquivos_mostra_aviso()
    {
        using var pasta = new ArquivosDeTeste();

        string html = System.Net.WebUtility.HtmlDecode(
            RelatorioLista.MontarHtml(pasta.Pasta, [], false, FiltroDeTipos.Interpretar("pdf")));

        Assert.Contains("Nenhum arquivo encontrado", html);
        Assert.Contains("Tipos incluídos: .pdf", html);
        Assert.EndsWith("</html>", html);
    }

    [Fact]
    public void Encurtar_nao_mexe_em_texto_curto_e_corta_texto_longo_com_reticencias()
    {
        Assert.Equal("curto.txt", RelatorioLista.Encurtar("curto.txt", 20));

        string encurtado = RelatorioLista.Encurtar("um_nome_de_arquivo_bem_comprido.pdf", 20);
        Assert.Equal(20, encurtado.Length);
        Assert.EndsWith("...", encurtado);
    }
}
