// ============================================================
//  Testes da leitura de Excel (.xlsx)
// ============================================================
public class ExcelTestes
{
    [Theory]
    [InlineData("A1", 1)]
    [InlineData("C5", 3)]
    [InlineData("Z10", 26)]
    [InlineData("AA1", 27)]
    [InlineData("AZ1", 52)]
    [InlineData("BA1", 53)]
    public void NumeroDaColuna_converte_letras_em_numero(string referencia, int esperado)
    {
        Assert.Equal(esperado, LeitorDeConteudo.NumeroDaColuna(referencia));
    }

    [Theory]
    [InlineData("dd/mm/yyyy", TipoDeData.Data)]
    [InlineData("d \"de\" mmmm \"de\" yyyy", TipoDeData.Data)]
    [InlineData("hh:mm", TipoDeData.Hora)]
    [InlineData("dd/mm/yyyy hh:mm", TipoDeData.DataHora)]
    [InlineData("0 \"dias\"", TipoDeData.NaoEData)]        // o "d" de "dias" NÃO é data
    [InlineData("\"R$\" #,##0.00", TipoDeData.NaoEData)]
    [InlineData("[Red]0.00", TipoDeData.NaoEData)]          // o "d" de "Red" NÃO é data
    [InlineData("0.00%", TipoDeData.NaoEData)]
    public void Formato_personalizado_e_classificado_corretamente(string codigo, TipoDeData esperado)
    {
        Assert.Equal(esperado, LeitorDeConteudo.ClassificarFormatoPersonalizado(codigo));
    }

    [Theory]
    [InlineData(0, TipoDeData.NaoEData)]   // geral
    [InlineData(2, TipoDeData.NaoEData)]   // 0.00
    [InlineData(14, TipoDeData.Data)]
    [InlineData(20, TipoDeData.Hora)]
    [InlineData(22, TipoDeData.DataHora)]
    public void Formato_pronto_do_Excel_e_classificado_corretamente(int id, TipoDeData esperado)
    {
        Assert.Equal(esperado, LeitorDeConteudo.ClassificarFormatoPronto(id));
    }

    [Theory]
    [InlineData("46006", TipoDeData.Data, false, "15/12/2025")]
    [InlineData("0.75", TipoDeData.Hora, false, "18:00")]
    [InlineData("46006.5", TipoDeData.DataHora, false, "15/12/2025 12:00")]
    [InlineData("44544", TipoDeData.Data, true, "15/12/2025")]   // sistema 1904: 1462 dias de diferença
    [InlineData("texto", TipoDeData.Data, false, "texto")]       // não é número: devolve como veio
    public void FormatarData_converte_numero_de_dias_em_data(string valor, TipoDeData tipo, bool usa1904, string esperado)
    {
        Assert.Equal(esperado, LeitorDeConteudo.FormatarData(valor, tipo, usa1904));
    }

    [Theory]
    [InlineData("1234.5", "1234,5")]
    [InlineData("0.30000000000000004", "0,3")]   // "sujeira" de arredondamento do computador
    [InlineData("42", "42")]
    public void FormatarNumero_usa_padrao_brasileiro(string valor, string esperado)
    {
        Assert.Equal(esperado, LeitorDeConteudo.FormatarNumero(valor));
    }

    [Fact]
    public void Le_varias_abas_com_textos_celulas_vazias_e_datas()
    {
        using var arquivos = new ArquivosDeTeste();
        // Estilo 0 = geral; estilo 1 = data (formato pronto 14).
        string estilos = """<cellXfs><xf numFmtId="0"/><xf numFmtId="14"/></cellXfs>""";
        var xlsx = arquivos.CriarXlsx("financeiro.xlsx",
            new()
            {
                ["Despesas"] =
                    """<row r="1"><c r="A1" t="s"><v>0</v></c><c r="B1" t="s"><v>1</v></c><c r="C1" t="s"><v>2</v></c></row>""" +
                    """<row r="2"><c r="A2" t="s"><v>3</v></c><c r="C2" s="1"><v>46006</v></c></row>""" +   // B2 vazio
                    """<row r="3"><c r="A3" t="inlineStr"><is><t>Energia</t></is></c><c r="B3"><v>350.5</v></c><c r="C3" t="b"><v>1</v></c></row>""",
                ["Metas"] = """<row r="1"><c r="A1" t="inlineStr"><is><t>Meta</t></is></c></row>"""
            },
            textos: ["Categoria", "Valor", "Vencimento", "Aluguel"],
            estilosXml: estilos);

        var planilhas = LeitorDeConteudo.LerPlanilhasExcel(xlsx.FullName);

        Assert.Equal(["Despesas", "Metas"], planilhas.Select(p => p.Nome));
        var despesas = planilhas[0].Linhas;
        Assert.Equal(["Categoria", "Valor", "Vencimento"], despesas[0]);
        Assert.Equal(["Aluguel", "", "15/12/2025"], despesas[1]);   // célula vazia no lugar certo + data
        Assert.Equal(["Energia", "350,5", "VERDADEIRO"], despesas[2]);
    }

    [Fact]
    public void Planilha_sem_arquivo_de_estilos_e_sem_textos_compartilhados_funciona()
    {
        using var arquivos = new ArquivosDeTeste();
        var xlsx = arquivos.CriarXlsx("simples.xlsx",
            new() { ["Plan1"] = """<row r="1"><c r="A1"><v>10</v></c><c r="B1"><v>20.25</v></c></row>""" });

        var planilhas = LeitorDeConteudo.LerPlanilhasExcel(xlsx.FullName);

        Assert.Equal(["10", "20,25"], planilhas[0].Linhas[0]);
    }
}
