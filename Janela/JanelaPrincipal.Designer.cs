namespace RelatorioArquivos.Janela;

// ============================================================
//  DESENHO da janela: quais controles existem, onde ficam e o texto deles.
//  Este é o formato que o DESIGNER VISUAL do Visual Studio lê e escreve:
//  dá para abrir JanelaPrincipal.cs no Visual Studio e arrastar os
//  botões com o mouse. O COMPORTAMENTO (o que cada botão faz)
//  fica em JanelaPrincipal.cs.
//
//  "partial class": a mesma classe dividida em dois arquivos.
// ============================================================
partial class JanelaPrincipal
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Código gerado pelo Designer do Windows Forms

    private void InitializeComponent()
    {
        lblPasta = new Label();
        txtPasta = new TextBox();
        btnProcurar = new Button();
        chkSubpastas = new CheckBox();
        lblFiltro = new Label();
        txtFiltro = new TextBox();
        chkAbrir = new CheckBox();
        btnLista = new Button();
        btnConteudo = new Button();
        lblMensagens = new Label();
        txtMensagens = new TextBox();
        SuspendLayout();
        //
        // lblPasta
        //
        lblPasta.AutoSize = true;
        lblPasta.Location = new Point(12, 15);
        lblPasta.Name = "lblPasta";
        lblPasta.Text = "Pasta para analisar:";
        //
        // txtPasta
        //
        txtPasta.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtPasta.Location = new Point(12, 37);
        txtPasta.Name = "txtPasta";
        txtPasta.Size = new Size(500, 23);
        txtPasta.TabIndex = 0;
        //
        // btnProcurar
        //
        btnProcurar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnProcurar.Location = new Point(520, 36);
        btnProcurar.Name = "btnProcurar";
        btnProcurar.Size = new Size(108, 27);
        btnProcurar.TabIndex = 1;
        btnProcurar.Text = "Procurar...";
        btnProcurar.UseVisualStyleBackColor = true;
        btnProcurar.Click += btnProcurar_Click;
        //
        // chkSubpastas
        //
        chkSubpastas.AutoSize = true;
        chkSubpastas.Location = new Point(12, 72);
        chkSubpastas.Name = "chkSubpastas";
        chkSubpastas.TabIndex = 2;
        chkSubpastas.Text = "Incluir subpastas";
        chkSubpastas.UseVisualStyleBackColor = true;
        //
        // lblFiltro
        //
        lblFiltro.AutoSize = true;
        lblFiltro.Location = new Point(12, 105);
        lblFiltro.Name = "lblFiltro";
        lblFiltro.Text = "Tipos de arquivo (opcional):";
        //
        // txtFiltro
        //
        txtFiltro.Location = new Point(12, 127);
        txtFiltro.Name = "txtFiltro";
        txtFiltro.PlaceholderText = "ex.: pdf, docx   (vazio = todos)";
        txtFiltro.Size = new Size(300, 23);
        txtFiltro.TabIndex = 3;
        //
        // chkAbrir
        //
        chkAbrir.AutoSize = true;
        chkAbrir.Checked = true;
        chkAbrir.CheckState = CheckState.Checked;
        chkAbrir.Location = new Point(328, 129);
        chkAbrir.Name = "chkAbrir";
        chkAbrir.TabIndex = 4;
        chkAbrir.Text = "Abrir no navegador ao terminar";
        chkAbrir.UseVisualStyleBackColor = true;
        //
        // btnLista
        //
        btnLista.Location = new Point(12, 168);
        btnLista.Name = "btnLista";
        btnLista.Size = new Size(300, 40);
        btnLista.TabIndex = 5;
        btnLista.Text = "Gerar lista de arquivos";
        btnLista.UseVisualStyleBackColor = true;
        btnLista.Click += btnLista_Click;
        //
        // btnConteudo
        //
        btnConteudo.Location = new Point(328, 168);
        btnConteudo.Name = "btnConteudo";
        btnConteudo.Size = new Size(300, 40);
        btnConteudo.TabIndex = 6;
        btnConteudo.Text = "Gerar relatório de conteúdo";
        btnConteudo.UseVisualStyleBackColor = true;
        btnConteudo.Click += btnConteudo_Click;
        //
        // lblMensagens
        //
        lblMensagens.AutoSize = true;
        lblMensagens.Location = new Point(12, 222);
        lblMensagens.Name = "lblMensagens";
        lblMensagens.Text = "Mensagens:";
        //
        // txtMensagens
        //
        txtMensagens.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        txtMensagens.Font = new Font("Consolas", 9F);
        txtMensagens.Location = new Point(12, 244);
        txtMensagens.Multiline = true;
        txtMensagens.Name = "txtMensagens";
        txtMensagens.ReadOnly = true;
        txtMensagens.ScrollBars = ScrollBars.Both;
        txtMensagens.WordWrap = false;
        txtMensagens.Size = new Size(616, 245);
        txtMensagens.TabIndex = 7;
        //
        // JanelaPrincipal
        //
        AcceptButton = btnLista;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(640, 501);
        Controls.Add(lblPasta);
        Controls.Add(txtPasta);
        Controls.Add(btnProcurar);
        Controls.Add(chkSubpastas);
        Controls.Add(lblFiltro);
        Controls.Add(txtFiltro);
        Controls.Add(chkAbrir);
        Controls.Add(btnLista);
        Controls.Add(btnConteudo);
        Controls.Add(lblMensagens);
        Controls.Add(txtMensagens);
        MinimumSize = new Size(656, 420);
        Name = "JanelaPrincipal";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "RelatorioArquivos";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPasta;
    private TextBox txtPasta;
    private Button btnProcurar;
    private CheckBox chkSubpastas;
    private Label lblFiltro;
    private TextBox txtFiltro;
    private CheckBox chkAbrir;
    private Button btnLista;
    private Button btnConteudo;
    private Label lblMensagens;
    private TextBox txtMensagens;
}
