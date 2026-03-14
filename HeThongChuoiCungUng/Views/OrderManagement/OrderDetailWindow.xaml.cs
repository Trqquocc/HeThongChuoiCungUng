using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace HeThongChuoiCungUng.Views.OrderManagement
{
    /// <summary>
    /// Interaction logic for OrderDetailWindow.xaml
    /// </summary>
    public partial class OrderDetailWindow : Window
    {
        private OrderViewModel _order;

        public OrderDetailWindow(OrderViewModel order)
        {
            InitializeComponent();
            _order = order;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            LoadOrderDetails();
        }

        private void LoadOrderDetails()
        {
            lblOrderId.Content = _order.OrderId;
            lblCustomerName.Content = _order.CustomerName;
            lblOrderDate.Content = _order.OrderDate;
            lblTotalValue.Content = _order.TotalValue;
            // lblStatus.Content = _order.StatusText;

            if (_order.OrderDetails != null)
            {
                dgOrderDetails.ItemsSource = _order.OrderDetails.Select(od => new
                {
                    ProductName = od.SanPham?.TenSanPham ?? "N/A",
                    Quantity = $"{od.SoLuong} {od.SanPham?.DonViTinh ?? "kg"}",
                    UnitPrice = $"{od.DonGia:N0}đ",
                    TotalPrice = $"{(od.SoLuong * od.DonGia):N0}đ"
                });
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
