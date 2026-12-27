using System;
using System.Windows.Forms;
using ITAssetManagement.Models;
using ITAssetManagement.Controllers;

namespace ITAssetManagement.Views
{
    // Halaman Karyawan untuk menambah, mengubah, menghapus, dan mencari data karyawan
    public partial class UC_Karyawan : UserControl
    {
        // Objek controller karyawan/akun dan variabel penyimpan baris yang sedang dipilih dari tabel
        private readonly KaryawanController _karyawanCtrl = new KaryawanController();
        private readonly AuthController _authCtrl = new AuthController();
        private KaryawanItem _selected;
        private StaffAccountItem _selectedStaff;

        public UC_Karyawan()
        {
            InitializeComponent();
        }

        // Memuat data tabel dan mereset form saat halaman dibuka
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode) return;

            LoadGrid();
            ResetForm();
            LoadStaffGrid();
        }

        // Memuat ulang isi tabel karyawan sesuai kata kunci pencarian
        private void LoadGrid()
        {
            string emptyMsg = string.IsNullOrWhiteSpace(txtCari.Text)
                ? "Belum ada data karyawan yang terdaftar. Silakan tambahkan karyawan baru melalui form di atas."
                : "Tidak ditemukan karyawan yang cocok dengan kata kunci \"" + txtCari.Text.Trim() + "\".";
            UIHelper.BindGrid(dgvKaryawan, _karyawanCtrl.GetAll(txtCari.Text), emptyMsg);
        }

        // Memuat ulang isi tabel akun Staff IT (non-Admin) sesuai kata kunci pencarian
        private void LoadStaffGrid()
        {
            _selectedStaff = null;
            string emptyMsg = string.IsNullOrWhiteSpace(txtCariStaff.Text)
                ? "Belum ada akun Staff IT yang terdaftar."
                : "Tidak ditemukan akun Staff IT yang cocok dengan kata kunci \"" + txtCariStaff.Text.Trim() + "\".";
            UIHelper.BindGrid(dgvStaff, _authCtrl.GetStaffAccounts(txtCariStaff.Text), emptyMsg);
        }

        // Mengosongkan form input dan menampilkan NIK karyawan urut berikutnya
        private void ResetForm()
        {
            _selected = null;
            txtNik.Text = _karyawanCtrl.NextNik();
            txtNama.Clear();
            cmbDivisi.SelectedIndex = 0;
            txtJabatan.Clear();
            txtKontak.Clear();
            UIHelper.ClearSelection(dgvKaryawan);
        }

        // Event klik tombol Tambah Karyawan
        private void btnTambah_Click(object sender, EventArgs e)
        {
            OperationResult result = _karyawanCtrl.Add(txtNama.Text, cmbDivisi.Text, txtJabatan.Text, txtKontak.Text);
            Dialogs.Show(result);

            if (result.Success)
            {
                LoadGrid();
                ResetForm();
            }
        }

        // Event klik tombol Simpan Ubah
        private void btnUbah_Click(object sender, EventArgs e)
        {
            if (_selected == null)
            {
                Dialogs.Warn("Klik baris karyawan pada tabel terlebih dahulu sebelum mengubah!");
                return;
            }

            OperationResult result = _karyawanCtrl.Update(_selected, txtNama.Text, cmbDivisi.Text, txtJabatan.Text, txtKontak.Text);
            Dialogs.Show(result);

            if (result.Success)
            {
                LoadGrid();
                ResetForm();
            }
        }

        // Event klik tombol Hapus
        private void btnHapus_Click(object sender, EventArgs e)
        {
            if (_selected == null)
            {
                Dialogs.Warn("Klik baris karyawan pada tabel terlebih dahulu sebelum menghapus!");
                return;
            }

            if (!Dialogs.Confirm("Hapus data karyawan " + _selected.Nama + "?", "Peringatan Hapus Karyawan", true)) return;

            OperationResult result = _karyawanCtrl.Delete(_selected);
            Dialogs.Show(result);

            if (result.Success)
            {
                LoadGrid();
                ResetForm();
            }
        }

        // Event klik tombol Reset Form
        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetForm();
        }

        // Event ketik kotak pencarian dengan jeda 300ms (debounce)
        private void txtCari_TextChanged(object sender, EventArgs e)
        {
            UIHelper.Debounce(LoadGrid);
        }

        // Event klik baris tabel untuk menyalin data karyawan ke kotak input form
        private void dgvKaryawan_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvKaryawan.Rows.Count) return;

            _selected = dgvKaryawan.Rows[e.RowIndex].DataBoundItem as KaryawanItem;
            if (_selected == null) return;

            txtNik.Text = _selected.Nik;
            txtNama.Text = _selected.Nama;
            cmbDivisi.Text = _selected.Divisi;
            txtJabatan.Text = _selected.Jabatan;
            txtKontak.Text = _selected.Kontak;
        }

        // Event pindah tab untuk menyegarkan seleksi tabel Akun Staff IT
        private void tabKaryawan_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabKaryawan.SelectedTab == tabPageStaff)
            {
                _selectedStaff = null;
                UIHelper.ClearSelection(dgvStaff);
            }
        }

        // Event ketik kotak pencarian akun Staff IT dengan jeda 300ms (debounce)
        private void txtCariStaff_TextChanged(object sender, EventArgs e)
        {
            UIHelper.Debounce(LoadStaffGrid);
        }

        // Event klik baris tabel Staff IT untuk memilih akun yang akan dihapus
        private void dgvStaff_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvStaff.Rows.Count) return;
            _selectedStaff = dgvStaff.Rows[e.RowIndex].DataBoundItem as StaffAccountItem;
        }

        // Event klik tombol Hapus Akun Staff (Khusus Admin, dengan konfirmasi keamanan)
        private void btnHapusStaff_Click(object sender, EventArgs e)
        {
            if (_selectedStaff == null)
            {
                Dialogs.Warn("Klik baris akun Staff IT pada tabel terlebih dahulu sebelum menghapus!");
                return;
            }

            string pesan = "Apakah Anda yakin ingin menghapus akun Staff IT \"" + _selectedStaff.NamaLengkap
                + "\" (username: " + _selectedStaff.Username + ")?\n\nAkun ini tidak akan bisa login kembali, namun data riwayat aktivitas tetap dipertahankan.";
            if (!Dialogs.Confirm(pesan, "Konfirmasi Hapus Akun Staff", true)) return;

            bool isAdmin = UserSession.Current != null && UserSession.Current.IsAdmin;
            OperationResult result = _authCtrl.DeleteStaffAccount(_selectedStaff.Username, isAdmin);
            Dialogs.Show(result);

            if (result.Success)
            {
                LoadStaffGrid();
            }
        }
    }
}
