// ============================================================
//  Ponto de partida do aplicativo com janela.
//  Prepara o Windows Forms e abre a JanelaPrincipal.
// ============================================================
using System.Globalization;

namespace RelatorioArquivos.Janela;

static class Program
{
    // [STAThread] é uma exigência do Windows para janelas
    // (por exemplo, a caixa "Procurar pasta" precisa disso).
    [STAThread]
    static void Main()
    {
        // Padrão brasileiro de números e datas, seja qual for o idioma do Windows.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");

        // Aplica as configurações do .csproj (ex.: nitidez em telas com zoom).
        ApplicationConfiguration.Initialize();

        // Abre a janela e mantém o programa rodando até ela ser fechada.
        Application.Run(new JanelaPrincipal());
    }
}
