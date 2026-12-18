// ============================================================
//  COMPORTAMENTO da janela: o que acontece quando o usuário clica.
//  O desenho (posição e texto dos controles) fica em
//  JanelaPrincipal.Designer.cs. A lógica dos relatórios fica no Nucleo.
// ============================================================
namespace RelatorioArquivos.Janela;

public partial class JanelaPrincipal : Form
{
    public JanelaPrincipal()
    {
        // Cria os controles descritos no arquivo .Designer.cs.
        InitializeComponent();

        // Começa com a pasta Documentos.
        txtPasta.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Escrever("Escolha uma pasta e clique num dos botões para gerar o relatório.");
        Escrever($"O relatório de conteúdo lê: {LeitorDeConteudo.TiposSuportadosTexto}.");
    }

    // ---------- BOTÕES ----------
    // Cada método abaixo foi ligado a um botão no .Designer.cs
    // (ex.: btnProcurar.Click += btnProcurar_Click).

    // "Procurar...": abre a caixa padrão do Windows para escolher uma pasta.
    private void btnProcurar_Click(object? sender, EventArgs e)
    {
        // "using": a caixa é fechada e liberada da memória ao final do bloco.
        using var caixa = new FolderBrowserDialog
        {
            Description = "Escolha a pasta para o relatório",
            UseDescriptionForTitle = true,
            SelectedPath = txtPasta.Text
        };

        // ShowDialog espera o usuário escolher. OK = ele clicou em "Selecionar pasta".
        if (caixa.ShowDialog(this) == DialogResult.OK)
            txtPasta.Text = caixa.SelectedPath;
    }

    private async void btnLista_Click(object? sender, EventArgs e) => await GerarAsync(conteudo: false);

    private async void btnConteudo_Click(object? sender, EventArgs e) => await GerarAsync(conteudo: true);

    // ---------- GERAR O RELATÓRIO ----------
    // "async/await": o relatório roda em SEGUNDO PLANO (Task.Run).
    // Sem isso, a janela ficaria "congelada" (Não respondendo) enquanto
    // o programa lê uma pasta grande.
    private async Task GerarAsync(bool conteudo)
    {
        string pasta = txtPasta.Text.Trim().Trim('"');
        if (!Directory.Exists(pasta))
        {
            MessageBox.Show(this, $"A pasta '{pasta}' não existe.", "Pasta não encontrada",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bool incluirSubpastas = chkSubpastas.Checked;
        HashSet<string> filtro = FiltroDeTipos.Interpretar(txtFiltro.Text);

        txtMensagens.Clear();
        Escrever(conteudo ? "Gerando o relatório de conteúdo..." : "Gerando a lista de arquivos...");
        DefinirOcupado(true);

        // "Progress" leva as mensagens do segundo plano de volta para a janela.
        // Regra do Windows: só a "linha principal" pode mexer nos controles da tela.
        var progresso = new Progress<string>(Escrever);
        IProgress<string> avisar = progresso;

        try
        {
            string? caminhoHtml = await Task.Run(() =>
            {
                // Tudo aqui dentro roda em segundo plano.
                if (conteudo)
                {
                    ResultadoConteudo r = RelatorioConteudo.Gerar(pasta, incluirSubpastas, filtro, avisar.Report);
                    avisar.Report("");
                    avisar.Report(r.Resumo);
                    if (r.CaminhoHtml != null)
                        avisar.Report($"Relatório salvo em: {r.CaminhoHtml}");
                    return r.CaminhoHtml;
                }
                else
                {
                    ResultadoLista r = RelatorioLista.Gerar(pasta, incluirSubpastas, filtro);
                    avisar.Report(r.Resumo);
                    avisar.Report($"Relatório salvo em: {r.CaminhoCsv}");
                    avisar.Report($"Relatório salvo em: {r.CaminhoHtml}");
                    return r.CaminhoHtml;
                }
            });

            if (caminhoHtml != null && chkAbrir.Checked)
                HtmlComum.Abrir(caminhoHtml);
        }
        catch (Exception erro)
        {
            // Qualquer problema (ex.: sem permissão para salvar) vira uma mensagem,
            // em vez de fechar o programa.
            Escrever($"Erro: {erro.Message}");
            MessageBox.Show(this, $"Não foi possível gerar o relatório:\n\n{erro.Message}", "Erro",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            // "finally" roda sempre: destrava os botões mesmo se deu erro.
            DefinirOcupado(false);
        }
    }

    // ---------- AJUDANTES ----------

    // Escreve uma mensagem na caixa "Mensagens".
    private void Escrever(string texto)
    {
        // A caixa de texto do Windows precisa de "\r\n" para pular linha.
        txtMensagens.AppendText(texto.TrimEnd().ReplaceLineEndings("\r\n") + "\r\n");
    }

    // Enquanto o relatório é gerado, trava os botões (para não clicar duas vezes)
    // e mostra o cursor de "carregando".
    private void DefinirOcupado(bool ocupado)
    {
        btnLista.Enabled = !ocupado;
        btnConteudo.Enabled = !ocupado;
        btnProcurar.Enabled = !ocupado;
        UseWaitCursor = ocupado;
    }
}
