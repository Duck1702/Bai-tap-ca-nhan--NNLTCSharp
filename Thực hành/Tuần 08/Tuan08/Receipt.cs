#nullable enable
using System.Data;
using System.Drawing.Printing;
using System.Data.SqlClient;
using System.Linq;

namespace Tuan08;

internal sealed class Receipt : Form
{
    readonly TextBox code = new() { MaxLength = 20 };
    readonly DateTimePicker date = new() { Format = DateTimePickerFormat.Short };
    readonly ComboBox supplier = Box(), receipt = Box(), product = Box();
    readonly TextBox total = new() { Enabled = false }, price = new() { Enabled = false };
    readonly NumericUpDown quantity = new() { Maximum = int.MaxValue };
    readonly DataGridView lines = new() { ReadOnly = true, Dock = DockStyle.Fill, AllowUserToAddRows = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    DataTable headers = new(), details = new(), products = new();
    bool loading;
    string CurrentId => Convert.ToString(receipt.SelectedValue) ?? "";
    string ProductId => Convert.ToString(product.SelectedValue) ?? "";
    DataRow? Header => headers.Rows.Find(CurrentId);
    DataRow? Line => details.AsEnumerable().FirstOrDefault(r => Equals(r["MaPN"],CurrentId) && Equals(r["MaSP"],ProductId));
    decimal UnitPrice => Convert.ToDecimal(Line?["DonGia"] ?? products.Rows.Find(ProductId)?["DonGia"] ?? 0m);
    static ComboBox Box() => new() { DropDownStyle = ComboBoxStyle.DropDownList };
    static Button Button(string title,Action action)
    {
        var b = new Button { Text = title, AutoSize = true };
        b.Click += (_,_) => Db.Run(action);
        return b;
    }
    static GroupBox Group(string title, params (string,Control)[] controls)
    {
        var box = new GroupBox { Text = title, Dock = DockStyle.Top, Height = 96 };
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6) };
        box.Controls.Add(panel);
        foreach (var (label,input) in controls)
        {
            var field = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true };
            field.Controls.Add(new Label { Text = label, AutoSize = true });
            field.Controls.Add(input);
            panel.Controls.Add(field);
        }
        return box;
    }
    public Receipt()
    {
        Text = "Bài 13 · Phiếu nhập hàng";
        ClientSize = new Size(975,580);
        MinimumSize = new Size(890,480);
        StartPosition = FormStartPosition.CenterParent;
        var header = Group("Phiếu nhập",("Mã phiếu",code),("Ngày nhập",date),("Mã nhà cung cấp",supplier),("Thành tiền",total),
            ("",Button("Tạo phiếu nhập",Create)),("",Button("Phiếu mới",NewHeader)));
        var detail = Group("Chi tiết phiếu nhập",("Mã phiếu nhập",receipt),("Mã sản phẩm",product),("Đơn giá",price),
            ("Số lượng",quantity),("",Button("Thêm sản phẩm",() => Change("add"))),("",Button("In phiếu nhập",Print)));
        Controls.Add(lines);
        Controls.Add(detail);
        Controls.Add(header);
        var menu = new ContextMenuStrip();
        menu.Items.Add("Sửa số lượng",null,(_,_) => Db.Run(() => Change("edit")));
        menu.Items.Add("Xóa chi tiết",null,(_,_) => Db.Run(() => Change("delete")));
        lines.ContextMenuStrip = menu;
        menu.Opening += (_,e) => e.Cancel = lines.SelectedRows.Count != 1 || Line == null;
        lines.CellMouseDown += (_,e) => {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var row = lines.Rows[e.RowIndex];
            bool same = row.Selected && CurrentId == Convert.ToString(row.Cells["MaPN"].Value)
                && ProductId == Convert.ToString(row.Cells["MaSP"].Value);
            lines.CurrentCell = row.Cells[e.ColumnIndex];
            if (!same || e.Button != MouseButtons.Right) PickLine(row);
        };
        lines.KeyUp += (_,e) => { if (lines.CurrentRow != null && e.KeyCode is Keys.Up or Keys.Down or Keys.Enter) PickLine(lines.CurrentRow); };
        products = Db.Read("SELECT MaSP, TenSP, DonGia FROM dbo.SanPham ORDER BY MaSP");
        products.PrimaryKey = [products.Columns["MaSP"]!];
        Db.Bind(product,products,"MaSP","MaSP");
        Db.Bind(supplier,Db.Read("SELECT MaNCC,TenNCC FROM dbo.NCC ORDER BY MaNCC"),"MaNCC","MaNCC");
        receipt.SelectedIndexChanged += (_,_) => { if (!loading) Db.Run(ShowHeader); };
        product.SelectedIndexChanged += (_,_) => Preview();
        quantity.ValueChanged += (_,_) => Preview();
        Reload("");
        Shown += (_,_) => code.Focus();
    }

    void Reload(string id)
    {
        loading = true;
        try
        {
            headers = Db.Read("SELECT * FROM dbo.PhieuNhap ORDER BY MaPN");
            headers.PrimaryKey = [headers.Columns["MaPN"]!];
            Db.Bind(receipt,headers,"MaPN","MaPN");
            receipt.SelectedIndex = -1;
            if (id != "") receipt.SelectedValue = id;
        }
        finally { loading = false; }
        ShowHeader();
    }
    void NewHeader() { receipt.SelectedIndex = -1; ShowHeader(); code.Focus(); }

    void ShowHeader()
    {
        var row = Header;
        code.Enabled = supplier.Enabled = date.Enabled = row == null;
        code.Text = CurrentId;
        date.Value = row == null ? DateTime.Today : (DateTime)row["NgayNhap"];
        if (row != null) supplier.SelectedValue = row["MaNCC"];
        details = Db.Read("SELECT MaPN,MaSP,DonGia,SoLuong FROM dbo.ChiTietPhieuNhap WHERE @id='' OR MaPN=@id ORDER BY MaPN,MaSP",new SqlParameter("@id",CurrentId));
        lines.DataSource = details;
        string[] labels = ["Mã phiếu nhập","Mã sản phẩm","Đơn giá","Số lượng"];
        for (int i=0;i<labels.Length;i++) lines.Columns[i].HeaderText = labels[i];
        lines.ClearSelection();
        quantity.Value = 0;
        Preview();
    }
    void Preview()
    {
        if (loading) return;
        price.Text = UnitPrice.ToString("N2");
        decimal saved = Convert.ToDecimal(Header?["ThanhTien"] ?? 0m);
        total.Text = (saved + (Header == null ? 0 : quantity.Value * UnitPrice)).ToString("N2");
    }
    void PickLine(DataGridViewRow selected)
    {
        if (selected.DataBoundItem is not DataRowView view) return;
        var row = view.Row;
        if (CurrentId != (string)row["MaPN"]) receipt.SelectedValue = row["MaPN"];
        product.SelectedValue = row["MaSP"];
        quantity.Value = (int)row["SoLuong"];
        foreach (DataGridViewRow r in lines.Rows)
            if (Equals(r.Cells["MaSP"].Value,ProductId)) r.Selected = true;
        // Khi chỉ chọn một dòng, hiển thị tổng đã lưu của phiếu.
        total.Text = Convert.ToDecimal(Header?["ThanhTien"] ?? 0m).ToString("N2");
    }
    void Create()
    {
        string id = code.Text.Trim();
        if (Header != null || id.Length == 0 || supplier.SelectedIndex < 0)
            throw new ArgumentException("Chọn Phiếu mới, nhập mã phiếu và chọn nhà cung cấp.");
        using var cn = Db.Open();
        using var cmd = new SqlCommand("INSERT dbo.PhieuNhap(MaPN,NgayNhap,MaNCC) VALUES(@id,@date,@supplier)",cn);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@date",date.Value.Date);
        cmd.Parameters.AddWithValue("@supplier",supplier.SelectedValue!);
        cmd.ExecuteNonQuery();
        Reload(id);
    }
    void Change(string operation)
    {
        if (Header == null || ProductId == "") throw new ArgumentException("Chọn mã phiếu và mã sản phẩm.");
        if (operation != "delete" && quantity.Value <= 0) throw new ArgumentException("Số lượng phải lớn hơn 0.");
        if (operation == "delete" && MessageBox.Show("Xóa sản phẩm khỏi phiếu?","Phiếu nhập",MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        var id = CurrentId;
        using var cn = Db.Open();
        using var tx = cn.BeginTransaction();
        using var cmd = new SqlCommand("",cn,tx);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@sp",ProductId);
        cmd.Parameters.AddWithValue("@qty",(int)quantity.Value);
        cmd.CommandText = "SELECT MaPN FROM dbo.PhieuNhap WITH (UPDLOCK,HOLDLOCK) WHERE MaPN=@id";
        if (cmd.ExecuteScalar() == null) throw new InvalidOperationException("Phiếu không còn tồn tại.");
        cmd.CommandText = operation switch {
            "add" => """
                UPDATE dbo.ChiTietPhieuNhap SET SoLuong=SoLuong+@qty WHERE MaPN=@id AND MaSP=@sp;
                IF @@ROWCOUNT=0 INSERT dbo.ChiTietPhieuNhap(MaPN,MaSP,DonGia,SoLuong)
                    SELECT @id,MaSP,DonGia,@qty FROM dbo.SanPham WHERE MaSP=@sp;
                """,
            "edit" => "UPDATE dbo.ChiTietPhieuNhap SET SoLuong=@qty WHERE MaPN=@id AND MaSP=@sp",
            _ => "DELETE dbo.ChiTietPhieuNhap WHERE MaPN=@id AND MaSP=@sp" };
        if (cmd.ExecuteNonQuery() == 0) throw new DBConcurrencyException("Sản phẩm hoặc chi tiết không còn tồn tại.");
        cmd.CommandText = """
            UPDATE dbo.PhieuNhap SET ThanhTien=COALESCE(
                (SELECT SUM(DonGia*SoLuong) FROM dbo.ChiTietPhieuNhap WHERE MaPN=@id),0) WHERE MaPN=@id
            """;
        cmd.ExecuteNonQuery();
        tx.Commit();
        Reload(id);
    }
    void Print()
    {
        if (Header == null) throw new ArgumentException("Chọn phiếu cần in.");
        int index = 0;
        using var doc = new PrintDocument();
        doc.BeginPrint += (_,_) => index = 0;
        doc.PrintPage += (_,e) => {
            var area = e.MarginBounds;
            float y = area.Top;
            void LineText(string s) { e.Graphics!.DrawString(s,Font,Brushes.Black,area.Left,y); y += 26; }
            LineText($"PHIẾU NHẬP {CurrentId}     {date.Value:dd/MM/yyyy}     NCC {supplier.Text}");
            LineText("Mã sản phẩm       Đơn giá       Số lượng       Thành tiền");
            while (index < details.Rows.Count && y < area.Bottom-55)
            {
                var r = details.Rows[index++];
                LineText($"{r["MaSP"]}          {r["DonGia"]:N2}          {r["SoLuong"]}          {(decimal)r["DonGia"]*(int)r["SoLuong"]:N2}");
            }
            e.HasMorePages = index < details.Rows.Count;
            if (!e.HasMorePages) LineText($"Tổng tiền: {Header["ThanhTien"]:N2}");
        };
        using var preview = new PrintPreviewDialog { Document = doc, Width = 850, Height = 600 };
        preview.ShowDialog(this);
    }
}
