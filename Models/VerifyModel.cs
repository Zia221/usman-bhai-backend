using System.ComponentModel.DataAnnotations;

public class VerifyModel
{
    public required string Email { get; set; }

    public required string Code { get; set; }
}