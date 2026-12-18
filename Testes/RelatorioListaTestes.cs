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

    [Fact]
    public void Encurtar_nao_mexe_em_texto_curto_e_corta_texto_longo_com_reticencias()
    {
        Assert.Equal("curto.txt", RelatorioLista.Encurtar("curto.txt", 20));

        string encurtado = RelatorioLista.Encurtar("um_nome_de_arquivo_bem_comprido.pdf", 20);
        Assert.Equal(20, encurtado.Length);
        Assert.EndsWith("...", encurtado);
    }
}
