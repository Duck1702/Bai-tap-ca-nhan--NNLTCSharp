using System.Data;
using Microsoft.Data.SqlClient;

namespace Tuan07;

internal sealed class Editor : Form
{
    enum Mode { View, Add, Edit, Search }
    Mode mode;
    readonly string entity;
    readonly bool gridMode, commandMode;
    readonly DataSet data = new();
    readonly Dictionary<string, Control> inputs = new();
    readonly Dictionary<string, ComboBox> filters = new();
    readonly Dictionary<string, (string Table, string Name)> references = new()
    {
        ["MaKhoa"] = ("Khoa","TenKhoa"), ["MaLop"] = ("Lop","TenLop"),
        ["MaSinhVien"] = ("SinhVien","HoTen"), ["MaMonHoc"] = ("MonHoc","TenMonHoc"),
        ["MaChatLieu"] = ("DMChatLieu","TenChatLieu")
    };
    static readonly Dictionary<string,string> labels = new()
    {
        ["DMChatLieu"]="Chất liệu", ["MonHoc"]="Môn học",
        ["Khoa"]="Khoa", ["Lop"]="Lớp học", ["SinhVien"]="Sinh viên", ["Diem"]="Điểm",
        ["DMHang"]="Hàng hóa", ["MaKhoa"]="Mã khoa", ["TenKhoa"]="Tên khoa", ["MaLop"]="Mã lớp",
        ["TenLop"]="Tên lớp", ["MaSinhVien"]="Mã sinh viên", ["HoTen"]="Họ tên",
        ["NgaySinh"]="Ngày sinh", ["MaMonHoc"]="Mã môn học", ["MaHang"]="Mã hàng",
        ["TenHang"]="Tên hàng", ["MaChatLieu"]="Chất liệu", ["SoLuong"]="Số lượng",
        ["DonGiaNhap"]="Đơn giá nhập", ["DonGiaBan"]="Đơn giá bán", ["Hinh"]="Hình ảnh", ["GhiChu"]="Ghi chú"
    };
    readonly DataGridView grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToDeleteRows = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    readonly FlowLayoutPanel filterBar = new() { AutoSize = true, Dock = DockStyle.Fill };
    readonly TableLayoutPanel fields = new() { ColumnCount = 4, AutoSize = true, Anchor = AnchorStyles.None };
    readonly FlowLayoutPanel buttons = new() { AutoSize = true, Anchor = AnchorStyles.None };
    readonly Dictionary<string,Button> actions = new();
    readonly PictureBox photo = new() { Size = new Size(120,85), SizeMode = PictureBoxSizeMode.Zoom };
    static readonly string imageDir = Path.Combine(AppContext.BaseDirectory,"HinhAnh");
    DataTable Table => data.Tables[entity]!;
    DataRow? Selected => grid.SelectedRows.Count == 1 ? (grid.SelectedRows[0].DataBoundItem as DataRowView)?.Row : null;
    bool IsKey(string name) => Table.PrimaryKey.Any(c => c.ColumnName == name);
    bool IsLookup(string name) => references.TryGetValue(name,out var target) && target.Table != entity;

    public Editor(string entity, bool gridMode = false, bool commandMode = false)
    {
        this.entity = entity;
        this.gridMode = gridMode;
        this.commandMode = commandMode;
        Text = labels[entity] + (gridMode ? " · Nhập trên lưới" : "");
        ClientSize = new Size(990,610);
        MinimumSize = new Size(780,500);
        StartPosition = FormStartPosition.CenterParent;
        using var cn = Db.Open();
        using var adapter = new SqlDataAdapter("SELECT * FROM dbo." + entity, cn);
        adapter.MissingSchemaAction = MissingSchemaAction.AddWithKey;
        adapter.Fill(data, entity);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(8) };
        for (int i=0; i<3; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        Controls.Add(layout);
        layout.Controls.Add(filterBar,0,0);
        layout.Controls.Add(fields,0,1);
        layout.Controls.Add(buttons,0,2);
        layout.Controls.Add(grid,0,3);
        if (commandMode && entity == "SinhVien") AddFilter("MaKhoa");
        foreach (DataColumn column in Table.Columns) AddField(column);
        if (commandMode && entity == "SinhVien")
        {
            filters["MaKhoa"].SelectedIndexChanged += (_,_) => Cascade();
            Cascade();
            var find = new Button { Text = "Tìm kiếm", AutoSize = true };
            find.Click += (_,_) => ApplyFilters();
            filterBar.Controls.Add(find);
        }
        Button("Thêm", () => Start(Mode.Add));
        Button("Sửa", () => Start(Mode.Edit));
        Button("Xóa", Delete);
        Button("Lưu", Save);
        Button("Hủy", () => { grid.CancelEdit(); Table.RejectChanges(); Start(Mode.View); });
        if (entity == "DMHang")
        {
            Button("Tìm kiếm", () => { if (mode == Mode.Search) SearchGoods(); else Start(Mode.Search); });
            Button("Xem tất cả", () => { Table.DefaultView.RowFilter = ""; Start(Mode.View); });
            var open = Button("Mở hình", PickImage);
            open.Enabled = false;
            fields.Controls.Add(photo, 3, 4);
        }
        Button("Đóng", Close);
        if (!gridMode && !commandMode)
        {
            foreach (var col in inputs.Keys.Where(IsLookup))
            {
                var keyColumn = new DataGridViewTextBoxColumn { Name = col + "HienThi", DataPropertyName = col, HeaderText = "Mã " + labels[references[col].Table].ToLower() };
                grid.Columns.Insert(grid.Columns[col]!.Index,keyColumn);
            }
            if (entity == "Diem")
            {
                var classColumn = new DataGridViewTextBoxColumn { Name = "LopHienThi", HeaderText = "Tên lớp" };
                grid.Columns.Add(classColumn);
                var classes = Lookup("MaLop");
                grid.CellFormatting += (_,e) =>
                {
                    if (e.ColumnIndex != classColumn.Index || grid.Rows[e.RowIndex].DataBoundItem is not DataRowView view) return;
                    var student = Lookup("MaSinhVien").AsEnumerable().FirstOrDefault(r => Equals(r["MaSinhVien"],view.Row["MaSinhVien"]));
                    e.Value = classes.AsEnumerable().FirstOrDefault(r => Equals(r["MaLop"],student?["MaLop"]))?["TenLop"];
                    e.FormattingApplied = true;
                };
            }
        }
        grid.DataSource = Table.DefaultView;
        grid.SelectionChanged += (_,_) => { if (mode == Mode.View || gridMode) ShowSelection(); };
        grid.CellBeginEdit += (_,e) =>
        {
            if (mode == Mode.Add && grid.Rows[e.RowIndex].DataBoundItem is DataRowView row &&
                row.Row.RowState != DataRowState.Added && !row.IsNew) e.Cancel = true;
        };
        grid.DataError += (_,e) => { e.ThrowException = false; MessageBox.Show("Kiểm tra kiểu dữ liệu và khóa chính của dòng."); };
        Start(Mode.View);
        Shown += (_,_) => ClearSelection();
    }

    Button Button(string name, Action action)
    {
        var b = new Button { Text = name, AutoSize = true };
        b.Click += (_,_) => Db.Run(action);
        buttons.Controls.Add(b);
        return actions[name] = b;
    }

    DataTable Lookup(string col)
    {
        var (table,label) = references[col];
        if (!data.Tables.Contains(table))
        {
            var lookup = Db.Read("SELECT * FROM dbo." + table + " ORDER BY " + label);
            lookup.TableName = table;
            data.Tables.Add(lookup);
        }
        return data.Tables[table]!;
    }

    void AddFilter(string col)
    {
        string label = references[col].Name;
        var options = Lookup(col).DefaultView.ToTable(false,col,label);
        var first = options.NewRow();
        first.ItemArray = ["", "Tất cả " + labels[references[col].Table].ToLower()];
        options.Rows.InsertAt(first,0);
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 175 };
        Db.Bind(box,options,col,references[col].Name);
        filters[col] = box;
        filterBar.Controls.Add(new Label { Text = labels[references[col].Table], AutoSize = true, Anchor = AnchorStyles.Left });
        filterBar.Controls.Add(box);
        if (!commandMode) box.SelectedIndexChanged += (_,_) => ApplyFilters();
    }

    void Cascade()
    {
        var department = Convert.ToString(filters["MaKhoa"].SelectedValue);
        var list = Lookup("MaLop").AsEnumerable().Where(r => string.IsNullOrEmpty(department) || (string)r["MaKhoa"] == department);
        var options = new DataTable();
        options.Columns.Add("MaLop"); options.Columns.Add("TenLop");
        options.Rows.Add("", "Tất cả lớp");
        foreach (var r in list) options.Rows.Add(r["MaLop"],r["TenLop"]);
        Db.Bind(filters["MaLop"],options,"MaLop","TenLop");
    }

    void ApplyFilters()
    {
        var terms = new List<string>();
        foreach (var (col,box) in filters)
        {
            string value = Convert.ToString(box.SelectedValue) ?? "";
            if (value == "") continue;
            if (col == "MaKhoa" && commandMode)
            {
                var codes = Lookup("MaLop").AsEnumerable().Where(r => (string)r[col] == value)
                    .Select(r => Quote(r["MaLop"].ToString()!)).ToArray();
                terms.Add(codes.Length == 0 ? "1=0" : "MaLop IN (" + string.Join(",",codes) + ")");
            }
            else terms.Add(col + "=" + Quote(value));
        }
        Table.DefaultView.RowFilter = string.Join(" AND ",terms);
        ClearSelection();
    }
    static string Quote(string s) => "'" + s.Replace("'","''") + "'";

    void AddField(DataColumn column)
    {
        string col = column.ColumnName;
        Control input;
        DataGridViewColumn display;
        if (IsLookup(col))
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            var lookup = Lookup(col);
            Db.Bind(box,lookup.Copy(),col,references[col].Name);
            input = box;
            display = new DataGridViewComboBoxColumn { DataSource = lookup, ValueMember = col, DisplayMember = references[col].Name,
                DisplayStyle = gridMode ? DataGridViewComboBoxDisplayStyle.DropDownButton : DataGridViewComboBoxDisplayStyle.Nothing };
            if (!gridMode && entity != "DMHang") AddFilter(col);
        }
        else
        {
            input = col == "NgaySinh" ? new DateTimePicker { Format = DateTimePickerFormat.Short } : new TextBox();
            display = new DataGridViewTextBoxColumn();
        }
        int n = inputs.Count;
        inputs[col] = input;
        input.Width = 190;
        fields.Controls.Add(new Label { Text = IsLookup(col) ? labels[references[col].Table] : labels[col], AutoSize = true, Anchor = AnchorStyles.Left }, n%2*2,n/2);
        fields.Controls.Add(input,n%2*2+1,n/2);
        display.Name = display.DataPropertyName = col;
        display.HeaderText = IsLookup(col) ? labels[references[col].Table] : labels[col];
        grid.Columns.Add(display);
    }

    void ClearSelection()
    {
        grid.ClearSelection();
        ShowSelection();
    }

    void ShowSelection()
    {
        if (mode == Mode.View) actions["Sửa"].Enabled = actions["Xóa"].Enabled = Selected != null;
        if (Selected is not { } row || row.RowState == DataRowState.Deleted) return;
        foreach (var (col, control) in inputs)
        {
            if (control is ComboBox combo) combo.SelectedValue = row[col];
            else if (control is DateTimePicker date && row[col] is DateTime d) date.Value = d;
            else control.Text = Convert.ToString(row[col]);
        }
        if (entity == "DMHang") Preview();
    }

    void Start(Mode next)
    {
        mode = next;
        bool writing = next == Mode.Add || next == Mode.Edit;
        grid.Enabled = gridMode || next == Mode.View;
        grid.ReadOnly = !gridMode || !writing;
        grid.AllowUserToAddRows = gridMode && next == Mode.Add;
        foreach (DataGridViewColumn col in grid.Columns)
            col.ReadOnly = grid.ReadOnly || (next == Mode.Edit && IsKey(col.Name));
        filterBar.Enabled = next == Mode.View;
        actions["Thêm"].Enabled = next == Mode.View;
        actions["Sửa"].Enabled = actions["Xóa"].Enabled = next == Mode.View && Selected != null;
        actions["Lưu"].Enabled = writing;
        actions["Hủy"].Enabled = next != Mode.View;
        if (entity == "DMHang")
        {
            actions["Tìm kiếm"].Enabled = next is Mode.Search or Mode.View;
            actions["Xem tất cả"].Enabled = !writing;
            actions["Mở hình"].Enabled = writing;
        }
        foreach (var (col,input) in inputs)
        {
            input.Enabled = !gridMode && col != "Hinh" && (next == Mode.Search || next == Mode.Add || next == Mode.Edit && !IsKey(col));
            if (next != Mode.Add && next != Mode.Search) continue;
            if (input is ComboBox box)
            {
                box.SelectedIndex = -1;
                if (next == Mode.Add && filters.TryGetValue(col,out var f)) box.SelectedValue = f.SelectedValue ?? "";
            }
            else if (input is DateTimePicker date) date.Value = DateTime.Today;
            else input.Text = "";
        }
        if (next == Mode.View) { ClearSelection(); }
        else if (gridMode && next == Mode.Add) grid.CurrentCell = grid.Rows[grid.NewRowIndex].Cells[0];
        else inputs.Values.FirstOrDefault(i => i.Enabled)?.Focus();
        if (entity == "DMHang") Preview();
    }

    void Preview()
    {
        photo.Image?.Dispose();
        photo.Image = null;
        string path = Path.Combine(imageDir,Path.GetFileName(inputs["Hinh"].Text));
        if (File.Exists(path))
        {
            using var bitmap = Image.FromFile(path);
            photo.Image = new Bitmap(bitmap);
        }
    }
    void PickImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Hình ảnh|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var check = Image.FromFile(dialog.FileName);
        Directory.CreateDirectory(imageDir);
        string name = Guid.NewGuid().ToString("N") + Path.GetExtension(dialog.FileName);
        File.Copy(dialog.FileName,Path.Combine(imageDir,name));
        inputs["Hinh"].Text = name;
        Preview();
    }
    void SearchGoods()
    {
        var terms = new List<string>();
        foreach (var (col,control) in inputs)
        {
            var text = control is ComboBox box ? Convert.ToString(box.SelectedValue) ?? "" : control.Text.Trim();
            if (text == "") continue;
            var literal = string.Concat(text.Select(c => "[]%*".Contains(c) ? "["+c+"]" : c.ToString()));
            if (Table.Columns[col]!.DataType == typeof(string))
                terms.Add(col + (control is ComboBox ? "=" + Quote(text) : " LIKE " + Quote("%"+literal+"%")));
            else if (decimal.TryParse(text,out var amount)) terms.Add(col + "=" + amount.ToString(System.Globalization.CultureInfo.InvariantCulture));
            else throw new ArgumentException("Giá trị số chưa hợp lệ.");
        }
        Table.DefaultView.RowFilter = string.Join(" AND ",terms);
        Start(Mode.View);
    }

    void ValidateRow(DataRow row)
    {
        foreach (DataColumn col in Table.Columns)
        {
            object value = row[col];
            if (!col.AllowDBNull && string.IsNullOrWhiteSpace(Convert.ToString(value)))
                throw new ArgumentException("Vui lòng nhập " + labels[col.ColumnName].ToLower() + ".");
            if (IsLookup(col.ColumnName) && !Lookup(col.ColumnName).AsEnumerable().Any(r => Equals(r[col.ColumnName],value)))
                throw new ArgumentException("Giá trị tham chiếu không hợp lệ.");
        }
        if (entity == "Diem" && (decimal)row["Diem"] is < 0 or > 10) throw new ArgumentException("Điểm phải từ 0 đến 10.");
        if (entity == "SinhVien" && (DateTime)row["NgaySinh"] > DateTime.Today) throw new ArgumentException("Ngày sinh vượt quá ngày hiện tại.");
    }

    void Save()
    {
        if (gridMode)
        {
            if (!grid.EndEdit()) return;
            BindingContext![Table.DefaultView]!.EndCurrentEdit();
        }
        try
        {
            if (!gridMode)
            {
                var row = mode == Mode.Add ? Table.NewRow() : Selected ?? throw new InvalidOperationException("Hãy chọn dòng cần sửa.");
                row.BeginEdit();
                try
                {
                    foreach (var (col,control) in inputs)
                    {
                        object? value = control switch { ComboBox cb => cb.SelectedValue, DateTimePicker dt => dt.Value.Date, _ => control.Text.Trim() };
                        row[col] = value is null || Equals(value,"") ? DBNull.Value : value;
                    }
                    ValidateRow(row);
                    row.EndEdit();
                    if (mode == Mode.Add) Table.Rows.Add(row);
                }
                catch { row.CancelEdit(); throw; }
            }
            foreach (DataRow row in Table.Rows)
                if (row.RowState is DataRowState.Added or DataRowState.Modified) ValidateRow(row);
            Persist();
        }
        catch { if (!gridMode) Table.RejectChanges(); throw; }
        Start(Mode.View);
        MessageBox.Show("Đã lưu dữ liệu.");
    }

    void Delete()
    {
        if (Selected is not {} row || MessageBox.Show("Xóa dòng đang chọn?",Text,MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        string? child = entity switch { "Khoa" => "Lop", "Lop" => "SinhVien", "SinhVien" => "Diem", _ => null };
        if (child != null)
        {
            string key = Table.PrimaryKey[0].ColumnName;
            if (Db.Read($"SELECT TOP 1 {key} FROM dbo.{child} WHERE {key}=@id",new SqlParameter("@id",row[key])).Rows.Count > 0)
                throw new InvalidOperationException("Dữ liệu đang sử dụng, không thể xóa.");
        }
        row.Delete();
        try { Persist(); } catch { Table.RejectChanges(); throw; }
        Start(Mode.View);
        MessageBox.Show("Đã xóa.");
    }

    void Persist()
    {
        using var cn = Db.Open();
        using var tx = cn.BeginTransaction();
        using var adapter = new SqlDataAdapter("SELECT * FROM dbo." + entity, cn);
        adapter.SelectCommand!.Transaction = tx;
        using var builder = new SqlCommandBuilder(adapter);
        adapter.AcceptChangesDuringUpdate = false;
        if (commandMode)
        {
            foreach (DataRow row in Table.Rows)
            {
                using SqlCommand? command = row.RowState switch {
                    DataRowState.Added => builder.GetInsertCommand(), DataRowState.Modified => builder.GetUpdateCommand(),
                    DataRowState.Deleted => builder.GetDeleteCommand(), _ => null };
                if (command == null) continue;
                foreach (SqlParameter p in command.Parameters)
                {
                    var value = row[p.SourceColumn,p.SourceVersion];
                    p.Value = p.SourceColumnNullMapping ? (value == DBNull.Value ? 1 : 0) : value;
                }
                if (command.ExecuteNonQuery() != 1) throw new DBConcurrencyException("Dữ liệu đã thay đổi. Hãy mở lại màn hình.");
            }
        }
        else adapter.Update(Table);
        tx.Commit();
        Table.AcceptChanges();
    }
}
