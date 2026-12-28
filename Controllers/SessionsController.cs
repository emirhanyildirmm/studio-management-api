using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Programı, oturum işlemlerini ve oturuma üye kaydı isteklerini ilgili servislere iletir.
[ApiController]
[Route("api/sessions")]
public class SessionsController(SessionService service, SessionRegistrationService registrations) : ControllerBase
{
    [HttpGet("getTodaySessions")]
    public ActionResult<IReadOnlyList<TodaySessionDto>> GetToday()
    {
        return Ok(service.GetToday());
    }

    [HttpGet("getSessions")]
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions([FromQuery] DateOnly? date, [FromQuery] int? roomId)
        => Ok(service.GetSessions(date, roomId));

    // Verilen günün içinde bulunduğu haftayı (pazartesi-pazar) tek istekle getirir.
    [HttpGet("getWeekSessions")]
    public ActionResult<IReadOnlyList<SessionDto>> GetWeek([FromQuery] DateOnly? date)
        => Ok(service.GetWeek(date));

    [HttpGet("getSessionById/{id:int}")]
    public ActionResult<SessionDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [HttpPost("createSession")]
    public ActionResult<SessionDto> Create(SessionRequest request)
    {
        var session = service.Create(request);
        // 201 yanıtının Location başlığı, yeni oturumun okunabileceği adresi gösterir.
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPut("updateSession/{id:int}")]
    public ActionResult<SessionDto> Update(int id, SessionRequest request)
    {
        return Ok(service.Update(id, request));
    }

    [HttpDelete("deleteSession/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    [HttpGet("getSessionMembers/{id:int}")]
    public ActionResult<IReadOnlyList<SessionMemberDto>> GetMembers(int id)
    {
        return Ok(registrations.GetMembers(id));
    }

    [HttpPost("addSessionMember/{id:int}")]
    [ProducesResponseType<IReadOnlyList<SessionMemberDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<IReadOnlyList<SessionMemberDto>> AddMember(int id, SessionMemberRequest request)
    {
        return CreatedAtAction(nameof(GetMembers), new { id }, registrations.Add(id, request));
    }

    [HttpDelete("removeSessionMember/{id:int}/{memberId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult RemoveMember(int id, int memberId)
    {
        registrations.Remove(id, memberId);
        return NoContent();
    }
}
