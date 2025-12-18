// AuthServiceTests.cs
using AutoMapper;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;
using TaskManagement.Business.DTOs;
using TaskManagement.Business.Services;
using TaskManagement.DataAccessLayer.Entities;
using TaskManagement.DataAccessLayer.Interfaces;
using Xunit;

namespace TaskManagement.Business.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<ITokenService> _mockTokenService;
        private readonly IMapper _mapper;
        private readonly Mock<ILogger<AuthService>> _mockLogger;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockTokenService = new Mock<ITokenService>();

            _mockUnitOfWork.Setup(u => u.Users).Returns(_mockUserRepository.Object);

            var config = new MapperConfiguration(cfg =>
            {
                cfg.CreateMap<RegisterDto, User>();
            });
            _mapper = config.CreateMapper();

            _mockLogger = new Mock<ILogger<AuthService>>();
            _authService = new AuthService(
                _mockUnitOfWork.Object,
                _mockTokenService.Object,
                _mapper,
                _mockLogger.Object);
        }

        [Fact]
        public async Task AuthenticateAsync_ShouldReturnUser_WhenCredentialsAreValid()
        {
            // Arrange
            var email = "test@example.com";
            var password = "password123";
            var testUser = TestHelpers.CreateTestUser();

            _mockUserRepository.Setup(r => r.GetByEmailAsync(email))
                .ReturnsAsync(testUser);

            // Act
            var result = await _authService.AuthenticateAsync(email, password);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(email, result.Email);
        }

        [Fact]
        public async Task AuthenticateAsync_ShouldReturnNull_WhenUserNotFound()
        {
            // Arrange
            var email = "nonexistent@example.com";
            _mockUserRepository.Setup(r => r.GetByEmailAsync(email))
                .ReturnsAsync((User)null);

            // Act
            var result = await _authService.AuthenticateAsync(email, "password");

            // Assert
            Assert.Null(result);
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains($"Authentication failed: User with email {email} not found")),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task AuthenticateAsync_ShouldReturnNull_WhenPasswordIsInvalid()
        {
            // Arrange
            var email = "test@example.com";
            var testUser = TestHelpers.CreateTestUser();

            _mockUserRepository.Setup(r => r.GetByEmailAsync(email))
                .ReturnsAsync(testUser);

            // Act
            var result = await _authService.AuthenticateAsync(email, "wrongpassword");

            // Assert
            Assert.Null(result);
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains($"Authentication failed: Invalid password for user {email}")),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task RegisterAsync_ShouldRegisterUser_WhenEmailIsNotTaken()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "John",
                LastName = "Doe",
                Email = "new@example.com",
                Password = "password123",
                IsAdmin = false
            };

            _mockUserRepository.Setup(r => r.UserExistsAsync(registerDto.Email))
                .ReturnsAsync(false);
            _mockUserRepository.Setup(r => r.AddAsync(It.IsAny<User>()))
                .Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _authService.RegisterAsync(registerDto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(registerDto.Email, result.Email);
            Assert.Equal("User", result.Role); // Non-admin gets "User" role
            Assert.NotNull(result.PasswordHash);
            Assert.NotNull(result.PasswordSalt);
        }

        [Fact]
        public async Task RegisterAsync_ShouldThrowException_WhenEmailAlreadyExists()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                Email = "existing@example.com",
                Password = "password123"
            };

            _mockUserRepository.Setup(r => r.UserExistsAsync(registerDto.Email))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<ApplicationException>(() =>
                _authService.RegisterAsync(registerDto));
        }

        [Fact]
        public void GenerateJwtToken_ShouldReturnToken()
        {
            // Arrange
            var user = TestHelpers.CreateTestUser();
            var expectedToken = "jwt.token.here";

            _mockTokenService.Setup(t => t.GenerateToken(user))
                .Returns(expectedToken);

            // Act
            var result = _authService.GenerateJwtToken(user);

            // Assert
            Assert.Equal(expectedToken, result);
            _mockTokenService.Verify(t => t.GenerateToken(user), Times.Once);
        }
    }
}