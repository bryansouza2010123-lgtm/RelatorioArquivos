// ============================================================
//  Testes da leitura de arquivos (LeitorDeConteudo)
//  Cada teste cria seus próprios arquivos numa pasta temporária.
// ============================================================
using System.Text;

public class LeitorDeConteudoTestes
{
    [Fact]
    public void Le_texto_em_UTF8_com_e_sem_marca_BOM()
    {
        using var arquivos = new ArquivosDeTeste();
        var semBom = arquivos.CriarTexto("sem_bom.txt", "Reunião às 10h", new UTF8Encoding(false));
        var comBom = arquivos.CriarTexto("com_bom.txt", "Reunião às 10h", new UTF8Encoding(true));

        Assert.Equal("Reunião às 10h", LeitorDeConteudo.LerTexto(semBom));
        Assert.Equal("Reunião às 10h", LeitorDeConteudo.LerTexto(comBom));
    }

    [Fact]
    public void Le_texto_ANSI_antigo_do_Windows_sem_estragar_acentos()
    {
        using var arquivos = new ArquivosDeTeste();
        var ansi = arquivos.CriarTexto("antigo.txt", "Revisão do orçamento", Encoding.Latin1);

        Assert.Equal("Revisão do orçamento", LeitorDeConteudo.LerTexto(ansi));
    }

    [Fact]
    public void Le_paragrafos_do_Word()
    {
        using var arquivos = new ArquivosDeTeste();
        var docx = arquivos.CriarDocx("anual.docx", "Relatório anual.", "Metas superadas.");

        string texto = LeitorDeConteudo.LerTexto(docx);

        Assert.Equal("Relatório anual." + Environment.NewLine + "Metas superadas.", texto);
    }

    [Fact]
    public void Le_texto_de_PDF()
    {
        using var arquivos = new ArquivosDeTeste();
        var pdf = arquivos.CriarPdf("contrato.pdf", "Contrato de servicos com prazo de 12 meses");

        Assert.Contains("Contrato de servicos com prazo de 12 meses", LeitorDeConteudo.LerTexto(pdf));
    }

    [Fact]
    public void PDF_corrompido_gera_erro_em_vez_de_texto_errado()
    {
        // O relatório trata esse erro e lista o arquivo em "não puderam ser lidos".
        using var arquivos = new ArquivosDeTeste();
        var quebrado = arquivos.CriarBytes("quebrado.pdf", Encoding.ASCII.GetBytes("isto nao e um pdf"));

        Assert.ThrowsAny<Exception>(() => LeitorDeConteudo.LerTexto(quebrado));
    }

    [Fact]
    public void Tipo_nao_suportado_devolve_texto_vazio()
    {
        using var arquivos = new ArquivosDeTeste();
        var imagem = arquivos.CriarBytes("foto.png", [1, 2, 3]);

        Assert.Equal("", LeitorDeConteudo.LerTexto(imagem));
    }
}
