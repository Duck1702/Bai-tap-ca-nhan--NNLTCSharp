using System.Data.SqlClient;

namespace Tuan08;

sealed class StudentsForm : Form
{
    readonly ComboBox department = Combo(), filterClass = Combo(), editClass = Combo();
    readonly TextBox id = new() { MaxLength = 20 }, name = new() { MaxLength = 100, Width = 185 };
    readonly DateTimePicker birth = new() { Format = DateTimePickerFormat.Short, Width = 112, MaxDate = DateTime.Today };
    readonly FlowLayoutPanel filters = new() { Dock = DockStyle.Top, AutoSize = true };
    readonly FlowLayoutPanel fields = new() { Dock = DockStyle.Top, AutoSize = true };
    readonly FlowLayoutPanel buttons = new() { Dock = DockStyle.Top, AutoSize = true };
    readonly DataGridView grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AllowUserToDeleteRows = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    readonly Button add, edit, delete, save, cancel, print;
    DataTable visible;
    string scope;
    bool writing, adding;

    static ComboBox Combo() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };

    public StudentsForm()
    {
        Text = "Quản lý sinh viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1020,575);
        Controls.Add(grid); Controls.Add(fields); Controls.Add(filters); Controls.Add(buttons);
        void Field(FlowLayoutPanel row,string label,Control input)
        {
            row.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left });
            row.Controls.Add(input);
        }
        Button AddButton(FlowLayoutPanel row,string label,Action action)
        {
            var b = new Button { Text = label, AutoSize = true };
            b.Click += (_,_) => Db.Run(action);
            row.Controls.Add(b);
            return b;
        }
        add = AddButton(buttons,"Thêm",() => Start(true));
        edit = AddButton(buttons,"Sửa",() => Start(false));
        delete = AddButton(buttons,"Xóa",Delete);
        save = AddButton(buttons,"Lưu",Save);
        cancel = AddButton(buttons,"Hủy",() => { writing = false; UpdateControls(); });
        print = AddButton(buttons,"Xem in",() => { using var form = new ReportScreen(visible,scope); form.ShowDialog(this); });
        AddButton(buttons,"Đóng",Close);
        Field(filters,"Khoa",department); Field(filters,"Lớp",filterClass);
        AddButton(filters,"Tìm kiếm",Reload);
        Field(fields,"Mã sinh viên",id); Field(fields,"Họ tên",name);
        Field(fields,"Ngày sinh",birth); Field(fields,"Lớp",editClass);
        Db.Bind(editClass,Db.Classes(),"MaLop","TenLop");
        BindFilter(department,Db.Read("SELECT MaKhoa,TenKhoa FROM dbo.Khoa ORDER BY TenKhoa"),"MaKhoa","TenKhoa","Tất cả khoa");
        department.SelectedIndexChanged += (_,_) => Db.Run(LoadClasses);
        grid.SelectionChanged += (_,_) => { if (!writing) UpdateControls(); };
        LoadClasses();
        Reload();
    }

    static void BindFilter(ComboBox box,DataTable data,string key,string label,string all)
    {
        var first = data.NewRow();
        first[key] = ""; first[label] = all;
        data.Rows.InsertAt(first,0);
        Db.Bind(box,data,key,label);
    }
    void LoadClasses() => BindFilter(filterClass,Db.Classes(Convert.ToString(department.SelectedValue)),
        "MaLop","TenLop","Tất cả lớp");

    DataRow Row => (grid.CurrentRow?.DataBoundItem as DataRowView)?.Row;

    void Reload()
    {
        string dep = Convert.ToString(department.SelectedValue), cls = Convert.ToString(filterClass.SelectedValue);
        visible = Db.Students(dep,cls);
        scope = cls != "" ? $"Lớp: {cls} – {filterClass.Text}" : dep != "" ? "Khoa: " + department.Text : "Tất cả các lớp";
        grid.DataSource = visible;
        grid.Columns["MaSinhVien"].HeaderText = "Mã sinh viên";
        grid.Columns["HoTen"].HeaderText = "Họ tên";
        grid.Columns["NgaySinh"].HeaderText = "Ngày sinh";
        grid.Columns["NgaySinh"].DefaultCellStyle.Format = "dd/MM/yyyy";
        grid.Columns["MaLop"].Visible = false;
        grid.Columns["TenLop"].HeaderText = "Tên lớp";
        UpdateControls();
    }

    void UpdateControls()
    {
        fields.Enabled = save.Enabled = cancel.Enabled = writing;
        grid.Enabled = filters.Enabled = add.Enabled = print.Enabled = !writing;
        edit.Enabled = delete.Enabled = !writing && Row != null;
        id.Enabled = writing && adding;
        if (writing) return;
        id.Text = Convert.ToString(Row?["MaSinhVien"]);
        name.Text = Convert.ToString(Row?["HoTen"]);
        birth.Value = Row?["NgaySinh"] as DateTime? ?? DateTime.Today;
        editClass.SelectedValue = Convert.ToString(Row?["MaLop"]);
    }

    void Start(bool isNew)
    {
        if (!isNew && Row == null) return;
        writing = true; adding = isNew;
        UpdateControls();
        if (adding)
        {
            id.Clear(); name.Clear(); birth.Value = DateTime.Today;
            editClass.SelectedValue = Convert.ToString(filterClass.SelectedValue);
            id.Focus();
        }
        else name.Focus();
    }

    void Save()
    {
        if (id.Text.Trim().Length == 0 || name.Text.Trim().Length == 0 || editClass.SelectedIndex < 0)
            throw new ArgumentException("Nhập mã, họ tên và chọn lớp cho sinh viên.");
        using var cn = Db.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = adding ?
            "INSERT dbo.SinhVien(MaSinhVien,HoTen,NgaySinh,MaLop) VALUES (@id,@name,@birth,@class)" :
            "UPDATE dbo.SinhVien SET HoTen=@name,NgaySinh=@birth,MaLop=@class WHERE MaSinhVien=@id" + OriginalValues(cmd);
        cmd.Parameters.AddWithValue("@id",id.Text.Trim());
        cmd.Parameters.AddWithValue("@name",name.Text.Trim());
        cmd.Parameters.AddWithValue("@birth",birth.Value.Date);
        cmd.Parameters.AddWithValue("@class",editClass.SelectedValue);
        CheckCount(cmd.ExecuteNonQuery());
        writing = false;
        Reload();
    }

    string OriginalValues(SqlCommand cmd)
    {
        cmd.Parameters.AddWithValue("@oldName",Row["HoTen"]);
        cmd.Parameters.AddWithValue("@oldBirth",Row["NgaySinh"]);
        cmd.Parameters.AddWithValue("@oldClass",Row["MaLop"]);
        return " AND HoTen=@oldName AND NgaySinh=@oldBirth AND MaLop=@oldClass";
    }
    static void CheckCount(int count)
    {
        if (count != 1) throw new DBConcurrencyException("Dữ liệu đã thay đổi. Chọn Hủy nếu đang sửa rồi tìm lại sinh viên.");
    }
    void Delete()
    {
        if (Row == null || MessageBox.Show("Xóa sinh viên " + name.Text + "?",Text,MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        using var cn = Db.Open();
        using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE dbo.SinhVien WHERE MaSinhVien=@id" + OriginalValues(cmd);
        cmd.Parameters.AddWithValue("@id",Row["MaSinhVien"]);
        CheckCount(cmd.ExecuteNonQuery());
        Reload();
    }
}
