// Ignore Spelling: Auth

using FluentAssertions;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Moq;

using UserService.Application.Auth.Commands;
using UserService.Application.Auth.Handlers;
using UserService.Application.Interfaces;
using UserService.Contracts.Auth.Email;
using UserService.Domain.Entities;

namespace UserService.UnitTests.Application.Auth.Handlers
{
    public class RegisterUserHandlerTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
        private readonly RegisterUserHandler _handler;
        private readonly Mock<ILogger<RegisterUserHandler>> _loggerMock;
        private readonly Mock<IEmailService> _emailServiceMock;
        private readonly Mock<IOptions<EmailFrontendOptions>> _frontendOptionsMock;

        public RegisterUserHandlerTests()
        {
            _loggerMock = SetupHelper.CreateLoggerMock<RegisterUserHandler>();
            _emailServiceMock = new Mock<IEmailService>();
            _userManagerMock = SetupHelper.CreateUserManagerMock();
            _frontendOptionsMock = new Mock<IOptions<EmailFrontendOptions>>();


            _handler = new RegisterUserHandler(_userManagerMock.Object, _emailServiceMock.Object, _frontendOptionsMock.Object, _loggerMock.Object);
        }

        [Fact]
        public async Task Handle_ValidCommand_ReturnsSuccessResponse()
        {
            // Arrange
            var command = new RegisterUserCommand
            (
                 "test@leadsheet.com",
                 "testuser",
                 "Test@123",
                 "Test@123",
                 "testuser",
                 "test",
                 "user"
            );
            var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = command.DisplayName, Email = command.Email };
            _userManagerMock.Setup(x => x.CreateAsync(user, command.Password))
                .ReturnsAsync(IdentityResult.Success);

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.Success.Should().BeTrue();
            result.Error.Should().BeNullOrEmpty();
        }

        [Fact]
        public async Task Handle_InvalidEmail_ReturnsFailureResponse()
        {
            // Arrange
            var command = new RegisterUserCommand
             (
                  "test_invalid_email_com",
                  "testuser",
                  "Test@123",
                  "Test@123",
                  "testuser",
                  "test",
                  "user"
             );
            var errors = new List<IdentityError> { new() { Description = "Invalid email format" } };
            _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), command.Password))
                .ReturnsAsync(IdentityResult.Failed([.. errors]));

            await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_DuplicateUsername_ReturnsFailureResponse()
        {
            // Arrange
            var command = new RegisterUserCommand
           (
                "test@leadsheet.com",
                "testuser",
                "Test@123",
                "Test@123",
                "testuser",
                "test",
                "user"
           );
            var errors = new List<IdentityError> { new() { Description = "Username already exists" } };
            _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), command.Password))
                .ReturnsAsync(IdentityResult.Failed([.. errors]));

            // Act
            await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(command, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_NullCommand_ThrowsArgumentNullException()
        {
            // Act & Assert
            await Assert.ThrowsAsync<NullReferenceException>(() => _handler.Handle(null!, CancellationToken.None));
        }

        [Fact]
        public async Task Handle_EmptyUsername_ReturnsFailureResponse()
        {
            // Arrange
            var command = new RegisterUserCommand
          (
               "",
               " ",
               "Test@123",
               "Test@123",
               "testuser",
               "test",
               "user"
          );
            var errors = new List<IdentityError> { new() { Description = "Username is required" } };
            _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), command.Password))
                .ReturnsAsync(IdentityResult.Failed([.. errors]));

            await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(command, CancellationToken.None));
        }
    }
}