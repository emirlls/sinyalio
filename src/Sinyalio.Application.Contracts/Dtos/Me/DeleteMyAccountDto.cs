namespace Sinyalio.Dtos.Me;

public class DeleteMyAccountDto
{
    /// <summary>The current password, so a borrowed signed-in device cannot delete the account.</summary>
    public string Password { get; set; } = default!;
}
