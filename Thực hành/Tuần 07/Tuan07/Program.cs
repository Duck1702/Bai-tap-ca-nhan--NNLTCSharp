using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Tuan07;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MenuForm());
    }
}

internal static class Db
{
    public static SqlConnection Open()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "dbsettings.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(path));
        var cn = new SqlConnection(settings.RootElement.GetProperty("ConnectionString").GetString());
        cn.Open();
        return cn;
    }

    public static DataTable Read(string sql, params SqlParameter[] parameters)
    {
        using var cn = Open();
        using var command = new SqlCommand(sql, cn);
        command.Parameters.AddRange(parameters);
        using var reader = command.ExecuteReader();
        var table = new DataTable();
        table.Load(reader);
        return table;
    }

    public static void Bind(ComboBox box, DataTable table, string key, string label)
    {
        box.ValueMember = key;
        box.DisplayMember = label;
        box.DataSource = table;
    }

    public static void Run(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            var message = ex is SqlException { Number: 547 } ? "Dữ liệu đang được sử dụng hoặc vi phạm ràng buộc." :
                ex is SqlException { Number: 2627 or 2601 } ? "Mã đã tồn tại." : ex.Message;
            MessageBox.Show(message, "Thực hành tuần 07", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

internal sealed class MenuForm : Form
{
    public MenuForm()
    {
        Text = "Thực hành tuần 07";
        ClientSize = new Size(700, 490);
        StartPosition = FormStartPosition.CenterScreen;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);
        FlowLayoutPanel Section(string title)
        {
            var page = new TabPage(title);
            tabs.TabPages.Add(page);
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(15), FlowDirection = FlowDirection.TopDown };
            page.Controls.Add(panel);
            return panel;
        }
        void Entry(FlowLayoutPanel panel, string label, Func<Form> create)
        {
            var button = new Button { Text = label, Width = 560, Height = 44 };
            button.Click += (_, _) => Db.Run(() => { using var form = create(); form.ShowDialog(this); });
            panel.Controls.Add(button);
        }
        var a = Section("07a · DataSet");
        Entry(a, "Bài mẫu · Quản lý khoa", () => new Editor("Khoa"));
        Entry(a, "Tại lớp 1 · Lớp học theo khoa", () => new Editor("Lop"));
        Entry(a, "Tại lớp 2 · Sinh viên theo lớp", () => new Editor("SinhVien"));
        Entry(a, "Nâng cao · Danh mục hàng hóa", () => new Editor("DMHang"));
        Entry(a, "Về nhà · Điểm theo sinh viên và môn học", () => new Editor("Diem"));
        var b = Section("07b · Nhập trên form");
        Entry(b, "Bài mẫu · Quản lý khoa", () => new Editor("Khoa", commandMode:true));
        Entry(b, "Tại lớp · Tìm sinh viên theo khoa và lớp", () => new Editor("SinhVien", commandMode:true));
        Entry(b, "Về nhà · Phiếu nhập hàng", () => new Receipt());
        var c = Section("07c · Nhập trên lưới");
        foreach (var (table, label) in new[] { ("SinhVien","Bài mẫu · Sinh viên"), ("Diem","Tại lớp · Điểm"), ("Lop","Về nhà · Lớp học") })
            Entry(c, label, () => new Editor(table, gridMode:true));
    }
}
