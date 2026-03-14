using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HeThongChuoiCungUng.Data
{
    public enum UserRole
    {
        NongDan,
        NhaPhanPhoi,
        NhaHang,
        Admin
    }

    public static class UserRoleHelper
    {
        public static string GetDisplayName(UserRole role)
        {
            switch (role)
            {
                case UserRole.NongDan:
                    return "Nông dân";
                case UserRole.NhaPhanPhoi:
                    return "Nhà phân phối";
                case UserRole.NhaHang:
                    return "Nhà hàng";
                case UserRole.Admin:
                    return "Quản trị viên";
                default:
                    return role.ToString();
            }
        }
    }

    public static class SessionData
    {
        public static UserRole SelectedRole { get; set; }
    }

    public static class UserSession
    {
        private static string _currentUserID;
        private static string _currentUserName;
        private static string _currentUserRoleString;
        private static UserRole? _currentUserRole;   
        private static NguoiDung _currentUser;

        private static NongDan _currentFarmer;
        private static NhaPhanPhoi _currentDistributor;
        private static NhaHang _currentRestaurant;

        public static string CurrentUserID
        {
            get { return _currentUserID; }
            set { _currentUserID = value; }
        }

        public static string CurrentUserName
        {
            get { return _currentUserName; }
            set { _currentUserName = value; }
        }

        public static string CurrentUserRoleString
        {
            get { return _currentUserRoleString; }
            set
            {
                _currentUserRoleString = value;
                _currentUserRole = ConvertStringToUserRole(value);
            }
        }

        public static UserRole? CurrentUserRole
        {
            get { return _currentUserRole; }
        }

        public static NguoiDung CurrentUser
        {
            get { return _currentUser; }
            set { _currentUser = value; }
        }

        public static NongDan CurrentFarmer
        {
            get { return _currentFarmer; }
            set { _currentFarmer = value; }
        }

        public static NhaPhanPhoi CurrentDistributor
        {
            get { return _currentDistributor; }
            set { _currentDistributor = value; }
        }

        public static NhaHang CurrentRestaurant
        {
            get { return _currentRestaurant; }
            set { _currentRestaurant = value; }
        }

        private static UserRole? ConvertStringToUserRole(string roleString)
        {
            if (string.IsNullOrEmpty(roleString))
                return null;

            switch (roleString.ToLower())
            {
                case "nongdan":
                    return UserRole.NongDan;
                case "nhaphanphoi":
                    return UserRole.NhaPhanPhoi;
                case "nhahang":
                    return UserRole.NhaHang;
                case "admin":
                    return UserRole.Admin;
                default:
                    return null;
            }
        }
        public static void SetUserSession(NguoiDung user, NongDan farmer)
        {
            SetBaseUserSession(user);
            _currentFarmer = farmer;
            _currentDistributor = null;
            _currentRestaurant = null;
        }

        public static void SetUserSession(NguoiDung user, NhaPhanPhoi distributor)
        {
            SetBaseUserSession(user);
            _currentFarmer = null;
            _currentDistributor = distributor;
            _currentRestaurant = null;
        }

        public static void SetUserSession(NguoiDung user, NhaHang restaurant)
        {
            SetBaseUserSession(user);
            _currentFarmer = null;
            _currentDistributor = null;
            _currentRestaurant = restaurant;
        }

        public static void SetUserSession(NguoiDung user)
        {
            SetBaseUserSession(user);
            _currentFarmer = null;
            _currentDistributor = null;
            _currentRestaurant = null;
        }

        private static void SetBaseUserSession(NguoiDung user)
        {
            _currentUser = user;
            _currentUserID = user.ID_User;
            _currentUserName = user.UserName;
            CurrentUserRoleString = user.Role;


            if (_currentUserRole.HasValue)
            {
                SessionData.SelectedRole = _currentUserRole.Value;
            }
        }


        public static void ClearSession()
        {
            _currentUserID = null;
            _currentUserName = null;
            _currentUserRoleString = null;
            _currentUserRole = null;
            _currentUser = null;
            _currentFarmer = null;
            _currentDistributor = null;
            _currentRestaurant = null;

            SessionData.SelectedRole = UserRole.NongDan;
        }

        // Method kiểm tra user đã đăng nhập chưa
        public static bool IsLoggedIn
        {
            get { return !string.IsNullOrEmpty(_currentUserID); }
        }

        // Method kiểm tra user có phải là nông dân không
        public static bool IsFarmer
        {
            get { return _currentUserRole == UserRole.NongDan && _currentFarmer != null; }
        }

        // Method kiểm tra user có phải là nhà cung cấp không
        public static bool IsDistributor
        {
            get { return _currentUserRole == UserRole.NhaPhanPhoi && _currentDistributor != null; }
        }

        // Alias cho backward compatibility
        public static bool IsSupplier
        {
            get { return IsDistributor; }
        }

        // Method kiểm tra user có phải là nhà hàng không
        public static bool IsRestaurant
        {
            get { return _currentUserRole == UserRole.NhaHang && _currentRestaurant != null; }
        }

        // Method kiểm tra user có phải là admin không
        public static bool IsAdmin
        {
            get { return _currentUserRole == UserRole.Admin; }
        }

        // Method lấy tên hiển thị của role hiện tại
        public static string GetCurrentRoleDisplayName()
        {
            return _currentUserRole.HasValue ? UserRoleHelper.GetDisplayName(_currentUserRole.Value) : "Không xác định";
        }

        // Methods để lấy thông tin specific user type hiện tại
        public static T GetCurrentSpecificUser<T>() where T : class
        {
            if (typeof(T) == typeof(NongDan))
                return _currentFarmer as T;
            else if (typeof(T) == typeof(NhaPhanPhoi))
                return _currentDistributor as T;
            else if (typeof(T) == typeof(NhaHang))
                return _currentRestaurant as T;
            else
                return null;
        }

        // Method để lấy ID của specific user type hiện tại
        public static string GetCurrentSpecificUserID()
        {
            switch (_currentUserRole)
            {
                case UserRole.NongDan:
                    return _currentFarmer?.ID_NongDan;
                case UserRole.NhaPhanPhoi:
                    return _currentDistributor?.ID_NhaPhanPhoi;
                case UserRole.NhaHang:
                    return _currentRestaurant?.ID_NhaHang;
                default:
                    return null;
            }
        }

        // Method để kiểm tra xem specific user data có được load không
        public static bool HasSpecificUserData()
        {
            switch (_currentUserRole)
            {
                case UserRole.NongDan:
                    return _currentFarmer != null;
                case UserRole.NhaPhanPhoi:
                    return _currentDistributor != null;
                case UserRole.NhaHang:
                    return _currentRestaurant != null;
                default:
                    return false;
            }
        }
    }
}