// ============================================================
//  Testes da análise de texto (RelatorioConteudo)
// ============================================================
public class AnaliseDeTextoTestes
{
    [Theory]
    [InlineData("relatorio_20261217_203026.csv", true)]
    [InlineData("relatorio_conteudo_20261217_203026.html", true)]
    [InlineData("relatorio_20261217_203026.html", true)]          // HTML do relatório de lista
    [InlineData("relatorio_anual.docx", false)]       // documento de verdade: NÃO pode ser ignorado
    [InlineData("relatorio_vendas.csv", false)]
    [InlineData("relatorio_20261217.csv", false)]     // formato de data incompleto
    [InlineData("contrato.pdf", false)]
    public void Reconhece_so_os_relatorios_gerados_pelo_programa(string nome, bool esperado)
    {
        Assert.Equal(esperado, RelatorioConteudo.EhRelatorioGerado(new FileInfo(nome)));
    }

    [Fact]
    public void ExtrairPalavras_mantem_acentos_e_ignora_numeros_e_pontuacao()
    {
        var palavras = RelatorioConteudo.ExtrairPalavras("Reunião às 10h: orçamento CRESCEU 12%!");

        Assert.Equal(new[] { "reunião", "às", "h", "orçamento", "cresceu" }, palavras);
    }

    [Fact]
    public void ContarTemas_ignora_palavras_comuns_e_curtas_e_ordena_por_frequencia()
    {
        var palavras = RelatorioConteudo.ExtrairPalavras(
            "As vendas de dezembro. As vendas cresceram, e vendas novas virão em dezembro para o time.");

        var temas = RelatorioConteudo.ContarTemas(palavras, 3);

        Assert.Equal(("vendas", 3), temas[0]);
        Assert.Equal(("dezembro", 2), temas[1]);
        // "as", "de", "e", "em", "para", "o" são comuns ou curtas: não podem aparecer
        Assert.DoesNotContain(temas, t => t.Item1 is "para" or "as" or "de");
    }

    [Fact]
    public void ExtrairDestaque_texto_curto_vem_inteiro_e_sem_quebras_de_linha()
    {
        Assert.Equal("Linha um. Linha dois.", RelatorioConteudo.ExtrairDestaque("Linha um.\r\n\r\n   Linha dois."));
    }

    [Fact]
    public void ExtrairDestaque_texto_longo_e_cortado_no_fim_de_uma_frase()
    {
        string frase = "Esta é uma frase de exemplo com tamanho razoável para o teste. ";
        string texto = string.Concat(Enumerable.Repeat(frase, 20));

        string destaque = RelatorioConteudo.ExtrairDestaque(texto);

        Assert.True(destaque.Length <= 400);
        Assert.EndsWith("teste.", destaque);
    }
}
