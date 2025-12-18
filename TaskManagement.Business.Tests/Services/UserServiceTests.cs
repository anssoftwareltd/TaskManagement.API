// UserServiceTests.cs
using AutoMapper;
using Microsoft.Extensions.Logging;
using Moq;
using System.Linq.Expressions;
using TaskManagement.Business.DTOs;
using TaskManagement.Business.Services;
using TaskManagement.DataAccessLayer.Entities;
using TaskManagement.DataAccessLayer.Interfaces;
using Xunit;

namespace TaskManagement.Business.Tests.Services
{
    public class UserServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly IMapper _mapper;
        private readonly Mock<ILogger<UserService>> _mockLogger;
        private readonly UserService _userService;

        public UserServiceTests()
        {
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockUnitOfWork.Setup(u => u.Users).Returns(_mockUserRepository.Object);

            var config = new MapperConfiguration(cfg =>
            {
                cfg.CreateMap<User, UserDto>();
                cfg.CreateMap<CreateUserDto, User>();
                cfg.CreateMap<UpdateUserDto, User>();
            });
            _mapper = config.CreateMapper();

            _mockLogger = new Mock<ILogger<UserService>>();
            _userService = new UserService(_mockUnitOfWork.Object, _mapper, _mockLogger.Object);
        }

        [Fact]
        public async Task GetAllUsersAsync_ShouldReturnActiveUsers()
        {
            // Arrange
            var testUsers = new List<User>
            {
                TestHelpers.CreateTestUser(1),
                TestHelpers.CreateTestUser(2)
            };

            _mockUserRepository.Setup(r => r.GetActiveUsersAsync())
                .ReturnsAsync(testUsers);

            // Act
            var result = await _userService.GetAllUsersAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
            _mockUserRepository.Verify(r => r.GetActiveUsersAsync(), Times.Once);
        }

        [Fact]
        public async Task GetAllUsersAsync_ShouldThrowException_WhenRepositoryFails()
        {
            // Arrange
            _mockUserRepository.Setup(r => r.GetActiveUsersAsync())
                .ThrowsAsync(new Exception("Database error"));

            // Act & Assert
            await Assert.ThrowsAsync<Exception>(() => _userService.GetAllUsersAsync());
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Error getting all users")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task GetUserByIdAsync_ShouldReturnUser_WhenUserExistsAndActive()
        {
            // Arrange
            var userId = 1;
            var testUser = TestHelpers.CreateTestUser(userId);
            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(testUser);

            // Act
            var result = await _userService.GetUserByIdAsync(userId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(testUser.Id, result.Id);
            Assert.Equal(testUser.Email, result.Email);
        }

        [Fact]
        public async Task GetUserByIdAsync_ShouldReturnNull_WhenUserNotFound()
        {
            // Arrange
            var userId = 999;
            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync((User)null);

            // Act
            var result = await _userService.GetUserByIdAsync(userId);

            // Assert
            Assert.Null(result);
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains($"User with id {userId} not found or inactive")),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_ShouldCreateUser_WhenValidData()
        {
            // Arrange
            var createUserDto = new CreateUserDto
            {
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@example.com",
                Password = "password123",
                Role = "User"
            };

            _mockUserRepository.Setup(r => r.UserExistsAsync(createUserDto.Email))
                .ReturnsAsync(false);
            _mockUserRepository.Setup(r => r.AddAsync(It.IsAny<User>()))
                .Returns(Task.CompletedTask);
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _userService.CreateUserAsync(createUserDto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(createUserDto.Email, result.Email);
            _mockUserRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_ShouldThrowException_WhenEmailAlreadyExists()
        {
            // Arrange
            var createUserDto = new CreateUserDto
            {
                Email = "existing@example.com",
                Password = "password123"
            };

            _mockUserRepository.Setup(r => r.UserExistsAsync(createUserDto.Email))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<ApplicationException>(() =>
                _userService.CreateUserAsync(createUserDto));

            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Failed to create user")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateUserAsync_ShouldUpdateUser_WhenUserExists()
        {
            // Arrange
            var userId = 1;
            var existingUser = TestHelpers.CreateTestUser(userId);
            var updateUserDto = new UpdateUserDto
            {
                FirstName = "Updated",
                LastName = "Name"
            };

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(existingUser);
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _userService.UpdateUserAsync(userId, updateUserDto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(updateUserDto.FirstName, existingUser.FirstName);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task DeleteUserAsync_ShouldSoftDeleteUser_WhenUserExists()
        {
            // Arrange
            var userId = 1;
            var existingUser = TestHelpers.CreateTestUser(userId);

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(existingUser);
            _mockUnitOfWork.Setup(u => u.CompleteAsync())
                .ReturnsAsync(1);

            // Act
            var result = await _userService.DeleteUserAsync(userId);

            // Assert
            Assert.True(result);
            Assert.False(existingUser.IsActive);
            _mockUnitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
        }

        [Fact]
        public async Task UserExistsByEmailAsync_ShouldReturnTrue_WhenEmailExists()
        {
            // Arrange
            var email = "test@example.com";
            _mockUserRepository.Setup(r => r.UserExistsAsync(email))
                .ReturnsAsync(true);

            // Act
            var result = await _userService.UserExistsByEmailAsync(email);

            // Assert
            Assert.True(result);
        }
    }
}