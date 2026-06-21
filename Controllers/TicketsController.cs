using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TicketingSystem.Data;
using TicketingSystem.DTOs;
using TicketingSystem.Models;
using TicketingSystem.Authorization;

namespace TicketingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IAuthorizationService _authorizationService;

    public TicketsController(AppDbContext context, IAuthorizationService authorizationService)
    {
        _context = context;
        _authorizationService = authorizationService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest request)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        if (!await _context.Categories.AnyAsync(c =>
                c.Id == request.CategoryId && c.OrganizationId == User.GetOrganizationId()))
            return BadRequest(new { message = "Category not found" });

        var slaPolicy = await _context.SlaPolicies
            .FirstOrDefaultAsync(s => s.Priority == request.Priority && s.OrganizationId == User.GetOrganizationId());

        var ticket = new Ticket
        {
            OrganizationId = User.GetOrganizationId(),
            CategoryId = request.CategoryId,
            RequesterId = userId,
            Title = request.Title,
            Description = request.Description,
            Status = "Open",
            Priority = request.Priority,
            SlaDeadline = slaPolicy != null
                ? DateTime.UtcNow.AddMinutes(slaPolicy.ResolutionTimeMinutes)
                : null
        };

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync();

        var category = await _context.Categories.FindAsync(ticket.CategoryId);
        var requester = await _context.Users.FindAsync(userId);

        return CreatedAtAction(nameof(GetTicket), new { id = ticket.Id }, new TicketResponse
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status,
            Priority = ticket.Priority,
            CategoryId = ticket.CategoryId,
            CategoryName = category!.Name,
            RequesterId = ticket.RequesterId,
            RequesterName = $"{requester!.FirstName} {requester.LastName}",
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = null,
            IsEscalated = ticket.IsEscalated,
            CreatedAt = ticket.CreatedAt,
            SlaDeadline = ticket.SlaDeadline,
            ResolvedAt = ticket.ResolvedAt
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetTicket(int id)
    {
        var authResult = await _authorizationService
            .AuthorizeAsync(User, id, "CanAccessTicket");

        if (!authResult.Succeeded)
            return Forbid();

        var ticket = await _context.Tickets
            .Include(t => t.Category)
            .Include(t => t.Requester)
            .Include(t => t.AssignedAgent)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket == null) return NotFound();

        return Ok(new TicketResponse
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status,
            Priority = ticket.Priority,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.Category.Name,
            RequesterId = ticket.RequesterId,
            RequesterName = $"{ticket.Requester.FirstName} {ticket.Requester.LastName}",
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = ticket.AssignedAgent != null
                ? $"{ticket.AssignedAgent.FirstName} {ticket.AssignedAgent.LastName}"
                : null,
            IsEscalated = ticket.IsEscalated,
            CreatedAt = ticket.CreatedAt,
            SlaDeadline = ticket.SlaDeadline,
            ResolvedAt = ticket.ResolvedAt
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAllTickets(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null)
    {
        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : 0;
        var currentTeamId = int.TryParse(User.FindFirst("TeamId")?.Value, out var tid) ? tid : 0;

        IQueryable<Ticket> query = _context.Tickets
            .Where(t => t.OrganizationId == User.GetOrganizationId() && !t.IsArchived);


        switch (currentRole)
        {
            case "Requester":
                query = query.Where(t => t.RequesterId == currentUserId);
                break;
            case "Agent":
                query = query.Where(t => t.AssignedAgentId == currentUserId);
                break;
            case "TeamLead":
                var teamCategoryIds = await _context.Categories
                    .Where(c => c.TeamId == currentTeamId)
                    .Select(c => c.Id)
                    .ToListAsync();
                query = query.Where(t => teamCategoryIds.Contains(t.CategoryId));
                break;
        }

        if (status == "Resolved")
            query = query.Where(t => t.Status == "Resolved" || t.Status == "Closed");
        else if (status == "escalated")
            query = query.Where(t => t.IsEscalated && t.Status != "Resolved" && t.Status != "Closed");
        else if (status == "Open" && currentRole == "Requester")
            query = query.Where(t => t.Status == "Open" || t.Status == "Assigned");
        else if (status != null)
            query = query.Where(t => t.Status == status);

        var totalCount = await query.CountAsync();

        var tickets = await query
            .OrderBy(t => t.SlaDeadline ?? DateTime.MaxValue)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TicketResponse
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                CategoryId = t.CategoryId,
                CategoryName = t.Category.Name,
                RequesterId = t.RequesterId,
                RequesterName = t.Requester.FirstName + " " + t.Requester.LastName,
                AssignedAgentId = t.AssignedAgentId,
                AssignedAgentName = t.AssignedAgent != null
                    ? t.AssignedAgent.FirstName + " " + t.AssignedAgent.LastName
                    : null,
                IsEscalated = t.IsEscalated,
                CreatedAt = t.CreatedAt,
                SlaDeadline = t.SlaDeadline,
                ResolvedAt = t.ResolvedAt
            }).ToListAsync();

        return Ok(new
        {
            tickets,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Agent,TeamLead,Admin")]
    public async Task<IActionResult> UpdateTicket(int id, [FromBody] UpdateTicketRequest request)
    {
        var authResult = await _authorizationService
            .AuthorizeAsync(User, id, "CanAccessTicket");

        if (!authResult.Succeeded)
            return Forbid();

        var ticket = await _context.Tickets
            .Include(t => t.Category)
            .Include(t => t.Requester)
            .Include(t => t.AssignedAgent)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (ticket == null) return NotFound();

        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;

        if (currentRole == "Agent" && request.AssignedAgentId != ticket.AssignedAgentId)
            return Forbid();

        if (request.Priority != ticket.Priority)
        {
            ticket.Priority = request.Priority;
            var slaPolicy = await _context.SlaPolicies
                .FirstOrDefaultAsync(s =>
                    s.Priority == request.Priority && s.OrganizationId == User.GetOrganizationId());
            if (slaPolicy != null)
            {
                ticket.SlaDeadline = ticket.CreatedAt.AddMinutes(slaPolicy.ResolutionTimeMinutes);
            }
        }

        ticket.Status = request.Status;
        ticket.AssignedAgentId = request.AssignedAgentId;

        if (request.AssignedAgentId != null && ticket.Status == "Open")
            ticket.Status = "Assigned";

        if (request.AssignedAgentId == null && ticket.Status == "Assigned")
            ticket.Status = "Open";

        if (request.Status == "Resolved" && ticket.ResolvedAt == null)
        {
            ticket.ResolvedAt = DateTime.UtcNow;
            ticket.IsEscalated = false;
        }

        await _context.SaveChangesAsync();

        if (ticket.AssignedAgentId != null)
        {
            await _context.Entry(ticket).Reference(t => t.AssignedAgent).LoadAsync();
        }


        if (request.Status == "Resolved" && ticket.ResolvedAt == null)
            ticket.ResolvedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new TicketResponse
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status,
            Priority = ticket.Priority,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.Category.Name,
            RequesterId = ticket.RequesterId,
            RequesterName = $"{ticket.Requester.FirstName} {ticket.Requester.LastName}",
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = ticket.AssignedAgent != null
                ? $"{ticket.AssignedAgent.FirstName} {ticket.AssignedAgent.LastName}"
                : null,
            IsEscalated = ticket.IsEscalated,
            CreatedAt = ticket.CreatedAt,
            SlaDeadline = ticket.SlaDeadline,
            ResolvedAt = ticket.ResolvedAt
        });
    }

    [HttpPost("{id}/comments")]
    public async Task<IActionResult> AddComment(int id, [FromBody] CreateTicketCommentRequest request)
    {
        var authResult = await _authorizationService
            .AuthorizeAsync(User, id, "CanAccessTicket");

        if (!authResult.Succeeded)
            return Forbid();

        var ticket = await _context.Tickets.FindAsync(id);
        if (ticket == null) return NotFound();

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;

        var comment = new TicketComment
        {
            TicketId = id,
            AuthorId = userId,
            Content = request.Content,
            IsInternal = currentRole == "Requester" ? false : request.IsInternal
        };

        _context.TicketComments.Add(comment);
        await _context.SaveChangesAsync();

        var author = await _context.Users.FindAsync(userId);

        return Created($"api/tickets/{id}/comments", new TicketCommentResponse
        {
            Id = comment.Id,
            TicketId = comment.TicketId,
            AuthorId = comment.AuthorId,
            AuthorName = $"{author!.FirstName} {author.LastName}",
            Content = comment.Content,
            IsInternal = comment.IsInternal,
            CreatedAt = comment.CreatedAt
        });
    }

    [HttpGet("{id}/comments")]
    public async Task<IActionResult> GetComments(int id)
    {
        var authResult = await _authorizationService
            .AuthorizeAsync(User, id, "CanAccessTicket");

        if (!authResult.Succeeded)
            return Forbid();

        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;

        IQueryable<TicketComment> query = _context.TicketComments
            .Where(c => c.TicketId == id);

        if (currentRole == "Requester")
            query = query.Where(c => !c.IsInternal);

        var comments = await query
            .OrderBy(c => c.CreatedAt)
            .Select(c => new TicketCommentResponse
            {
                Id = c.Id,
                TicketId = c.TicketId,
                AuthorId = c.AuthorId,
                AuthorName = c.Author.FirstName + " " + c.Author.LastName,
                Content = c.Content,
                IsInternal = c.IsInternal,
                CreatedAt = c.CreatedAt
            }).ToListAsync();

        return Ok(comments);
    }

    [HttpGet("counts")]
    public async Task<IActionResult> GetTicketCounts()
    {
        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : 0;
        var currentTeamId = int.TryParse(User.FindFirst("TeamId")?.Value, out var tid) ? tid : 0;

        IQueryable<Ticket> query = _context.Tickets
            .Where(t => t.OrganizationId == User.GetOrganizationId() && !t.IsArchived);

        switch (currentRole)
        {
            case "Requester":
                query = query.Where(t => t.RequesterId == currentUserId);
                break;
            case "Agent":
                query = query.Where(t => t.AssignedAgentId == currentUserId);
                break;
            case "TeamLead":
                var teamCategoryIds = await _context.Categories
                    .Where(c => c.TeamId == currentTeamId)
                    .Select(c => c.Id)
                    .ToListAsync();
                query = query.Where(t => teamCategoryIds.Contains(t.CategoryId));
                break;
        }

        var tickets = await query
            .Select(t => new { t.Status, t.IsEscalated })
            .ToListAsync();

        return Ok(new
        {
            open = currentRole == "Requester"
                ? tickets.Count(t => t.Status == "Open" || t.Status == "Assigned")
                : tickets.Count(t => t.Status == "Open"),
            assigned = tickets.Count(t => t.Status == "Assigned"),
            waiting = tickets.Count(t => t.Status == "Waiting"),
            inProgress = tickets.Count(t => t.Status == "InProgress"),
            escalated = tickets.Count(t => t.IsEscalated && t.Status != "Resolved" && t.Status != "Closed"),
            resolved = tickets.Count(t => t.Status == "Resolved" || t.Status == "Closed")
        });
    }

    [HttpGet("archived")]
    [Authorize(Roles = "Agent,TeamLead,Admin")]
    public async Task<IActionResult> GetArchivedTickets(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] string? priority = null,
        [FromQuery] DateTime? resolvedAfter = null,
        [FromQuery] DateTime? resolvedBefore = null)
    {
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        IQueryable<Ticket> query = _context.Tickets
            .Where(t => t.OrganizationId == orgId && t.IsArchived);

        // Role scoping: Admin sees all; Agent and TeamLead see their team's categories
        if (currentRole is "Agent" or "TeamLead")
        {
            var teamCategoryIds = await _context.Categories
                .Where(c => c.TeamId == currentTeamId)
                .Select(c => c.Id)
                .ToListAsync();
            query = query.Where(t => teamCategoryIds.Contains(t.CategoryId));
        }

        if (categoryId != null)
            query = query.Where(t => t.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(priority))
            query = query.Where(t => t.Priority == priority);

        if (resolvedAfter != null)
            query = query.Where(t => t.ResolvedAt >= resolvedAfter);

        if (resolvedBefore != null)
            query = query.Where(t => t.ResolvedAt <= resolvedBefore);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(t =>
                t.Title.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();

        var tickets = await query
            .OrderByDescending(t => t.ResolvedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TicketResponse
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                CategoryId = t.CategoryId,
                CategoryName = t.Category.Name,
                RequesterId = t.RequesterId,
                RequesterName = t.Requester.FirstName + " " + t.Requester.LastName,
                AssignedAgentId = t.AssignedAgentId,
                AssignedAgentName = t.AssignedAgent != null
                    ? t.AssignedAgent.FirstName + " " + t.AssignedAgent.LastName
                    : null,
                IsEscalated = t.IsEscalated,
                CreatedAt = t.CreatedAt,
                SlaDeadline = t.SlaDeadline,
                ResolvedAt = t.ResolvedAt
            }).ToListAsync();

        return Ok(new
        {
            tickets,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }
    
    [HttpGet("archived/{id}")]
    [Authorize(Roles = "Agent,TeamLead,Admin")]
    public async Task<IActionResult> GetArchivedTicket(int id)
    {
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        var ticket = await _context.Tickets
            .Include(t => t.Category)
            .Include(t => t.Requester)
            .Include(t => t.AssignedAgent)
            .FirstOrDefaultAsync(t => t.Id == id && t.OrganizationId == orgId && t.IsArchived);

        if (ticket == null) return NotFound();

        // Agent/TeamLead may only view archived tickets in their team's categories
        if (currentRole is "Agent" or "TeamLead")
        {
            var teamCategoryIds = await _context.Categories
                .Where(c => c.TeamId == currentTeamId)
                .Select(c => c.Id)
                .ToListAsync();
            if (!teamCategoryIds.Contains(ticket.CategoryId))
                return Forbid();
        }

        return Ok(new TicketResponse
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Status = ticket.Status,
            Priority = ticket.Priority,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.Category.Name,
            RequesterId = ticket.RequesterId,
            RequesterName = $"{ticket.Requester.FirstName} {ticket.Requester.LastName}",
            AssignedAgentId = ticket.AssignedAgentId,
            AssignedAgentName = ticket.AssignedAgent != null
                ? $"{ticket.AssignedAgent.FirstName} {ticket.AssignedAgent.LastName}"
                : null,
            IsEscalated = ticket.IsEscalated,
            CreatedAt = ticket.CreatedAt,
            SlaDeadline = ticket.SlaDeadline,
            ResolvedAt = ticket.ResolvedAt
        });
    }
    
    [HttpGet("archived/{id}/comments")]
    [Authorize(Roles = "Agent,TeamLead,Admin")]
    public async Task<IActionResult> GetArchivedTicketComments(int id)
    {
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.Id == id && t.OrganizationId == orgId && t.IsArchived);

        if (ticket == null) return NotFound();

        if (currentRole is "Agent" or "TeamLead")
        {
            var teamCategoryIds = await _context.Categories
                .Where(c => c.TeamId == currentTeamId)
                .Select(c => c.Id)
                .ToListAsync();
            if (!teamCategoryIds.Contains(ticket.CategoryId))
                return Forbid();
        }

        var comments = await _context.TicketComments
            .Where(c => c.TicketId == id)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new TicketCommentResponse
            {
                Id = c.Id,
                TicketId = c.TicketId,
                AuthorId = c.AuthorId,
                AuthorName = c.Author.FirstName + " " + c.Author.LastName,
                Content = c.Content,
                IsInternal = c.IsInternal,
                CreatedAt = c.CreatedAt
            }).ToListAsync();

        return Ok(comments);
    }
}