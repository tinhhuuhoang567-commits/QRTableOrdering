using System;
using System.Collections.Generic;
using QRTableOrdering.Config;
using QRTableOrdering.DAO;
using QRTableOrdering.Models.Entities;
using QRTableOrdering.Security;

namespace QRTableOrdering.Services
{
    public class UserService
    {
        private readonly UserDAO users;
        public UserService() : this(new UserDAO()) { }
        public UserService(UserDAO users) { this.users=users; }

        public User Authenticate(string userName,string password)
        {
            User user=users.FindByUserName((userName??String.Empty).Trim());
            if(user==null) return null;
            bool isSuperAdmin=String.Equals(user.RoleName,"Super Admin",StringComparison.OrdinalIgnoreCase);
            if(isSuperAdmin && (!user.IsActive || user.LockedUntil.HasValue))
            {
                users.Enable(user.UserID);
                user.IsActive=true;
                user.LockedUntil=null;
                user.FailedLoginCount=0;
            }
            if(!user.IsActive) return null;
            if(!isSuperAdmin && user.LockedUntil.HasValue && user.LockedUntil.Value>DateTime.UtcNow) return null;
            if(!PasswordHasher.Verify(password,user.PasswordHash))
            {
                if(!isSuperAdmin) users.RecordFailedLogin(user.UserID,AppSettings.MaximumLoginAttempts,AppSettings.LoginLockoutMinutes);
                return null;
            }
            users.ResetLoginFailures(user.UserID);
            return user;
        }

        public IList<User> List() { return users.List(); }

        public int Create(User user,string password)
        {
            user.PasswordHash=PasswordHasher.Hash(password);
            return users.Create(user);
        }
        public bool Update(User user) { return users.Update(user); }
        public bool Disable(int id) { return users.Disable(id); }
        public bool Enable(int id) { return users.Enable(id); }
    }
}
