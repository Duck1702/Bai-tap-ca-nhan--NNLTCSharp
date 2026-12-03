global using System;
global using System.Data;
global using System.Drawing;
global using System.Windows.Forms;
using System.Configuration;
using System.Data.SqlClient;

namespace Tuan08;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Menu());
    }
}

static class Db
{
    public static SqlConnection Open()
    {
        var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["QLSinhVien"].ConnectionString);
        cn.Open();
        return cn;
    }

    public static DataTable Read(string sql, params SqlParameter[] parameters)
    {
        using var cn = Open();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddRange(parameters);
        var table = new DataTable();
        using var reader = cmd.ExecuteReader();
        table.Load(reader);
        return table;
    }

    public static void Bind(ComboBox combo, DataTable table, string key, string label)
    {
        combo.DisplayMember = label;
        combo.ValueMember = key;
        combo.DataSource = table;
    }

    public static DataTable Classes(string department = "") =>
        Read("SELECT MaLop,TenLop FROM dbo.Lop WHERE @dept='' OR MaKhoa=@dept ORDER BY TenLop", new SqlParameter("@dept",department));

    public static DataTable Students(string department, string classId) =>
        Read(@"SELECT s.MaSinhVien,s.HoTen,s.NgaySinh,s.MaLop,l.TenLop
               FROM dbo.SinhVien s JOIN dbo.Lop l ON l.MaLop=s.MaLop
               WHERE (@dept='' OR l.MaKhoa=@dept) AND (@class='' OR l.MaLop=@class)
               ORDER BY s.MaSinhVien", new SqlParameter("@dept",department), new SqlParameter("@class",classId));

    public static void Run(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            string message = ex is SqlException { Number: 547 } ? "Dữ liệu đang được sử dụng hoặc mã lớp không hợp lệ." :
                ex is SqlException { Number: 2601 or 2627 } ? "Mã đã tồn tại." : ex.GetBaseException().Message;
            MessageBox.Show(message,"Thực hành tuần 08",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
    }
}

sealed class Menu : Form
{
    public Menu()
    {
        Text = "Thực hành tuần 08 · Crystal Reports";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(565,255);
        var menu = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), FlowDirection = FlowDirection.TopDown };
        Controls.Add(menu);
        void Add(string title, Func<Form> create)
        {
            var b = new Button { Text = title, Width = 510, Height = 44 };
            b.Click += (_,_) => Db.Run(() => { using var screen = create(); screen.ShowDialog(this); });
            menu.Controls.Add(b);
        }
        Add("Bài mẫu · Danh sách tất cả sinh viên", () => new ReportScreen(false));
        Add("Bài 1 · In danh sách sinh viên theo lớp", () => new ReportScreen(true));
        Add("Bài 2 · Quản lý sinh viên và xem in", () => new StudentsForm());
        Add("Bài 13 · Phiếu nhập hàng", () => new Receipt());
    }
}
