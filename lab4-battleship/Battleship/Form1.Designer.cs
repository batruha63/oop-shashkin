namespace Battleship;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        txtHost = new TextBox();
        txtPort = new TextBox();
        btnHost = new Button();
        btnConnect = new Button();
        lblMyTitle = new Label();
        lblEnemyTitle = new Label();
        panelMyBoard = new Panel();
        panelEnemyBoard = new Panel();
        btnRearrange = new Button();
        lblTurn = new Label();
        lblStatus = new Label();
        btnManual = new Button();
        btnNewGame = new Button();
        btnBot = new Button();
        SuspendLayout();
        // 
        // txtHost
        // 
        txtHost.Location = new Point(20, 15);
        txtHost.Name = "txtHost";
        txtHost.Size = new Size(120, 31);
        txtHost.TabIndex = 0;
        txtHost.Text = "127.0.0.1";
        // 
        // txtPort
        // 
        txtPort.Location = new Point(150, 15);
        txtPort.Name = "txtPort";
        txtPort.Size = new Size(65, 31);
        txtPort.TabIndex = 1;
        txtPort.Text = "5000";
        // 
        // btnHost
        // 
        btnHost.Location = new Point(221, 12);
        btnHost.Name = "btnHost";
        btnHost.Size = new Size(129, 34);
        btnHost.TabIndex = 2;
        btnHost.Text = "Создать игру";
        btnHost.UseVisualStyleBackColor = true;
        // 
        // btnConnect
        // 
        btnConnect.Location = new Point(356, 12);
        btnConnect.Name = "btnConnect";
        btnConnect.Size = new Size(145, 34);
        btnConnect.TabIndex = 3;
        btnConnect.Text = "Подключиться";
        btnConnect.UseVisualStyleBackColor = true;
        btnConnect.Click += btnConnect_Click;
        // 
        // lblMyTitle
        // 
        lblMyTitle.AutoSize = true;
        lblMyTitle.Location = new Point(20, 52);
        lblMyTitle.Name = "lblMyTitle";
        lblMyTitle.Size = new Size(92, 25);
        lblMyTitle.TabIndex = 4;
        lblMyTitle.Text = "Мое поле";
        // 
        // lblEnemyTitle
        // 
        lblEnemyTitle.AutoSize = true;
        lblEnemyTitle.Location = new Point(380, 52);
        lblEnemyTitle.Name = "lblEnemyTitle";
        lblEnemyTitle.Size = new Size(145, 25);
        lblEnemyTitle.TabIndex = 5;
        lblEnemyTitle.Text = "Вражеское поле";
        // 
        // panelMyBoard
        // 
        panelMyBoard.Location = new Point(20, 76);
        panelMyBoard.Name = "panelMyBoard";
        panelMyBoard.Size = new Size(330, 330);
        panelMyBoard.TabIndex = 6;
        // 
        // panelEnemyBoard
        // 
        panelEnemyBoard.Location = new Point(380, 76);
        panelEnemyBoard.Name = "panelEnemyBoard";
        panelEnemyBoard.Size = new Size(330, 330);
        panelEnemyBoard.TabIndex = 7;
        // 
        // btnRearrange
        // 
        btnRearrange.Location = new Point(20, 420);
        btnRearrange.Name = "btnRearrange";
        btnRearrange.Size = new Size(171, 34);
        btnRearrange.TabIndex = 8;
        btnRearrange.Text = "Расставить заново";
        btnRearrange.UseVisualStyleBackColor = true;
        // 
        // lblTurn
        // 
        lblTurn.AutoSize = true;
        lblTurn.Location = new Point(419, 457);
        lblTurn.Name = "lblTurn";
        lblTurn.Size = new Size(214, 25);
        lblTurn.TabIndex = 9;
        lblTurn.Text = "Ожидание подключения";
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.Location = new Point(20, 457);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(372, 25);
        lblStatus.TabIndex = 10;
        lblStatus.Text = "Создайте игру или подключитесь по адресу";
        // 
        // btnManual
        // 
        btnManual.Location = new Point(197, 420);
        btnManual.Name = "btnManual";
        btnManual.Size = new Size(98, 34);
        btnManual.TabIndex = 11;
        btnManual.Text = "Вручную";
        btnManual.UseVisualStyleBackColor = true;
        // 
        // btnNewGame
        // 
        btnNewGame.Location = new Point(301, 420);
        btnNewGame.Name = "btnNewGame";
        btnNewGame.Size = new Size(134, 34);
        btnNewGame.TabIndex = 12;
        btnNewGame.Text = "Новая игра";
        btnNewGame.UseVisualStyleBackColor = true;
        // 
        // btnBot
        // 
        btnBot.Location = new Point(577, 15);
        btnBot.Name = "btnBot";
        btnBot.Size = new Size(133, 34);
        btnBot.TabIndex = 13;
        btnBot.Text = "Игра с ботом";
        btnBot.UseVisualStyleBackColor = true;
        // 
        // Form1
        // 
        AutoScaleDimensions = new SizeF(10F, 25F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(738, 484);
        Controls.Add(btnBot);
        Controls.Add(btnNewGame);
        Controls.Add(btnManual);
        Controls.Add(lblStatus);
        Controls.Add(lblTurn);
        Controls.Add(btnRearrange);
        Controls.Add(panelEnemyBoard);
        Controls.Add(panelMyBoard);
        Controls.Add(lblEnemyTitle);
        Controls.Add(lblMyTitle);
        Controls.Add(btnConnect);
        Controls.Add(btnHost);
        Controls.Add(txtPort);
        Controls.Add(txtHost);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Name = "Form1";
        Text = "Морской бой";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TextBox txtHost;
    private TextBox txtPort;
    private Button btnHost;
    private Button btnConnect;
    private Label lblMyTitle;
    private Label lblEnemyTitle;
    private Panel panelMyBoard;
    private Panel panelEnemyBoard;
    private Button btnRearrange;
    private Label lblTurn;
    private Label lblStatus;
    private Button btnManual;
    private Button btnNewGame;
    private Button btnBot;
}
