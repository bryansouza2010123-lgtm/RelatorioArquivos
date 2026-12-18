// ============================================================
//  Testes do FiltroDeTipos
//
//  Como um teste funciona (padrão "Preparar, Agir, Conferir"):
//    1. Preparar: montar a entrada
//    2. Agir:     chamar a função
//    3. Conferir: Assert.Equal(esperado, obtido). Se forem diferentes, o teste FALHA.
//
//  [Fact]   = um teste com um caso só.
//  [Theory] = o mesmo teste repetido com vários casos ([InlineData]).
// ============================================================
public class FiltroDeTiposTestes
{
    [Theory]
    [InlineData("pdf, docx")]
    [InlineData(".PDF;.docx")]
    [InlineData("pdf docx")]
    [InlineData("  .pdf ,, DOCX  ")]
    public void Interpretar_aceita_varios_jeitos_de_escrever(string digitado)
    {
        HashSet<string> filtro = FiltroDeTipos.Interpretar(digitado);

        Assert.Equal(2, filtro.Count);
        Assert.Contains(".pdf", filtro);
        Assert.Contains(".docx", filtro);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" , ; . ")]
    public void Interpretar_resposta_vazia_significa_sem_filtro(string digitado)
    {
        Assert.Empty(FiltroDeTipos.Interpretar(digitado));
    }

    [Fact]
    public void Sem_filtro_todos_os_arquivos_passam()
    {
        var semFiltro = new HashSet<string>();

        Assert.True(FiltroDeTipos.Aceita(semFiltro, new FileInfo("foto.png")));
        Assert.True(FiltroDeTipos.Aceita(semFiltro, new FileInfo("sem_extensao")));
    }

    [Fact]
    public void Com_filtro_so_passam_os_tipos_escolhidos_sem_diferenciar_maiusculas()
    {
        var filtro = FiltroDeTipos.Interpretar("pdf");

        Assert.True(FiltroDeTipos.Aceita(filtro, new FileInfo("contrato.pdf")));
        Assert.True(FiltroDeTipos.Aceita(filtro, new FileInfo("CONTRATO.PDF")));
        Assert.False(FiltroDeTipos.Aceita(filtro, new FileInfo("planilha.xlsx")));
    }

    [Fact]
    public void Descrever_mostra_todos_ou_a_lista()
    {
        Assert.Equal("todos", FiltroDeTipos.Descrever(new HashSet<string>()));
        Assert.Equal(".pdf, .docx", FiltroDeTipos.Descrever(FiltroDeTipos.Interpretar("pdf docx")));
    }
}
