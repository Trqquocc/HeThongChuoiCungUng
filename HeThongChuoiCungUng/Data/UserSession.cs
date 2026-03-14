using System;
using HeThongChuoiCungUng.Data;

namespace HeThongChuoiCungUng.Data.Utils
{
    public static class UserSession
    {
        private static string _currentUserID;
        private static string _currentUserName;
        private static string _currentUserRole;
        private static NguoiDung _currentUser;
        private static NongDan _currentFarmer;
        public static NhaPhanPhoi CurrentDistributor { get; private set; }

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

        public static string CurrentUserRole
        {
            get { return _currentUserRole; }
            set { _currentUserRole = value; }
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

        // Method để set thông tin user sau khi đăng nhập thành công
        public static void SetUserSession(NguoiDung user, NongDan farmer = null, NhaPhanPhoi distributor = null)
        {
            CurrentUser = user;
            CurrentDistributor = distributor;
            _currentUser = user;
            _currentUserID = user.ID_User;
            _currentUserName = user.UserName;
            _currentUserRole = user.Role;
            _currentFarmer = farmer;
        }

        // Method để xóa session khi logout
        public static void ClearSession()
        {
            _currentUserID = null;
            _currentUserName = null;
            _currentUserRole = null;
            _currentUser = null;
            _currentFarmer = null;
        }

        // Method kiểm tra user đã đăng nhập chưa
        public static bool IsLoggedIn
        {
            get { return !string.IsNullOrEmpty(_currentUserID); }
        }

        // Method kiểm tra user có phải là nông dân không
        public static bool IsFarmer
        {
            get { return _currentUserRole == "NongDan" && _currentFarmer != null; }
        }
    }
}