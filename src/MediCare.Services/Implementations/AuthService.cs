using MediCare.Services.Dtos;
using MediCare.Services.Entities;
using MediCare.Services.Enums;
using MediCare.Services.Exceptions;
using MediCare.Services.Interfaces;
using MediCare.Services.Security;
using MediCare.Services.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MediCare.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IPatientRepository _patientRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly ISpecializationRepository _specializationRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITokenService _tokenService;
        private readonly IAccountEmailSender _emailSender;
        private readonly INotificationService _notificationService;
        private readonly ILogger<AuthService> _logger;
        private readonly IHostEnvironment _environment;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            IPatientRepository patientRepository,
            IDoctorRepository doctorRepository,
            ISpecializationRepository specializationRepository,
            IUnitOfWork unitOfWork,
            ITokenService tokenService,
            IAccountEmailSender emailSender,
            INotificationService notificationService,
            ILogger<AuthService> logger,
            IHostEnvironment environment)
        {
            _userManager = userManager;
            _patientRepository = patientRepository;
            _doctorRepository = doctorRepository;
            _specializationRepository = specializationRepository;
            _unitOfWork = unitOfWork;
            _tokenService = tokenService;
            _emailSender = emailSender;
            _notificationService = notificationService;
            _logger = logger;
            _environment = environment;
        }

        //  Register 

        public async Task<LoginResponseDto> RegisterPatientAsync(RegisterPatientDto dto)
        {
            EnsureEmailIsNotReserved(dto.Email);

            DateOnly today = CairoTime.Today();
            if (dto.DateOfBirth == default(DateOnly) || dto.DateOfBirth > today)
            {
                throw new BadRequestException("Date of birth is not valid.");
            }

            ApplicationUser user = CreateUserObject(dto.FullName, dto.Email, dto.PhoneNumber);

            // The profile is saved together with the user in the same SaveChanges
            user.Patient = new Patient
            {
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender
            };

            await CreateAccountAsync(user, dto.Password, RoleNames.Patient);

            return await CreateLoginResponseAsync(user, RoleNames.Patient);
        }

        public async Task<LoginResponseDto> RegisterDoctorAsync(RegisterDoctorDto dto)
        {
            EnsureEmailIsNotReserved(dto.Email);

            string? specializationName = await _specializationRepository.GetNameAsync(dto.SpecializationId);
            if (specializationName == null)
            {
                throw new BadRequestException("The selected specialization does not exist.");
            }

            string licenseNumber = dto.LicenseNumber.Trim();
            if (await _doctorRepository.LicenseNumberExistsAsync(licenseNumber))
            {
                throw new ConflictException("A doctor with this license number already exists.");
            }

            ApplicationUser user = CreateUserObject(dto.FullName, dto.Email, dto.PhoneNumber);

            // new doctor always Pending until Admin approve
            user.Doctor = new Doctor
            {
                SpecializationId = dto.SpecializationId,
                LicenseNumber = licenseNumber,
                ConsultationFee = dto.ConsultationFee,
                ApprovalStatus = DoctorApprovalStatus.Pending,
                YearsOfExperience = dto.YearsOfExperience
            };

            DateTime appliedAtUtc = DateTime.UtcNow;

            await CreateAccountAsync(user, dto.Password, RoleNames.Doctor);

            // The application must succeed even if notifying the admins fails.
            await NotifyAdminsOfDoctorApplicationAsync(user, specializationName, appliedAtUtc);

            return await CreateLoginResponseAsync(user, RoleNames.Doctor);
        }

        //  Login 

        public async Task<LoginResponseDto> LoginAsync(LoginDto dto)
        {

            const string invalidLoginMessage = "Invalid email or password.";
            const string lockedMessage = "Too many failed login attempts. Please try again in a few minutes.";

            ApplicationUser? user = await _userManager.FindByEmailAsync(dto.Email.Trim());
            if (user == null)
            {
                LogLoginFailure(dto.Email, "user not found");
                throw new UnauthorizedException(invalidLoginMessage);
            }

            // locked account cannot log in, even with the correct password
            if (await _userManager.IsLockedOutAsync(user))
            {
                LogLoginFailure(dto.Email, "account locked out");
                throw new LockedException(lockedMessage);
            }

            // password is not trimmed, a space can be part of it
            bool passwordIsCorrect = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!passwordIsCorrect)
            {
                // This count the failed attempt, After 5 failures Identity locks the account for 5 minutes
                await _userManager.AccessFailedAsync(user);

                if (await _userManager.IsLockedOutAsync(user))
                {
                    LogLoginFailure(dto.Email, "wrong password (account is now locked out)");
                    throw new LockedException(lockedMessage);
                }

                LogLoginFailure(dto.Email, "wrong password");
                throw new UnauthorizedException(invalidLoginMessage);
            }

            // There is no email confirmation flow in this clinic app, so a user
            // whose address is somehow unconfirmed must not be able to log in,
            // but the public message stays the same as for a wrong password.
            if (!user.EmailConfirmed)
            {
                LogLoginFailure(dto.Email, "email not confirmed");
                throw new UnauthorizedException(invalidLoginMessage);
            }

            // The password is correct, so clear the failed attempts counter
            await _userManager.ResetAccessFailedCountAsync(user);

            // The account was deactivated by an Admin, We say after the password was proven correct
            if (!user.IsActive)
            {
                LogLoginFailure(dto.Email, "account is inactive");
                throw new ForbiddenException("This account is not active. Please contact the clinic.");
            }

            IList<string> roles = await _userManager.GetRolesAsync(user);
            if (roles.Count != 1)
            {
                // This should never happen (one role per account), It becomes a 500 error and is written to the log
                throw new InvalidOperationException(
                    "User " + user.Id + " must have exactly one role but has " + roles.Count + ".");
            }

            return await CreateLoginResponseAsync(user, roles[0]);
        }

        //  Forgot / reset password

        public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            ApplicationUser? user = await _userManager.FindByEmailAsync(dto.Email.Trim());

            if (user == null || !user.IsActive || string.IsNullOrEmpty(user.Email))
            {
                return;
            }

            string token = await _userManager.GeneratePasswordResetTokenAsync(user);

            // If the provider fails, the sender logs it (without the token) and we still answer the same way
            await _emailSender.SendPasswordResetEmailAsync(user.Email, user.FullName, token);
        }

        public async Task ResetPasswordAsync(ResetPasswordDto dto)
        {
            const string invalidTokenMessage =
                "The reset link is not valid or has expired. Please request a new one.";

            ApplicationUser? user = await _userManager.FindByEmailAsync(dto.Email.Trim());
            if (user == null || !user.IsActive)
            {
                throw new BadRequestException(invalidTokenMessage);
            }

            // Identity checks the token first, then the password rules
            IdentityResult result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
            if (!result.Succeeded)
            {
                foreach (IdentityError error in result.Errors)
                {
                    if (error.Code == "InvalidToken")
                    {
                        throw new BadRequestException(invalidTokenMessage);
                    }
                }

                // The rest are password rule errors
                ThrowIfFailed(result);
            }

            // a lock caused by wrong passwords is removed
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);
        }

        //  Token check (runs on every request that has a token) 

        public async Task<UserDto?> GetUserForTokenAsync(int userId)
        {
            // The token lives for days, so we check the database on every request
            ApplicationUser? user = await _userManager.FindByIdAsync(userId.ToString());

            // User deleted or deactivated: the token is rejected immediately
            if (user == null || !user.IsActive)
            {
                return null;
            }

            // The role always comes from the database, never from the token so a changed role takes effect at once
            IList<string> roles = await _userManager.GetRolesAsync(user);
            if (roles.Count != 1)
            {
                return null;
            }

            return await BuildUserDtoAsync(user, roles[0]);
        }

        //  Helpers 

        // Every Admin receives one detailed notification about the new doctor application.
        // This is deliberately best-effort: a notification problem must never cancel the registration.
        private async Task NotifyAdminsOfDoctorApplicationAsync(
            ApplicationUser user,
            string specializationName,
            DateTime appliedAtUtc)
        {
            try
            {
                // Deactivated admins cannot log in, so sending them notifications only
                // creates unread rows nobody will ever see.
                IList<ApplicationUser> admins = (await _userManager.GetUsersInRoleAsync(RoleNames.Admin))
                    .Where(admin => admin.IsActive)
                    .ToList();

                if (admins.Count == 0)
                {
                    _logger.LogWarning(
                        "No active Admin accounts were found, so the doctor application from user {UserId} was not announced.",
                        user.Id);
                    return;
                }

                string fullName = string.IsNullOrWhiteSpace(user.FullName) ? "Doctor" : user.FullName.Trim();
                string displayName = fullName.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase)
                    ? fullName
                    : "Dr. " + fullName;
                string email = string.IsNullOrWhiteSpace(user.Email) ? "not provided" : user.Email;
                string phone = string.IsNullOrWhiteSpace(user.PhoneNumber) ? "not provided" : user.PhoneNumber;
                string license = string.IsNullOrWhiteSpace(user.Doctor?.LicenseNumber)
                    ? "not provided"
                    : user.Doctor.LicenseNumber;
                string experience = user.Doctor?.YearsOfExperience is int years
                    ? years + (years == 1 ? " year" : " years")
                    : "not provided";

                string appliedAt = appliedAtUtc.ToString(
                    "dd MMM yyyy, HH:mm 'UTC'",
                    CultureInfo.InvariantCulture);

                string reviewLink = "/Admin/Doctors?status=Pending&search=" + Uri.EscapeDataString(email);

                string message =
                    displayName + " (" + specializationName + ") submitted a join request on " + appliedAt + ". "
                    + "Email: " + email + " | Phone: " + phone + " | License: " + license
                    + " | Experience: " + experience + ". "
                    + "Status: Pending Review. Click to review the application.";

                foreach (ApplicationUser admin in admins)
                {
                    try
                    {
                        await _notificationService.CreateAsync(
                            admin.Id,
                            NotificationType.DoctorApplication,
                            "New Doctor Application",
                            message,
                            reviewLink);
                    }
                    catch (Exception ex)
                    {
                        // One failed admin must not stop the others from being notified.
                        _logger.LogError(
                            ex,
                            "Could not create the new doctor application notification for admin {AdminId}.",
                            admin.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                // The doctor is already registered; only the announcement failed.
                _logger.LogError(
                    ex,
                    "Could not notify Admins about the doctor application from user {UserId}.",
                    user.Id);
            }
        }

        // Demo accounts use @medicare.test. Self-registration must never be able
        // to collide with them, but DemoDataSeeder creates users directly through
        // UserManager and is not affected by this check.
        private static void EnsureEmailIsNotReserved(string? email)
        {
            string normalized = (email ?? string.Empty).Trim();
            if (normalized.EndsWith("@medicare.test", StringComparison.OrdinalIgnoreCase))
            {
                throw new BadRequestException(
                    "Email addresses ending in @medicare.test are reserved for demo accounts.");
            }
        }

        // In Development the console shows the real reason a login failed.
        // In Production only the generic public message is ever shown.
        private void LogLoginFailure(string email, string reason)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogWarning("Login failed for {Email}: {Reason}.", email?.Trim(), reason);
            }
        }

        private ApplicationUser CreateUserObject(string fullName, string email, string phoneNumber)
        {
            ApplicationUser user = new ApplicationUser();
            user.FullName = fullName.Trim();
            user.Email = email.Trim();
            user.UserName = email.Trim();   // email is the user name
            user.PhoneNumber = phoneNumber.Trim();
            user.IsActive = true;
            user.EmailConfirmed = true;     // there is no confirmation email flow in this app
            return user;
        }

        // Creates the account with its profile and assigns the role in ONE transaction
        // If anything fails, everything is rolled back so never keep a half registered account
        private async Task CreateAccountAsync(ApplicationUser user, string password, string role)
        {
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                IdentityResult createResult = await _userManager.CreateAsync(user, password);
                ThrowIfFailed(createResult);

                IdentityResult roleResult = await _userManager.AddToRoleAsync(user, role);
                ThrowIfFailed(roleResult);

                await _unitOfWork.CommitAsync();
            }
            catch
            {
                await _unitOfWork.RollbackAsync();
                throw;
            }
        }

        // Turn a failed Identity result into our exceptions
        private void ThrowIfFailed(IdentityResult result)
        {
            if (result.Succeeded)
            {
                return;
            }

            foreach (IdentityError error in result.Errors)
            {
                if (error.Code == "DuplicateEmail" || error.Code == "DuplicateUserName")
                {
                    throw new ConflictException("An account with this email already exists.");
                }
            }

            // For example: Passwords must have at least one uppercase
            string message = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new BadRequestException(message);
        }

        private async Task<LoginResponseDto> CreateLoginResponseAsync(ApplicationUser user, string role)
        {
            string token = _tokenService.CreateToken(user, out DateTime expiresAtUtc);

            LoginResponseDto response = new LoginResponseDto();
            response.Token = token;
            response.ExpiresAtUtc = expiresAtUtc;
            response.User = await BuildUserDtoAsync(user, role);
            return response;
        }

        // the user data, including the profile ids that the API uses to check ownership
        private async Task<UserDto> BuildUserDtoAsync(ApplicationUser user, string role)
        {
            UserDto dto = new UserDto();
            dto.UserId = user.Id;
            dto.FullName = user.FullName;
            dto.Email = user.Email ?? string.Empty;
            dto.Role = role;

            if (role == RoleNames.Patient)
            {
                Patient? patient = await _patientRepository.GetByUserIdAsync(user.Id);
                if (patient != null)
                {
                    dto.PatientId = patient.PatientId;
                }
            }
            else if (role == RoleNames.Doctor)
            {
                Doctor? doctor = await _doctorRepository.GetByUserIdAsync(user.Id);
                if (doctor != null)
                {
                    dto.DoctorId = doctor.DoctorId;
                    dto.DoctorApprovalStatus = doctor.ApprovalStatus.ToString();
                }
            }

            return dto;
        }
    }
}
