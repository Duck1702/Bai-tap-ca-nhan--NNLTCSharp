using System.IO;
using System.Globalization;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Windows.Forms;

namespace Tuan08;

sealed class ReportScreen : Form
{
    readonly CrystalReportViewer viewer = new() { Dock = DockStyle.Fill, DisplayToolbar = true,
        DisplayStatusBar = false, ShowRefreshButton = false, ToolPanelView = ToolPanelViewType.None };
    ReportDocument current;

    public ReportScreen(bool chooseClass)
    {
        Init();
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        var classes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 235 };
        if (chooseClass)
        {
            Db.Bind(classes,Db.Classes(),"MaLop","TenLop");
            bar.Controls.Add(new Label { Text = "Tên lớp", AutoSize = true, Anchor = AnchorStyles.Left });
            bar.Controls.Add(classes);
        }
        var show = new Button { Text = "Show Report", AutoSize = true, Enabled = !chooseClass || classes.Items.Count > 0 };
        show.Click += (_,_) => Db.Run(() => {
            string id = chooseClass ? Convert.ToString(classes.SelectedValue) : "";
            LoadReport(Db.Students("",id), chooseClass ? $"Lớp: {id} – {classes.Text}" : "Tất cả các lớp");
        });
        bar.Controls.Add(show);
        Controls.Add(bar);
    }

    public ReportScreen(DataTable list, string scope)
    {
        Init();
        LoadReport(list,scope);
    }

    void Init()
    {
        Text = "Danh sách sinh viên · Crystal Reports";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1000,690);
        Controls.Add(viewer);
    }

    void LoadReport(DataTable list,string scope)
    {
        var print = new DataTable("SinhVien");
        print.Columns.Add("MaSinhVien");
        print.Columns.Add("HoTen");
        print.Columns.Add("NgaySinh");
        foreach (DataRow row in list.Rows)
            print.Rows.Add(row["MaSinhVien"],row["HoTen"],((DateTime)row["NgaySinh"]).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
        // Giữ tiêu đề và tổng 0 khi lớp trống. Công thức STT bỏ qua dòng trống.
        if (print.Rows.Count == 0) print.Rows.Add("","","");
        var next = new ReportDocument();
        try
        {
            next.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Reports","MyReport.rpt"));
            next.Database.Tables[0].SetDataSource(print);
            // Giá trị là chuỗi hiển thị. Nhân đôi dấu nháy theo cú pháp Crystal.
            next.DataDefinition.FormulaFields["PhamVi"].Text = "\"" + scope.Replace("\"","\u0022\u0022").Replace("\r"," ").Replace("\n"," ") + "\"";
            viewer.ReportSource = next;
        }
        catch { next.Close(); next.Dispose(); throw; }
        var previous = current;
        current = next;
        if (previous != null) { previous.Close(); previous.Dispose(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && current != null)
        {
            viewer.ReportSource = null;
            current.Close();
            current.Dispose();
            current = null;
        }
        base.Dispose(disposing);
    }
}
