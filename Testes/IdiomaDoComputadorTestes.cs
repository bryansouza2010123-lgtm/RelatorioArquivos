// ============================================================
//  O programa precisa gerar o MESMO resultado em qualquer computador,
//  mesmo que o Windows esteja em inglês, alemão etc.
//  Aqui simulamos outros idiomas trocando a "cultura" do teste.
// ============================================================
using System.Globalization;

public class IdiomaDoComputadorTestes
{
    [Theory]
    [InlineData("en-US")]   // inglês (EUA): usa ponto como decimal
    [InlineData("de-DE")]   // alemão: usa ponto como separador de data (15.12.2025)
    public void Formatacao_nao_depende_do_idioma_do_computador(string idioma)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(idioma);

            Assert.Equal("1,5 KB", RelatorioLista.FormatarTamanho(1536));
            Assert.Equal("15/12/2025", LeitorDeConteudo.FormatarData("46006", TipoDeData.Data, false));
            Assert.Equal("15/12/2025 12:00", LeitorDeConteudo.FormatarData("46006.5", TipoDeData.DataHora, false));
        }
        finally
        {
            // "finally" roda sempre, mesmo se o teste falhar: devolvemos o idioma original.
            CultureInfo.CurrentCulture = original;
        }
    }
}
