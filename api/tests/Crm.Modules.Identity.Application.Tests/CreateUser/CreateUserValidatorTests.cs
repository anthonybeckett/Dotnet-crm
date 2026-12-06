using Crm.Modules.Identity.Application.Authorization;
using Crm.Modules.Identity.Application.Commands.CreateUser;
using FluentValidation.TestHelper;

namespace Crm.Modules.Identity.Application.Tests.CreateUser;

public class CreateUserValidatorTests
{
    private readonly CreateUserValidator _validator = new();

    private const string ValidEmail = "user@example.com";
    private const string ValidPassword = "CrmTestPassword123!";
    private const string ValidRole = IdentityRoles.User;

    [Theory]
    [InlineData(IdentityRoles.User)]
    [InlineData(IdentityRoles.Administrator)]
    public void Validate_WithValidCommand_HasNoValidationErrors(string role)
    {
        // Arrange
        var command = new CreateUserCommand(ValidEmail, ValidPassword, role);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_WithMissingEmail_HasValidationError(string? email)
    {
        // Arrange
        var command = new CreateUserCommand(email!, ValidPassword, ValidRole);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Email).WithErrorMessage("Email is required.");
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    public void Validate_WithInvalidEmail_HasValidationError(string email)
    {
        // Arrange
        var command = new CreateUserCommand(email, ValidPassword, ValidRole);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Email)
            .WithErrorMessage("Email must be a valid email address.");
    }

    [Fact]
    public void Validate_WithEmailExceedingMaximumLength_HasValidationError()
    {
        // Arrange
        var email = new string('a', 257 - "@example.com".Length) + "@example.com";

        var command = new CreateUserCommand(email, ValidPassword, ValidRole);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Email)
            .WithErrorMessage("Email must not exceed 256 characters.");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_WithMissingPassword_HasValidationError(string? password)
    {
        // Arrange
        var command = new CreateUserCommand(ValidEmail, password!, ValidRole);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Password)
            .WithErrorMessage("Password is required.");
    }

    [Fact]
    public void Validate_WithPasswordExceedingMaximumLength_HasValidationError()
    {
        // Arrange
        var password = new string('a', 129);

        var command = new CreateUserCommand(ValidEmail, password, ValidRole);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Password)
            .WithErrorMessage("Password must not exceed 128 characters.");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validate_WithMissingRole_HasValidationError(
        string? role)
    {
        // Arrange
        var command = new CreateUserCommand(ValidEmail, ValidPassword, role!);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Role)
            .WithErrorMessage("Role is required.");
    }

    [Theory]
    [InlineData("Manager")]
    [InlineData("SuperAdmin")]
    [InlineData("administrator")]
    [InlineData("user")]
    public void Validate_WithUnsupportedRole_HasValidationError(string role)
    {
        // Arrange
        var command = new CreateUserCommand(ValidEmail, ValidPassword, role);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(command => command.Role)
            .WithErrorMessage("Role must be Administrator or User.");
    }
}