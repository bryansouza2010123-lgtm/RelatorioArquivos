// ============================================================
//  Testes das funções Gerar dos dois relatórios.
//  Agora que elas DEVOLVEM um resultado (em vez de escrever na tela),
//  dá para conferir o relatório inteiro num teste.
// ============================================================
using System.Text;

public class GerarRelatoriosTestes
{
    [Fact]
    public void Lista_salva_csv_e_html_e_devolve_o_resumo()
    {
        using var pasta = new ArquivosDeTeste();
        pasta.CriarBytes("grande.pdf", new byte[3000]);
        pasta.CriarBytes("pequeno.txt", new byte[10]);

        ResultadoLista resultado = RelatorioLista.Gerar(pasta.Pasta, false, new HashSet<string>());

        Assert.Equal(2, resultado.QuantidadeDeArquivos);
        Assert.True(File.Exists(resultado.CaminhoCsv));
        Assert.True(File.Exists(resultado.CaminhoHtml));
        Assert.Contains("Total de arquivos: 2", resultado.Resumo);
        Assert.Contains("grande.pdf", resultado.Resumo);
    }

    [Fact]
    public void Lista_gerada_de_novo_nao_conta_os_relatorios_anteriores()
    {
        using var pasta = new ArquivosDeTeste();
        pasta.CriarBytes("dados.txt", new byte[10]);

        RelatorioLista.Gerar(pasta.Pasta, false, new HashSet<string>());
        Thread.Sleep(1100);   // espera 1 segundo para o "carimbo" do nome mudar
        ResultadoLista segunda = RelatorioLista.Gerar(pasta.Pasta, false, new HashSet<string>());

        Assert.Equal(1, segunda.QuantidadeDeArquivos);   // só o dados.txt
    }

    [Fact]
    public void Conteudo_avisa_o_progresso_de_cada_arquivo_e_salva_o_html()
    {
        using var pasta = new ArquivosDeTeste();
        pasta.CriarTexto("ata.txt", "Reunião de vendas", new UTF8Encoding(false));
        pasta.CriarDocx("anual.docx", "Relatório anual");
        var avisos = new List<string>();

        // A função de progresso aqui só guarda os avisos numa lista, para conferir depois.
        ResultadoConteudo resultado = RelatorioConteudo.Gerar(pasta.Pasta, false, new HashSet<string>(),
            aviso => avisos.Add(aviso));

        Assert.Equal(2, resultado.DocumentosLidos);
        Assert.NotNull(resultado.CaminhoHtml);
        Assert.True(File.Exists(resultado.CaminhoHtml));
        Assert.Contains("Lendo ata.txt...", avisos);
        Assert.Contains("Lendo anual.docx...", avisos);
    }

    [Fact]
    public void Conteudo_sem_documentos_legiveis_nao_cria_html_e_explica_no_resumo()
    {
        using var pasta = new ArquivosDeTeste();
        pasta.CriarBytes("foto.png", [1, 2, 3]);

        ResultadoConteudo resultado = RelatorioConteudo.Gerar(pasta.Pasta, false, FiltroDeTipos.Interpretar("png"));

        Assert.Null(resultado.CaminhoHtml);
        Assert.Equal(0, resultado.DocumentosLidos);
        Assert.Contains("não lê .png", resultado.Resumo);
        Assert.Contains("Nenhum documento legível", resultado.Resumo);
    }
}
