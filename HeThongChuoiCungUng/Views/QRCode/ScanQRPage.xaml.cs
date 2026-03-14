// File: Views/QRCode/ScanQRPage.xaml.cs
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.QRCode
{
    public partial class ScanQRPage : Page
    {
        public ScanQRPage()
        {
            InitializeComponent();
            Loaded += ScanQRPage_Loaded;
        }

        private void ScanQRPage_Loaded(object sender, RoutedEventArgs e)
        {
            txtUserRole.Text = $"Vai trò: {UserRoleHelper.GetDisplayName(SessionData.SelectedRole)}";
        }

        private void SimulateScan_Click(object sender, RoutedEventArgs e)
        {
            string qrCode = txtQRCode.Text.Trim();

            if (string.IsNullOrEmpty(qrCode))
            {
                MessageBox.Show("Vui lòng nhập mã QR để giả lập scan!", "Thông báo");
                return;
            }

            ProcessQRCode(qrCode);
        }

        private void ProcessQRCode(string qrCode)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var qrRecord = db.MaQRCodes.FirstOrDefault(q => q.MaQR == qrCode);

                    if (qrRecord == null)
                    {
                        MessageBox.Show("Không tìm thấy mã QR trong hệ thống!", "Lỗi");
                        return;
                    }

                    qrRecord.SoLanQuet = (qrRecord.SoLanQuet ?? 0) + 1;

                    var scanHistory = new LichSuQuetQR
                    {
                        ID_LichSu = "LS" + DateTime.Now.Ticks.ToString().Substring(0, 8),
                        ID_QR = qrRecord.ID_QR,
                        ID_NguoiQuet = UserSession.CurrentUserID,
                        VaiTroNguoiQuet = SessionData.SelectedRole.ToString(),
                        HanhDong = GetActionByRole(SessionData.SelectedRole),
                        ThoiGianQuet = DateTime.Now,
                        ViTri = "Đà Nẵng, Việt Nam",
                        GhiChu = $"Quét bởi {UserSession.CurrentUserName}"
                    };

                    db.LichSuQuetQRs.Add(scanHistory);
                    db.SaveChanges();

                    DisplayQRInfo(qrRecord, db);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xử lý QR: {ex.Message}", "Lỗi");
            }
        }

        private string GetActionByRole(UserRole role)
        {
            switch (role)
            {
                case UserRole.NongDan: return "Tạo mã QR";
                case UserRole.NhaPhanPhoi: return "Quét nhận hàng";
                case UserRole.NhaHang: return "Quét xác nhận giao";
                case UserRole.Admin: return "Quản lý QR";
                default: return "Xem thông tin";
            }
        }

        private void DisplayQRInfo(MaQRCode qrRecord, DBHeThongEntities db)
        {
            var loHang = db.LoHangs.FirstOrDefault(l => l.ID_LoHang == qrRecord.ID_LoHang);

            if (loHang == null)
            {
                MessageBox.Show("Không tìm thấy thông tin lô hàng!", "Lỗi");
                return;
            }

            txtQRInfo.Text = $"✅ QUÉT THÀNH CÔNG!\n\n" +
                            $"📦 Mã theo dõi: {qrRecord.MaTheoDoi}\n" +
                            $"🌾 Sản phẩm: {loHang.SanPham?.TenSanPham ?? "N/A"}\n" +
                            $"👨‍🌾 Nông trại: {loHang.NongDan?.TenNongTrai ?? "N/A"}\n" +
                            $"📍 Khu vực: {loHang.NongDan?.KhuVuc ?? "N/A"}\n" +
                            $"📊 Số lượng: {loHang.SoLuong} {loHang.SanPham?.DonViTinh ?? "kg"}\n" +
                            $"📅 Ngày sản xuất: {loHang.NgaySanXuat?.ToString("dd/MM/yyyy") ?? "N/A"}\n" +
                            $"⏰ Hạn sử dụng: {loHang.HanSuDung?.ToString("dd/MM/yyyy") ?? "N/A"}\n" +
                            $"🔍 Đã quét: {qrRecord.SoLanQuet} lần\n" +
                            $"📝 Trạng thái: {GetStatusDisplay(qrRecord.TrangThai)}";

            LoadScanHistory(qrRecord.ID_QR, db);
            ShowRoleSpecificActions(qrRecord);
        }

        private void LoadScanHistory(string qrId, DBHeThongEntities db)
        {
            var history = db.LichSuQuetQRs
                .Where(ls => ls.ID_QR == qrId)
                .OrderByDescending(ls => ls.ThoiGianQuet)
                .Take(5)
                .ToList();

            var historyText = "\n\n📜 LỊCH SỬ QUÉT GẦN ĐÂY:\n";

            foreach (var item in history)
            {
                historyText += $"\n• {item.ThoiGianQuet?.ToString("dd/MM/yyyy HH:mm")} - " +
                              $"{item.HanhDong} - {item.VaiTroNguoiQuet}";
            }

            txtQRInfo.Text += historyText;
        }

        private void ShowRoleSpecificActions(MaQRCode qrRecord)
        {
            var role = SessionData.SelectedRole;

            if (role == UserRole.NhaPhanPhoi)
            {
                var result = MessageBox.Show(
                    "Xác nhận đã nhận hàng từ nông trại?",
                    "Xác nhận nhận hàng",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateOrderStatus("dang_giao");
                }
            }
            else if (role == UserRole.NhaHang)
            {
                var result = MessageBox.Show(
                    "Xác nhận đã nhận hàng từ nhà phân phối?",
                    "Xác nhận giao hàng",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateOrderStatus("hoan_thanh");
                }
            }
            else if (role == UserRole.Admin)
            {
                MessageBox.Show("Quản trị viên có thể chỉnh sửa thông tin QR.", "Thông báo");
            }
        }

        private void UpdateOrderStatus(string newStatus)
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    MessageBox.Show($"Đã cập nhật trạng thái đơn hàng: {newStatus}", "Thành công");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi cập nhật: {ex.Message}", "Lỗi");
            }
        }

        private string GetStatusDisplay(string status)
        {
            switch (status?.ToLower())
            {
                case "active": return "Đang hoạt động";
                case "used": return "Đã sử dụng";
                case "expired": return "Đã hết hạn";
                default: return status ?? "Không xác định";
            }
        }

        private void ViewFullHistory_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Xem lịch sử quét đầy đủ", "Thông báo");
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }
}