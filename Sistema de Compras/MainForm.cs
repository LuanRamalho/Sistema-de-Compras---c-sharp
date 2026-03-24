using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Text.Json;
using System.Globalization; // Necessário para tratar o ponto decimal corretamente

namespace LojaApp
{
    public partial class MainForm : Form
    {
        private List<Produto> _produtos = new List<Produto>();
        private readonly string _dbPath = "compras_loja.json";

        private TextBox txtCodigo, txtNome, txtQuantidade, txtPreco, txtBusca, txtValorPago;
        private Label lblTotal, lblTroco;
        private DataGridView grid;

        public MainForm()
        {
            SetupInterface();
            LoadData();
            UpdateUI();
        }

        private void SetupInterface()
        {
            this.Text = "Sistema de Cadastro de Produtos";
            this.Size = new Size(900, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(116, 235, 213);

            // --- PAINEL SUPERIOR ---
            Panel topPanel = new Panel { Dock = DockStyle.Top, Height = 400, Padding = new Padding(20) };
            
            Panel formPanel = new Panel {
                Size = new Size(320, 360),
                Location = new Point(20, 20),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            Label title = new Label { 
                Text = "Cadastro", 
                Font = new Font("Segoe UI", 16, FontStyle.Bold), 
                Dock = DockStyle.Top, Height = 50, TextAlign = ContentAlignment.MiddleCenter 
            };
            
            txtCodigo = CreateInput(formPanel, "Código do Produto", 80);
            txtNome = CreateInput(formPanel, "Nome do Produto", 140);
            txtQuantidade = CreateInput(formPanel, "Quantidade", 200);
            txtPreco = CreateInput(formPanel, "Preço (ex: 3.50 ou 3,50)", 260);

            Button btnAdd = new Button { 
                Text = "Salvar / Atualizar", 
                Location = new Point(20, 300), 
                Size = new Size(275, 40),
                BackColor = Color.FromArgb(74, 144, 226),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnAdd.Click += (s, e) => SalvarProduto();
            
            formPanel.Controls.Add(title);
            formPanel.Controls.Add(btnAdd);
            topPanel.Controls.Add(formPanel);

            // --- ÁREA DE AÇÕES E FINANCEIRO ---
            lblTotal = new Label { Text = "Total: R$ 0,00", Font = new Font("Segoe UI", 22, FontStyle.Bold), Location = new Point(380, 30), AutoSize = true, ForeColor = Color.DarkOrange };
            
            Label lblPagar = new Label { Text = "Valor Pago:", Location = new Point(385, 90), AutoSize = true, Font = new Font("Segoe UI", 10) };
            txtValorPago = new TextBox { Location = new Point(480, 87), Width = 100 };
            txtValorPago.TextChanged += (s, e) => CalcularTroco();

            lblTroco = new Label { Text = "Troco: R$ 0,00", Font = new Font("Segoe UI", 22, FontStyle.Bold), Location = new Point(380, 120), AutoSize = true, ForeColor = Color.DarkGreen };
            
            Button btnEdit = new Button { 
                Text = "Modificar Selecionado", 
                Location = new Point(385, 210), 
                Size = new Size(190, 35), 
                BackColor = Color.FromArgb(255, 193, 7),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btnEdit.Click += (s, e) => CarregarParaEdicao();

            Button btnDel = new Button { 
                Text = "Excluir Selecionado", 
                Location = new Point(585, 210), 
                Size = new Size(190, 35), 
                BackColor = Color.IndianRed, 
                ForeColor = Color.White, 
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btnDel.Click += (s, e) => ExcluirProduto();

            Label lblBusca = new Label { Text = "Buscar Produto:", Location = new Point(385, 275), AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            txtBusca = new TextBox { Location = new Point(385, 305), Width = 400, Font = new Font("Segoe UI", 12) };
            txtBusca.TextChanged += (s, e) => FiltrarGrid();

            topPanel.Controls.AddRange(new Control[] { lblTotal, lblPagar, txtValorPago, lblTroco, btnEdit, btnDel, lblBusca, txtBusca });

            // --- PAINEL DA TABELA ---
            Panel gridPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 0, 20, 20) };
            grid = new DataGridView {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false
            };
            gridPanel.Controls.Add(grid);

            this.Controls.Add(gridPanel);
            this.Controls.Add(topPanel);
        }

        private void SalvarProduto()
        {
            try {
                if (string.IsNullOrWhiteSpace(txtCodigo.Text)) return;

                // Normaliza o texto substituindo ponto por vírgula para facilitar o parse em PT-BR
                string precoTexto = txtPreco.Text.Replace(".", ",");

                var prod = new Produto {
                    Codigo = txtCodigo.Text,
                    Nome = txtNome.Text,
                    Quantidade = int.Parse(txtQuantidade.Text),
                    Preco = decimal.Parse(precoTexto) 
                };

                _produtos.RemoveAll(p => p.Codigo == prod.Codigo);
                _produtos.Add(prod);

                UpdateUI();
                LimparCampos();
                SaveData();
            } catch { MessageBox.Show("Erro nos dados! Verifique se Quantidade e Preço são números."); }
        }

        private void CarregarParaEdicao()
        {
            if (grid.SelectedRows.Count > 0)
            {
                var prod = (Produto)grid.SelectedRows[0].DataBoundItem;
                txtCodigo.Text = prod.Codigo;
                txtNome.Text = prod.Nome;
                txtQuantidade.Text = prod.Quantidade.ToString();
                txtPreco.Text = prod.Preco.ToString("N2"); // Formata com 2 casas decimais
                txtCodigo.ReadOnly = true;
                txtNome.Focus();
            }
        }

        private void UpdateUI()
        {
            grid.DataSource = null;
            grid.DataSource = _produtos.OrderBy(p => p.Nome).ToList();
            
            // Formatação das colunas de dinheiro no Grid
            if (grid.Columns["Preco"] != null) grid.Columns["Preco"].DefaultCellStyle.Format = "C2";
            if (grid.Columns["SubTotal"] != null) grid.Columns["SubTotal"].DefaultCellStyle.Format = "C2";

            decimal total = _produtos.Sum(p => p.SubTotal);
            lblTotal.Text = $"Total: R$ {total:N2}";
            CalcularTroco();
        }

        private void CalcularTroco()
        {
            string pagoTexto = txtValorPago.Text.Replace(".", ",");
            decimal.TryParse(pagoTexto, out decimal pago);
            decimal total = _produtos.Sum(p => p.SubTotal);
            decimal troco = pago > total ? pago - total : 0;
            lblTroco.Text = $"Troco: R$ {troco:N2}";
        }

        private void ExcluirProduto()
        {
            if (grid.SelectedRows.Count > 0) {
                string cod = grid.SelectedRows[0].Cells["Codigo"].Value.ToString();
                _produtos.RemoveAll(p => p.Codigo == cod);
                UpdateUI();
                SaveData();
            }
        }

        private void LoadData() { try { if (File.Exists(_dbPath)) _produtos = JsonSerializer.Deserialize<List<Produto>>(File.ReadAllText(_dbPath)); } catch { } }
        private void SaveData() { File.WriteAllText(_dbPath, JsonSerializer.Serialize(_produtos, new JsonSerializerOptions { WriteIndented = true })); }
        private void FiltrarGrid() { grid.DataSource = _produtos.Where(p => p.Nome.ToLower().Contains(txtBusca.Text.ToLower())).ToList(); }
        private void LimparCampos() { txtCodigo.Clear(); txtNome.Clear(); txtQuantidade.Clear(); txtPreco.Clear(); txtCodigo.ReadOnly = false; txtCodigo.Focus(); }
        
        private TextBox CreateInput(Panel p, string labelText, int y) {
            p.Controls.Add(new Label { Text = labelText, Location = new Point(20, y - 22), AutoSize = true });
            TextBox tb = new TextBox { Location = new Point(20, y), Width = 275 };
            p.Controls.Add(tb); return tb;
        }
    }
}