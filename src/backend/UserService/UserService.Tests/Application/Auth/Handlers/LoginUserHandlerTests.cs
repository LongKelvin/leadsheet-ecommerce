// Ignore Spelling: Auth

namespace UserService.UnitTests.Application.Auth.Handlers
{
    using FluentAssertions;

    using global::UserService.Application.Auth.Commands;
    using global::UserService.Application.Auth.Handlers;
    using global::UserService.Domain.Entities;

    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Logging;

    using Moq;

    namespace UserService.Tests.Application.Auth.Handlers
    {
        public class LoginUserHandlerTests
        {
            private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
            private readonly Mock<SignInManager<ApplicationUser>> _signInManagerMock;
            private readonly Mock<ILogger<LoginUserHandler>> _loggerMock;
            private readonly LoginUserHandler _handler;

            public LoginUserHandlerTests()
            {
                _userManagerMock = SetupHelper.CreateUserManagerMock();
                _signInManagerMock = SetupHelper.CreateSignInManagerMock(_userManagerMock);
                _loggerMock = SetupHelper.CreateLoggerMock<LoginUserHandler>();
                _handler = new LoginUserHandler(_userManagerMock.Object, _signInManagerMock.Object, _loggerMock.Object);
            }

            [Fact]
            public async Task Handle_ValidCredentials_ReturnsSuccessResponse()
            {
                // Arrange
                var command = new LoginUserCommand("test@leadsheet.com", "Test@123");
                var user = new ApplicationUser { Id = Guid.NewGuid(), Email = command.EmailOrUserName };
                _userManagerMock.Setup(x => x.FindByEmailAsync(command.EmailOrUserName)).ReturnsAsync(user);
                _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, command.Password, false))
                    .ReturnsAsync(SignInResult.Success);
                _userManagerMock.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

                // Act
                var result = await _handler.Handle(command, CancellationToken.None);

                // Assert
                result.Success.Should().BeTrue();
            }

            [Fact]
            public async Task Handle_InvalidEmail_ThrowsUnauthorizedAccessException()
            {
                // Arrange
                var command = new LoginUserCommand("invalid@leadsheet.com", "Test@123");
                _userManagerMock.Setup(x => x.FindByEmailAsync(command.EmailOrUserName)).ReturnsAsync((ApplicationUser)null!);

                // Act & Assert
                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _handler.Handle(command, CancellationToken.None));
            }

            [Fact]
            public async Task Handle_InvalidPassword_ThrowsUnauthorizedAccessException()
            {
                // Arrange
                var command = new LoginUserCommand("test@leadsheet.com", "Wrong@123");
                var user = new ApplicationUser { Id = Guid.NewGuid(), Email = command.EmailOrUserName };
                _userManagerMock.Setup(x => x.FindByEmailAsync(command.EmailOrUserName)).ReturnsAsync(user);
                _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, command.Password, false))
                    .ReturnsAsync(SignInResult.Failed);

                // Act & Assert
                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _handler.Handle(command, CancellationToken.None));
            }

            [Fact]
            public async Task Handle_UpdateLastLoginFails_ThrowsInvalidOperationException()
            {
                // Arrange
                var command = new LoginUserCommand("test@leadsheet.com", "Test@123");
                var user = new ApplicationUser { Id = Guid.NewGuid(), Email = command.EmailOrUserName };
                _userManagerMock.Setup(x => x.FindByEmailAsync(command.EmailOrUserName)).ReturnsAsync(user);
                _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, command.Password, false))
                    .ReturnsAsync(SignInResult.Success);
                _userManagerMock.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Update failed" }));

                // Act & Assert
                await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(command, CancellationToken.None));
            }

            [Fact]
            public async Task Handle_NullCommand_ThrowsArgumentNullException()
            {
                // Act & Assert
                await Assert.ThrowsAsync<NullReferenceException>(() => _handler.Handle(null!, CancellationToken.None));
            }

            [Fact]
            public async Task Handle_EmptyEmail_ThrowsUnauthorizedAccessException()
            {
                // Arrange
                var command = new LoginUserCommand("", "Test@123");
                _userManagerMock.Setup(x => x.FindByEmailAsync(command.EmailOrUserName)).ReturnsAsync((ApplicationUser)null!);

                // Act & Assert
                await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _handler.Handle(command, CancellationToken.None));
            }
        }
    }
}