namespace ArcaneDead.Grafico;

internal sealed class TelaConclusao : TelaBase
{
    public TelaConclusao(SessaoVisual sessao, CatalogoImagens imagens) : base(imagens)
    {
        ResultadoVisual resultado = sessao.UltimoResultado ?? throw new InvalidOperationException("Resultado indisponível.");
        Text = "Arcane Dead — Jornada Concluída";
        AplicarFundo(imagens.Conclusao);

        TableLayoutPanel raiz = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(42),
            ColumnCount = 3,
            RowCount = 3
        };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 24));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 14));

        PainelVidro painel = new(226) { Dock = DockStyle.Fill, Padding = new Padding(30) };
        TableLayoutPanel conteudo = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        conteudo.RowStyles.Add(new RowStyle(SizeType.Percent, 19));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Percent, 11));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Percent, 11));
        conteudo.RowStyles.Add(new RowStyle(SizeType.Percent, 16));

        Label titulo = TemaArcano.Titulo(resultado.Vitoria ? "JORNADA CONCLUÍDA" : "A JORNADA TERMINOU", 25f);
        titulo.ForeColor = resultado.Vitoria ? TemaArcano.Ouro : TemaArcano.Vermelho;
        Label estado = TemaArcano.TextoLabel(
            resultado.Vitoria ? "◆  O CHEFE FINAL FOI DERROTADO  ◆" : "☠  A HORDA VENCEU ESTA BATALHA  ☠",
            11f,
            ContentAlignment.MiddleCenter);
        estado.ForeColor = resultado.Vitoria ? TemaArcano.Verde : TemaArcano.Vermelho;

        Label estatisticas = TemaArcano.TextoLabel(
            $"MAGO UTILIZADO        {resultado.Mago}\n" +
            $"MAPA JOGADO           {resultado.Mapa}\n\n" +
            $"INIMIGOS DERROTADOS   {resultado.Inimigos}\n" +
            $"DANO TOTAL CAUSADO    {resultado.DanoCausado}\n" +
            $"DANO RECEBIDO         {resultado.DanoRecebido}\n" +
            $"TEMPO TOTAL           {resultado.Tempo:mm\\:ss}\n" +
            $"PONTUAÇÃO              {resultado.Pontuacao:N0}",
            11.5f,
            ContentAlignment.MiddleCenter);
        estatisticas.Font = new Font("Consolas", 11.5f, FontStyle.Bold);
        Label creditos = TemaArcano.TextoLabel(
            "ARCANE DEAD DEV TEAM  •  Projeto Final de Programação Orientada a Objetos",
            9.5f,
            ContentAlignment.MiddleCenter);
        creditos.ForeColor = TemaArcano.TextoSecundario;
        Button voltar = TemaArcano.Botao("↩  RETORNAR AO LOBBY", TemaArcano.Roxo, (_, _) => Close());

        conteudo.Controls.Add(titulo, 0, 0);
        conteudo.Controls.Add(estado, 0, 1);
        conteudo.Controls.Add(estatisticas, 0, 2);
        conteudo.Controls.Add(creditos, 0, 3);
        conteudo.Controls.Add(voltar, 0, 4);
        painel.Controls.Add(conteudo);
        raiz.Controls.Add(painel, 1, 1);
        Controls.Add(raiz);
    }
}
