using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Views.Vehicles
{
    public partial class VehicleManagementPage : Page
    {
        private string _distributorId;
        public ObservableCollection<VehicleViewModel> Vehicles { get; set; }

        public VehicleManagementPage(string distributorId)
        {
            InitializeComponent();
            _distributorId = distributorId;
            Vehicles = new ObservableCollection<VehicleViewModel>();
            Loaded += VehicleManagementPage_Loaded;
        }

        private void VehicleManagementPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadVehicles();
        }

        private void LoadVehicles()
        {
            try
            {
                using (var db = new DBHeThongEntities())
                {
                    var distributor = db.NhaPhanPhois.FirstOrDefault(d => d.ID_NhaPhanPhoi == _distributorId);
                    if (distributor == null) return;

                    txtDistributorName.Text = distributor.TenCongTy;
                    txtTotalVehicles.Text = (distributor.SoPhuongTien ?? 0).ToString();

                    // Tạo dữ liệu mẫu cho phương tiện (trong thực tế nên có bảng Vehicle riêng)
                    var sampleVehicles = new List<VehicleViewModel>
                    {
                        new VehicleViewModel
                        {
                            LicensePlate = "92B-123.45",
                            VehicleType = "Xe tải nhẹ",
                            Capacity = "1.5 tấn",
                            Status = "Sẵn sàng",
                            LastMaintenance = DateTime.Now.AddDays(-15),
                            NextMaintenance = DateTime.Now.AddDays(15),
                            TotalDistance = 12500,
                            MonthlyDistance = 850,
                            FuelCost = 2500000
                        },
                        new VehicleViewModel
                        {
                            LicensePlate = "43C-456.78",
                            VehicleType = "Xe tải trung",
                            Capacity = "3.5 tấn",
                            Status = "Đang bảo trì",
                            LastMaintenance = DateTime.Now.AddDays(-2),
                            NextMaintenance = DateTime.Now.AddDays(88),
                            TotalDistance = 28300,
                            MonthlyDistance = 1200,
                            FuelCost = 4200000
                        },
                        new VehicleViewModel
                        {
                            LicensePlate = "36D-789.01",
                            VehicleType = "Xe tải nhẹ",
                            Capacity = "1.0 tấn",
                            Status = "Sẵn sàng",
                            LastMaintenance = DateTime.Now.AddDays(-30),
                            NextMaintenance = DateTime.Now.AddDays(60),
                            TotalDistance = 8500,
                            MonthlyDistance = 600,
                            FuelCost = 1800000
                        }
                    };

                    Vehicles.Clear();
                    foreach (var vehicle in sampleVehicles)
                    {
                        Vehicles.Add(vehicle);
                    }

                    lvVehicles.ItemsSource = Vehicles;

                    // Thống kê
                    txtAvailableVehicles.Text = sampleVehicles.Count(v => v.Status == "Sẵn sàng").ToString();
                    txtMaintenanceVehicles.Text = sampleVehicles.Count(v => v.Status == "Đang bảo trì").ToString();
                   // txtTotalDistance.Text = $"{sampleVehicles.Sum(v => v.MonthlyDistance)}km";
                    txtTotalFuelCost.Text = $"{sampleVehicles.Sum(v => v.FuelCost):N0}đ";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải phương tiện: {ex.Message}", "Lỗi");
            }
        }

        private void AddVehicle_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddVehicleWindow();
            if (addWindow.ShowDialog() == true)
            {
                MessageBox.Show("Đã thêm phương tiện mới!", "Thành công");
                LoadVehicles();
            }
        }

        private void ViewVehicleDetail_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var vehicle = button?.DataContext as VehicleViewModel;
            if (vehicle != null)
            {
                var detailPage = new VehicleDetailPage(vehicle.LicensePlate);
                NavigationService?.Navigate(detailPage);
            }
        }

        private void ScheduleMaintenance_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var vehicle = button?.DataContext as VehicleViewModel;
            if (vehicle != null)
            {
                var result = MessageBox.Show(
                    $"Đặt lịch bảo trì cho xe {vehicle.LicensePlate}?\n" +
                    $"Bảo trì tiếp theo: {vehicle.NextMaintenance:dd/MM/yyyy}",
                    "Xác nhận",
                    MessageBoxButton.YesNo);

                if (result == MessageBoxResult.Yes)
                {
                    MessageBox.Show("Đã đặt lịch bảo trì!", "Thành công");
                }
            }
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }

    public class VehicleViewModel
    {
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
        public string Capacity { get; set; }
        public string Status { get; set; }
        public DateTime LastMaintenance { get; set; }
        public DateTime NextMaintenance { get; set; }
        public double TotalDistance { get; set; }
        public double MonthlyDistance { get; set; }
        public decimal FuelCost { get; set; }

        public string StatusColor => Status == "Sẵn sàng" ? "#27AE60" : "#F39C12";
        public string MaintenanceInfo => $"Tiếp theo: {NextMaintenance:dd/MM/yyyy}";
        public string DistanceInfo => $"{MonthlyDistance}km tháng này";
    }
}