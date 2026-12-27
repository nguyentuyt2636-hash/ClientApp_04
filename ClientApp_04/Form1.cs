using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientApp_04
{
    public partial class Form1 : Form
    {
        // Đối tượng dùng để kết nối Server
        private TcpClient client;

        public Form1()
        {
            InitializeComponent();
            InitializePriceTable();

            // Chỉnh kích thước giao diện
            ConnectPanel.Size = new Size(602, 293);
            btnConnect.Size = new Size(114, 26);
            btnDisconnect.Size = new Size(114, 26);

            // Trạng thái ban đầu
            btnDisconnect.Enabled = false;
            IbIStatus.Text = "Chưa Kết Nối";

            // Gắn sự kiện cho các nút (gỡ trước để tránh chạy 2 lần nếu Designer đã gắn sẵn)
            btnConnect.Click -= btnConnect_Click;
            btnConnect.Click += btnConnect_Click;
            btnDisconnect.Click -= btnDisconnect_Click;
            btnDisconnect.Click += btnDisconnect_Click;

            // Đóng kết nối khi tắt chương trình
            this.FormClosing -= Form1_FormClosing;
            this.FormClosing += Form1_FormClosing;
        }

        // ==============================
        // NÚT KẾT NỐI
        // ==============================
        private async void btnConnect_Click(object sender, EventArgs e)
        {
            string ip = txtIP.Text.Trim();
            string port = txtPort.Text.Trim();
            string name = txtClient.Text.Trim();

            // Kiểm tra dữ liệu nhập
            if (ip == "" || port == "" || name == "")
            {
                MessageBox.Show(
                    "Vui lòng nhập đầy đủ IP, Port và tên Client!",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // Kiểm tra địa chỉ IP
            if (!IPAddress.TryParse(ip, out IPAddress address))
            {
                MessageBox.Show(
                    "Địa chỉ IP không hợp lệ!",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            // Kiểm tra Port
            if (!int.TryParse(port, out int portNumber) || portNumber < 1 || portNumber > 65535)
            {
                MessageBox.Show(
                    "Port phải nằm trong khoảng 1 đến 65535!",
                    "Lỗi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            try
            {
                IbIStatus.Text = "Đang kết nối Server...";
                btnConnect.Enabled = false;

                client = new TcpClient();
                await client.ConnectAsync(address, portNumber);

                if (client.Connected)
                {
                    IbIStatus.Text = "Đã kết nối Server";
                    btnConnect.Enabled = false;
                    btnDisconnect.Enabled = true;

                    // Gửi tên Client lên Server (mỗi tin 1 dòng)
                    NetworkStream stream = client.GetStream();
                    byte[] helloBytes = Encoding.UTF8.GetBytes("HELLO|" + name + "\n");
                    await stream.WriteAsync(helloBytes, 0, helloBytes.Length);

                    // Bắt đầu vòng lặp nhận SNAPSHOT và UPDATE
                    _ = ReceiveDataAsync();

                    MessageBox.Show(
                        "Client " + name + " đã kết nối thành công!",
                        "Thông báo",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
            }
            catch (Exception ex)
            {
                CloseClientConnection();
                IbIStatus.Text = "Lỗi kết nối: " + ex.Message;
                btnConnect.Enabled = true;
                btnDisconnect.Enabled = false;

                MessageBox.Show(
                    "Không thể kết nối Server!\n" + ex.Message,
                    "Lỗi kết nối",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // ==============================
        // NÚT NGẮT KẾT NỐI
        // ==============================
        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                CloseClientConnection();

                IbIStatus.Text = "Đã ngắt kết nối";
                btnConnect.Enabled = true;
                btnDisconnect.Enabled = false;

                MessageBox.Show(
                    "Đã ngắt kết nối Server!",
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                IbIStatus.Text = "Lỗi: " + ex.Message;
            }
        }

        // ==============================
        // ĐÓNG KẾT NỐI AN TOÀN
        // ==============================
        private void CloseClientConnection()
        {
            if (client != null)
            {
                try
                {
                    client.Close();
                }
                catch
                {
                }
                client = null;
            }
        }

        // ==============================
        // ĐÓNG KẾT NỐI KHI THOÁT
        // ==============================
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            CloseClientConnection();
        }

        // ==============================
        // KHỞI TẠO BẢNG GIÁ (5 CỘT)
        // ==============================
        private void InitializePriceTable()
        {
            dgvPrice.AllowUserToAddRows = false;
            dgvPrice.ReadOnly = true;
            dgvPrice.RowHeadersVisible = false;
            dgvPrice.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvPrice.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            if (dgvPrice.Columns.Count == 0)
            {
                dgvPrice.Columns.Add("Ma", "Mã");
                dgvPrice.Columns.Add("Gia", "Giá");
                dgvPrice.Columns.Add("ThayDoi", "Thay đổi");
                dgvPrice.Columns.Add("PhanTram", "% thay đổi");
                dgvPrice.Columns.Add("ThoiGian", "Thời gian cập nhật");
            }
            else if (dgvPrice.Columns.Count >= 5)
            {
                dgvPrice.Columns[0].Name = "Ma";
                dgvPrice.Columns[1].Name = "Gia";
                dgvPrice.Columns[2].Name = "ThayDoi";
                dgvPrice.Columns[3].Name = "PhanTram";
                dgvPrice.Columns[4].Name = "ThoiGian";
            }

            if (dgvPrice.Columns["Gia"] != null)
                dgvPrice.Columns["Gia"].DefaultCellStyle.Format = "N0";

            if (dgvPrice.Columns["ThayDoi"] != null)
                dgvPrice.Columns["ThayDoi"].DefaultCellStyle.Format = "+#,##0;-#,##0;0";
        }


        // ==============================
        // TÌM SẢN PHẨM THEO MÃ
        // ==============================
        private DataGridViewRow FindProduct(string ma)
        {
            foreach (DataGridViewRow row in dgvPrice.Rows)
            {
                if (row.Cells["Ma"].Value != null &&
                    row.Cells["Ma"].Value.ToString() == ma)
                {
                    return row;
                }
            }
            return null;
        }

        // ==============================
        // SNAPSHOT - NẠP TOÀN BỘ DỮ LIỆU
        // Định dạng: SNAPSHOT|VNM,72000;FPT,135000;VCB,91000
        // ==============================
        private void ProcessSnapshot(string data)
        {
            dgvPrice.Rows.Clear();

            string[] products = data.Split(';');
            foreach (string product in products)
            {
                if (string.IsNullOrWhiteSpace(product))
                    continue;

                string[] info = product.Split(',');
                if (info.Length != 2)
                    continue;

                string ma = info[0].Trim();
                if (!decimal.TryParse(
                    info[1].Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal gia))
                {
                    continue;
                }

                dgvPrice.Rows.Add(
                    ma,
                    gia,
                    0m,
                    "0.00%",
                    DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")
                );
            }

            IbIStatus.Text = "Đã nhận SNAPSHOT";
        }

        // ==============================
        // UPDATE - CHỈ CẬP NHẬT DÒNG THAY ĐỔI
        // Định dạng: UPDATE|FPT|136500
        // ==============================
        private void ProcessUpdate(string ma, decimal giaMoi)
        {
            DataGridViewRow row = FindProduct(ma);
            if (row == null)
            {
                IbIStatus.Text = "Không tìm thấy mã: " + ma;
                return;
            }

            decimal giaCu = Convert.ToDecimal(row.Cells["Gia"].Value);
            decimal thayDoi = giaMoi - giaCu;
            decimal phanTram = giaCu != 0 ? (thayDoi / giaCu * 100) : 0;

            row.Cells["Gia"].Value = giaMoi;
            row.Cells["ThayDoi"].Value = thayDoi;
            row.Cells["PhanTram"].Value = phanTram.ToString("+0.00;-0.00;0.00") + "%";
            row.Cells["ThoiGian"].Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

            IbIStatus.Text = "Đã cập nhật: " + ma;
        }

        // ==============================
        // NHẬN DỮ LIỆU TỪ SERVER
        // ==============================
        private async Task ReceiveDataAsync()
        {
            TcpClient currentClient = client;
            if (currentClient == null)
                return;

            try
            {
                NetworkStream stream = currentClient.GetStream();
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
                {
                    while (currentClient.Connected)
                    {
                        string message = await reader.ReadLineAsync();
                        if (message == null)
                            break;

                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke(new Action(() =>
                            {
                                ProcessServerMessage(message);
                            }));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (client != null && !IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(() =>
                    {
                        IbIStatus.Text = "Lỗi nhận dữ liệu: " + ex.Message;
                    }));
                }
            }
            finally
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (client == currentClient)
                        {
                            CloseClientConnection();
                            btnConnect.Enabled = true;
                            btnDisconnect.Enabled = false;
                            IbIStatus.Text = "Đã ngắt kết nối";
                        }
                    }));
                }
            }
        }

        // ==============================
        // PHÂN TÍCH TIN NHẮN SERVER
        // ==============================
        private void ProcessServerMessage(string message)
        {
            string[] parts = message.Trim().Split('|');

            if (parts[0] == "SNAPSHOT")
            {
                if (parts.Length < 2)
                    return;

                ProcessSnapshot(parts[1]);
            }
            else if (parts[0] == "UPDATE")
            {
                if (parts.Length < 3)
                    return;

                string ma = parts[1].Trim();
                if (decimal.TryParse(
                    parts[2].Trim(),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out decimal giaMoi))
                {
                    ProcessUpdate(ma, giaMoi);
                }
            }
        }

        private void dvgPrices_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}


