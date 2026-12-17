using Microsoft.AspNetCore.Mvc;
using MyOfficeAcpd.DTOs;
using MyOfficeAcpd.Exceptions;
using MyOfficeAcpd.Services;
using MyOfficeAcpd.Validation;

namespace MyOfficeAcpd.Controllers;

[ApiController]
[Route("api/myofficeacpd")]
public sealed class MyOfficeAcpdController(IAccountService accountService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] AccountRequestDto? request,
        CancellationToken ct)
    {
        if (request is null || !AccountInputValidator.TryValidateIdempotencyKey(idempotencyKey, out _))
            return BadRequest(new ErrorResponseDto { Message = "Request is invalid.", Code = "bad_request" });

        if (!AccountInputValidator.TryNormalizeAccountFields(request.Name, request.Email, out _, out _, out _))
            return BadRequest(new ErrorResponseDto { Message = "Request is invalid.", Code = "bad_request" });

        try
        {
            var result = await accountService.CreateAsync(idempotencyKey!, request, ct);
            if (result.Created)
            {
                return CreatedAtAction(nameof(GetById), new { id = result.Account.Id }, result.Account);
            }

            return Ok(result.Account);
        }
        catch (ValidationApiException ex)
        {
            return BadRequest(new ErrorResponseDto { Message = ex.Message, Code = "bad_request" });
        }
        catch (ConflictApiException ex)
        {
            return Conflict(new ErrorResponseDto { Message = ex.Message, Code = "conflict" });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken ct)
    {
        var account = await accountService.GetByIdAsync(id, ct);
        return account is null
            ? NotFound(new ErrorResponseDto { Message = "Account not found.", Code = "not_found" })
            : Ok(account);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] AccountRequestDto? request, CancellationToken ct)
    {
        if (request is null)
            return BadRequest(new ErrorResponseDto { Message = "Request is invalid.", Code = "bad_request" });

        try
        {
            var updated = await accountService.UpdateAsync(id, request, ct);
            if (updated is null)
                return NotFound(new ErrorResponseDto { Message = "Account not found.", Code = "not_found" });

            return Ok(updated);
        }
        catch (ValidationApiException ex)
        {
            return BadRequest(new ErrorResponseDto { Message = ex.Message, Code = "bad_request" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var deleted = await accountService.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound(new ErrorResponseDto { Message = "Account not found.", Code = "not_found" });
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? name, [FromQuery] string? email, CancellationToken ct)
    {
        var list = await accountService.ListAsync(name, email, ct);
        return Ok(list);
    }
}