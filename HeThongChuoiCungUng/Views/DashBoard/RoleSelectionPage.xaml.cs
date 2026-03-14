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
using System.Windows.Navigation;
using System.Windows.Shapes;
using HeThongChuoiCungUng.Data;


namespace HeThongChuoiCungUng.Views
{
    public partial class RoleSelectionPage : Page
    {
         public static UserRole SelectedRole { get; private set; }

        public RoleSelectionPage()
        {
            InitializeComponent();
        }


        private void FarmerRole_Click(object sender, RoutedEventArgs e)
        {
            SessionData.SelectedRole = UserRole.NongDan;
            NavigateToLoginPage();
        }

        private void DistributorRole_Click(object sender, RoutedEventArgs e)
        {
            SessionData.SelectedRole = UserRole.NhaPhanPhoi;
            NavigateToLoginPage();
        }

        private void RestaurantRole_Click(object sender, RoutedEventArgs e)
        {
            SessionData.SelectedRole = UserRole.NhaHang;
            NavigateToLoginPage();
        }


        private void NavigateToLoginPage()
        {

            var loginPage = new LoginPage();
            this.NavigationService.Navigate(loginPage);
        }
    }
}
