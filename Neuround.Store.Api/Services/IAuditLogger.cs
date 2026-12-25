
using Neuround.Store.Api.Entities;

namespace Neuround.Store.Api.Services;

public interface IAuditLogger
{
    Task WriteLogAsync(AuditLogEntry entry);
}
