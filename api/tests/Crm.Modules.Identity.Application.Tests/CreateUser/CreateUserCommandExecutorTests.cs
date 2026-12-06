using Crm.Modules.Identity.Application.Abstractions.Services;
using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Application.Commands.CreateUser;
using Crm.Modules.Identity.Application.Exceptions;
using Crm.Modules.Identity.Application.Models;
using FluentValidation;
using Moq;

namespace Crm.Modules.Identity.Application.Tests.CreateUser;

public class CreateUserCommandExecutorTests
{
    private readonly Mock<IUserManagementService> _serviceMock;
    private readonly CreateUserCommandExecutor _executor;

    public CreateUserCommandExecutorTests()
    {
        _serviceMock = new Mock<IUserManagementService>();
        _executor = new CreateUserCommandExecutor(_serviceMock.Object, new CreateUserValidator());
    }

    [Fact]
    public async Task ExecuteAsync_WithValidCommand_ReturnsCreatedUser()
    {
        // Arrange
        const string email = "user@example.com";
        const string password = "CrmTestPassword123!";
        const string role = IdentityRoles.User;

        var command = new CreateUserCommand(email, password, role);

        var expectedUser = new UserDto(Guid.NewGuid(), email, false, [role]);

        _serviceMock.Setup(service => service.CreateUserAsync(
                email,
                password,
                role,
                CancellationToken.None))
            .ReturnsAsync(expectedUser);

        // Act
        var result = await _executor.ExecuteAsync(command, CancellationToken.None);

        // Assert
        Assert.Equal(expectedUser.Id, result.Id);
        Assert.Equal(expectedUser.Email, result.Email);
        Assert.False(result.IsEmailConfirmed);
        Assert.Single(result.Roles);
        Assert.Contains(role, result.Roles);

        _serviceMock.Verify(service => service.CreateUserAsync(email, password, role, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithAdministratorRole_ReturnsCreatedAdministrator()
    {
        // Arrange
        const string email = "administrator@example.com";
        const string password = "CrmTestPassword123!";
        const string role = IdentityRoles.Administrator;

        var command = new CreateUserCommand(email, password, role);

        var expectedUser = new UserDto(Guid.NewGuid(), email, false, [role]);

        _serviceMock.Setup(service => service.CreateUserAsync(email, password, role, CancellationToken.None))
            .ReturnsAsync(expectedUser);

        // Act
        var result = await _executor.ExecuteAsync(command, CancellationToken.None);

        // Assert
        Assert.Equal(expectedUser.Id, result.Id);
        Assert.Equal(email, result.Email);
        Assert.Single(result.Roles);
        Assert.Contains(IdentityRoles.Administrator, result.Roles);

        _serviceMock.Verify(service => service.CreateUserAsync(
                email,
                password,
                role,
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserCreationFails_PropagatesException()
    {
        // Arrange
        const string email = "existing@example.com";
        const string password = "CrmTestPassword123!";
        const string role = IdentityRoles.User;

        var command = new CreateUserCommand(email, password, role);

        var expectedException = new UserCreationException(["The email address is already in use."]);

        _serviceMock.Setup(service => service.CreateUserAsync(email, password, role, CancellationToken.None))
            .ThrowsAsync(expectedException);

        // Act
        var exception =
            await Assert.ThrowsAsync<UserCreationException>(() =>
                _executor.ExecuteAsync(command, CancellationToken.None));

        // Assert
        Assert.Same(expectedException, exception);

        Assert.Contains("The email address is already in use.", exception.Errors);

        _serviceMock.Verify(service => service.CreateUserAsync(
                email,
                password,
                role,
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithCancellationToken_ForwardsTokenToService()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        var cancellationToken = cancellationTokenSource.Token;

        const string email = "user@example.com";
        const string password = "CrmTestPassword123!";
        const string role = IdentityRoles.User;

        var command = new CreateUserCommand(email, password, role);

        var expectedUser = new UserDto(Guid.NewGuid(), email, false, [role]);

        _serviceMock.Setup(service => service.CreateUserAsync(email, password, role, cancellationToken))
            .ReturnsAsync(expectedUser);

        // Act
        await _executor.ExecuteAsync(command, cancellationToken);

        // Assert
        _serviceMock.Verify(service => service.CreateUserAsync(
                email,
                password,
                role,
                cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WithInvalidCommand_DoesNotInvokeService()
    {
        // Arrange
        var command = new CreateUserCommand("invalid-email", "CrmTestPassword123!", IdentityRoles.User);

        // Act
        await Assert.ThrowsAsync<ValidationException>(() => _executor.ExecuteAsync(command, CancellationToken.None));

        // Assert
        _serviceMock.Verify(service => service.CreateUserAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}